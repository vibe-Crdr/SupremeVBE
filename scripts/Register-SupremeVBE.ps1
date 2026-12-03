#Requires -Version 5.1
<#
.SYNOPSIS
  Registers or unregisters SupremeVBE for the current user (HKCU only).

.DESCRIPTION
  Windows PowerShell 5.1 is required because the add-in targets .NET Framework 4.8.
  Example:
    powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\scripts\Register-SupremeVBE.ps1
    powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\scripts\Register-SupremeVBE.ps1 -Unregister
    powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\scripts\Register-SupremeVBE.ps1 -WhatIf

  Close Excel before registering. No administrator rights are required.
#>
[CmdletBinding(SupportsShouldProcess = $true)]
param(
    [string]$DllPath,
    [ValidateSet('Debug', 'Release')]
    [string]$Configuration = 'Release',
    [switch]$Unregister
)

Set-StrictMode -Version 2.0
$ErrorActionPreference = 'Stop'
trap {
    Write-Host $_.Exception.ToString()
    if ($_.ScriptStackTrace) {
        Write-Host $_.ScriptStackTrace
    }
    exit 1
}

$RuntimeVersion = 'v4.0.30319'
$Mscoree = 'mscoree.dll'
$DotNetCategory = '{62C8FE65-4EBB-45E7-B440-6E39B2CDBF29}'

function Test-WindowsPowerShell {
    if ($PSVersionTable.PSEdition -eq 'Core') {
        throw "Windows PowerShell 5.1 で実行してください。例: powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts\Register-SupremeVBE.ps1"
    }
}

function Resolve-AddInDll {
    param([string]$Requested, [string]$ConfigurationName)
    if (-not [string]::IsNullOrWhiteSpace($Requested)) {
        if (-not (Test-Path -LiteralPath $Requested)) {
            throw "指定された DLL がありません: $Requested"
        }
        return (Resolve-Path -LiteralPath $Requested).ProviderPath
    }

    $repoRoot = Split-Path -Parent $PSScriptRoot
    $configurations = @($ConfigurationName, 'Release', 'Debug') | Select-Object -Unique
    foreach ($name in $configurations) {
        $candidate = Join-Path $repoRoot ("src\SupremeVBE.AddIn\bin\{0}\net48\SupremeVBE.dll" -f $name)
        if (Test-Path -LiteralPath $candidate) {
            return (Resolve-Path -LiteralPath $candidate).ProviderPath
        }
    }

    throw "DLL が見つかりません。先に 'dotnet build SupremeVBE.sln -c Release' を実行してください。"
}

function Get-LoadableTypes {
    param($Assembly)
    try {
        return @($Assembly.GetTypes())
    }
    catch [System.Reflection.ReflectionTypeLoadException] {
        return @($_.Exception.Types | Where-Object { $null -ne $_ })
    }
}

function Format-Clsid {
    param($ClassId)
    $parsed = [Guid]$ClassId
    if ($parsed -eq [Guid]::Empty) {
        throw "COM 公開クラスに Guid 属性がありません。"
    }
    return '{' + $parsed.ToString('D').ToUpperInvariant() + '}'
}

function Test-IsUserControl {
    param($TargetType)
    $cursor = $TargetType
    while ($null -ne $cursor) {
        if ($cursor.FullName -eq 'System.Windows.Forms.UserControl') {
            return $true
        }
        $cursor = $cursor.BaseType
    }
    return $false
}

function Get-Attribute {
    param($TargetType, [Type]$AttributeType)
    # GetCustomAttributes(Type, bool) はオーバーロード解決で
    # "Argument types do not match" になることがある。引数なし側だけ使う。
    foreach ($item in @($TargetType.GetCustomAttributes($false))) {
        if ($item -is $AttributeType) {
            return $item
        }
    }
    return $null
}

function Open-UserHive {
    param([Microsoft.Win32.RegistryView]$View)
    return [Microsoft.Win32.RegistryKey]::OpenBaseKey(
        [Microsoft.Win32.RegistryHive]::CurrentUser,
        $View)
}

function Set-RegString {
    param(
        $Root,
        [string]$SubKey,
        [string]$Name,
        [string]$Value
    )
    $label = if ($Name -eq '') { '(default)' } else { $Name }
    if ($WhatIfPreference) {
        Write-Host ("What if: HKCU\{0} [{1}] = {2}" -f $SubKey, $label, $Value)
        return
    }

    $key = $Root.CreateSubKey($SubKey)
    try {
        $key.SetValue($Name, $Value, [Microsoft.Win32.RegistryValueKind]::String)
    }
    finally {
        $key.Close()
    }
}

