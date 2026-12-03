#Requires -Version 5.1
# Confirms the Framework csc output is the unsigned add-in, then dry-runs registration.
[CmdletBinding()]
param(
    [string]$DllPath = ''
)

Set-StrictMode -Version 2.0
$ErrorActionPreference = 'Stop'

if ($PSVersionTable.PSEdition -eq 'Core') {
    throw 'Run this script with powershell.exe (Windows PowerShell 5.1).'
}

$repoRoot = Split-Path -Parent $PSScriptRoot
if ([string]::IsNullOrWhiteSpace($DllPath)) {
    $DllPath = Join-Path $repoRoot 'bin\csc\SupremeVBE.dll'
}
if (-not (Test-Path -LiteralPath $DllPath)) {
    throw "DLL not found: $DllPath"
}

$resolved = (Resolve-Path -LiteralPath $DllPath).ProviderPath
$assembly = [System.Reflection.Assembly]::LoadFrom($resolved)
$actualVersion = $assembly.GetName().Version.ToString()

$projectPath = Join-Path $repoRoot 'src\SupremeVBE.AddIn\SupremeVBE.AddIn.csproj'
$projectText = Get-Content -LiteralPath $projectPath -Raw
if ($projectText -notmatch '<AssemblyVersion>([^<]+)</AssemblyVersion>') {
    throw "AssemblyVersion was not found in $projectPath"
}
$expectedVersion = $Matches[1].Trim()
if ($actualVersion -ne $expectedVersion) {
    throw "Assembly version is $actualVersion. csproj AssemblyVersion is $expectedVersion."
}

$token = $assembly.GetName().GetPublicKeyToken()
if ($null -ne $token -and $token.Length -ne 0) {
    throw 'The Framework csc build must stay unsigned (PublicKeyToken=null).'
}

$connect = $assembly.GetType('SupremeVBE.Connect', $true)
$toolWindow = $assembly.GetType('SupremeVBE.UI.ToolWindowHost', $true)
$implementsExtensibility = $false
foreach ($interface in $connect.GetInterfaces()) {
    if ($interface.Name -eq 'IDTExtensibility2') {
        $implementsExtensibility = $true
    }
}
if (-not $implementsExtensibility) {
    throw 'SupremeVBE.Connect does not implement IDTExtensibility2.'
}

$ids = $assembly.GetType('SupremeVBE.AddInIds', $true)
$description = [string]$ids.GetField('Description').GetValue($null)
$hiraganaNo = [string]([char]0x306E)
if ($description.IndexOf($hiraganaNo) -lt 0) {
    throw "Japanese source text was not preserved. Description: $description"
}

Write-Host ("csc OK {0} {1} {2}" -f $actualVersion, $connect.FullName, $toolWindow.FullName)

$records = & (Join-Path $PSScriptRoot 'Register-SupremeVBE.ps1') -DllPath $resolved -WhatIf 6>&1
$log = ($records | ForEach-Object { "$_" }) -join "`n"
$exitCode = Get-Variable -Name LASTEXITCODE -ErrorAction SilentlyContinue
if ($null -ne $exitCode -and $exitCode.Value -ne 0) {
    throw $log
}

# -like treats [] as a character class, and the host stream wraps long lines.
$flat = $log -replace '\s+', ' '
if ($flat -notlike '*Addins\SupremeVBE.Connect*LoadBehavior* = 3*') {
    throw "Addins registration was missing.`n$log"
}
if ($flat -notlike '*Addins64\SupremeVBE.Connect*LoadBehavior* = 3*') {
    throw "Addins64 registration was missing.`n$log"
}
if ($flat -notlike '*SupremeVBE.ToolWindowHost*CLSID*') {
    throw "Tool window ProgId was missing.`n$log"
}
if ($flat -like '*Addins\SupremeVBE.ToolWindowHost*' -or $flat -like '*Addins64\SupremeVBE.ToolWindowHost*') {
    throw "Tool window was registered as an add-in.`n$log"
}
if ($flat -like '*SupremeVBE.Connect SupremeVBE.ToolWindowHost*') {
    throw "COM identities were concatenated.`n$log"
}

Write-Host 'Registration dry run OK.'