function Set-RegDword {
    param(
        $Root,
        [string]$SubKey,
        [string]$Name,
        [int]$Value
    )
    if ($WhatIfPreference) {
        Write-Host ("What if: HKCU\{0} [{1}] = {2} (DWORD)" -f $SubKey, $Name, $Value)
        return
    }

    $key = $Root.CreateSubKey($SubKey)
    try {
        $key.SetValue($Name, $Value, [Microsoft.Win32.RegistryValueKind]::DWord)
    }
    finally {
        $key.Close()
    }
}

function Add-EmptyKey {
    param($Root, [string]$SubKey)
    if ($WhatIfPreference) {
        Write-Host ("What if: create HKCU\{0}" -f $SubKey)
        return
    }

    $key = $Root.CreateSubKey($SubKey)
    $key.Close()
}

function Remove-RegKey {
    param($Root, [string]$SubKey)
    if ($WhatIfPreference) {
        Write-Host ("What if: delete HKCU\{0}" -f $SubKey)
        return
    }

    try {
        $Root.DeleteSubKeyTree($SubKey, $false)
    }
    catch {
        Write-Host ("削除をスキップしました: HKCU\{0} ({1})" -f $SubKey, $_.Exception.Message)
    }
}

function Get-ComComponents {
    param($Assembly)
    # 配列を return しない。Windows PowerShell 5.1 は配列を 1 個の
    # オブジェクトに包み、プロパティ参照で全要素の値を空白連結する。
    foreach ($type in (Get-LoadableTypes $Assembly)) {
        if (-not $type.IsClass -or $type.IsAbstract) {
            continue
        }

        $prog = Get-Attribute -TargetType $type -AttributeType ([System.Runtime.InteropServices.ProgIdAttribute])
        if ($null -eq $prog) {
            continue
        }

        $visible = Get-Attribute -TargetType $type -AttributeType ([System.Runtime.InteropServices.ComVisibleAttribute])
        if ($null -ne $visible -and -not $visible.Value) {
            continue
        }

        $isAddIn = $false
        foreach ($interface in @($type.GetInterfaces())) {
            if ($interface.Name -eq 'IDTExtensibility2') {
                $isAddIn = $true
            }
        }

        Write-Output ([pscustomobject]@{
            ProgId = [string]$prog.Value
            Clsid = (Format-Clsid $type.GUID)
            ClassName = [string]$type.FullName
            IsAddIn = $isAddIn
            IsControl = [bool](Test-IsUserControl $type)
        })
    }
}

function Assert-ScalarText {
    param($Value, [string]$Label)
    if ($Value -is [System.Array] -or ([string]$Value).Contains(' ')) {
        throw "$Label が複数の値に結合されています: $Value"
    }
}

function Register-Clsid {
    param(
        $Root,
        $Component,
        [string]$AssemblyName,
        [string]$CodeBase
    )

    $clsidKey = "Software\Classes\CLSID\$($Component.Clsid)"
    $serverKey = "$clsidKey\InprocServer32"
    Set-RegString -Root $Root -SubKey $clsidKey -Name '' -Value $Component.ClassName
    Set-RegString -Root $Root -SubKey "$clsidKey\ProgId" -Name '' -Value $Component.ProgId
    Set-RegString -Root $Root -SubKey $serverKey -Name '' -Value $Mscoree
    Set-RegString -Root $Root -SubKey $serverKey -Name 'ThreadingModel' -Value 'Both'
    Set-RegString -Root $Root -SubKey $serverKey -Name 'Class' -Value $Component.ClassName
    Set-RegString -Root $Root -SubKey $serverKey -Name 'Assembly' -Value $AssemblyName
    Set-RegString -Root $Root -SubKey $serverKey -Name 'RuntimeVersion' -Value $RuntimeVersion
    Set-RegString -Root $Root -SubKey $serverKey -Name 'CodeBase' -Value $CodeBase
    Add-EmptyKey -Root $Root -SubKey "$clsidKey\Implemented Categories\$DotNetCategory"
    if ($Component.IsControl) {
        Add-EmptyKey -Root $Root -SubKey "$clsidKey\Control"
    }
}

function Register-ProgId {
    param($Root, $Component)
    $progKey = "Software\Classes\$($Component.ProgId)"
    Set-RegString -Root $Root -SubKey $progKey -Name '' -Value $Component.ClassName
    Set-RegString -Root $Root -SubKey "$progKey\CLSID" -Name '' -Value $Component.Clsid
}

function Register-VbeAddIn {
    param($Root, $Component, [string]$FriendlyName, [string]$Description)
    foreach ($folder in @('Addins', 'Addins64')) {
        $key = "Software\Microsoft\VBA\VBE\6.0\$folder\$($Component.ProgId)"
        Set-RegString -Root $Root -SubKey $key -Name 'FriendlyName' -Value $FriendlyName
        Set-RegString -Root $Root -SubKey $key -Name 'Description' -Value $Description
        Set-RegDword -Root $Root -SubKey $key -Name 'LoadBehavior' -Value 3
        Set-RegDword -Root $Root -SubKey $key -Name 'CommandLineSafe' -Value 0
    }
}

function Unregister-Component {
    param($ClsidRoots, $SharedRoot, $Component)
    foreach ($root in $ClsidRoots) {
        Remove-RegKey -Root $root -SubKey "Software\Classes\CLSID\$($Component.Clsid)"
    }
    Remove-RegKey -Root $SharedRoot -SubKey "Software\Classes\$($Component.ProgId)"
    if ($Component.IsAddIn) {
        Remove-RegKey -Root $SharedRoot -SubKey "Software\Microsoft\VBA\VBE\6.0\Addins\$($Component.ProgId)"
        Remove-RegKey -Root $SharedRoot -SubKey "Software\Microsoft\VBA\VBE\6.0\Addins64\$($Component.ProgId)"
    }
}

Test-WindowsPowerShell
$resolvedDll = Resolve-AddInDll -Requested $DllPath -ConfigurationName $Configuration
Write-Host "DLL: $resolvedDll"

$assembly = [System.Reflection.Assembly]::LoadFrom($resolvedDll)
$idsType = $assembly.GetType('SupremeVBE.AddInIds', $true)
$friendlyName = [string]$idsType.GetField('FriendlyName').GetValue($null)
$description = [string]$idsType.GetField('Description').GetValue($null)
$components = New-Object System.Collections.ArrayList
$addInCount = 0
foreach ($component in (Get-ComComponents $assembly)) {
    Assert-ScalarText -Value $component.ProgId -Label 'ProgId'
    Assert-ScalarText -Value $component.Clsid -Label 'CLSID'
    Assert-ScalarText -Value $component.ClassName -Label 'クラス名'
    if ($component.IsAddIn -is [System.Array]) {
        throw "アドイン判定が複数のクラスに結合されています。"
    }
    [void]$components.Add($component)
    if ($component.IsAddIn) {
        $addInCount++
    }
}
if ($addInCount -eq 0) {
    throw "IDTExtensibility2 を実装した COM 公開クラスが DLL にありません。"
}

Write-Host ("アセンブリ: {0}" -f $assembly.FullName)
Write-Host ("COM クラス: {0} (アドイン入口 {1})" -f $components.Count, $addInCount)

$codeBase = (New-Object System.Uri $resolvedDll).AbsoluteUri
$shared = Open-UserHive -View ([Microsoft.Win32.RegistryView]::Default)
$clsidRoots = New-Object System.Collections.Generic.List[object]
try {
    if ([Environment]::Is64BitOperatingSystem) {
        $clsidRoots.Add((Open-UserHive -View ([Microsoft.Win32.RegistryView]::Registry64))) | Out-Null
        $clsidRoots.Add((Open-UserHive -View ([Microsoft.Win32.RegistryView]::Registry32))) | Out-Null
    }
    else {
        $clsidRoots.Add($shared) | Out-Null
    }

    foreach ($component in $components) {
        if ($Unregister) {
            Unregister-Component -ClsidRoots $clsidRoots -SharedRoot $shared -Component $component
            continue
        }

        foreach ($root in $clsidRoots) {
            Register-Clsid -Root $root -Component $component -AssemblyName $assembly.FullName -CodeBase $codeBase
        }
        Register-ProgId -Root $shared -Component $component
        if ($component.IsAddIn) {
            Register-VbeAddIn -Root $shared -Component $component -FriendlyName $friendlyName -Description $description
        }
    }
}
finally {
    foreach ($root in $clsidRoots) {
        if (-not [object]::ReferenceEquals($root, $shared)) {
            $root.Close()
        }
    }
    $shared.Close()
}

if ($WhatIfPreference) {
    Write-Host "WhatIf のためレジストリは変更していません。"
}
elseif ($Unregister) {
    Write-Host "SupremeVBE の HKCU 登録を解除しました。"
}
else {
    Write-Host "SupremeVBE を HKCU に登録しました。Excel をすべて閉じてから開き直し、Alt+F11 で確認してください。"
}
