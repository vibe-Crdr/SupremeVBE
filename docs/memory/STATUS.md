# 現状

更新: 2026-12-03

## いまの位置

段階 0 の骨格をリポジトリに置いた。VBE のプロセス内で動く .NET Framework 4.8 の COM アドインで、入口は `SupremeVBE.Connect`（`IDTExtensibility2`）。メニューと、ドッキング用のプレースホルダー（失敗時は別ウィンドウ）まで。

Excel 上でのロードは、まだ誰も確認していない。

## ツリー

- `src/SupremeVBE.AddIn/` — アドイン本体（`net48`、AnyCPU、強名なし）
- `tests/SupremeVBE.Tests/` — COM 識別子と登録契約のテスト
- `scripts/Register-SupremeVBE.ps1` — HKCU への登録と解除。`-WhatIf` あり
- `scripts/Build-WithFrameworkCsc.cmd` — SDK なし。付属の C# 5 `csc.exe` で `bin\csc\SupremeVBE.dll` を作る
- `.github/workflows/build.yml` — `windows-latest` で SDK の build / test / 登録 dry run と、付属 csc の build。csc の DLL は成果物 `SupremeVBE-net48-csc`
- `docs/ARCHITECTURE.md` — 設計
- `.cursor/agents/` — architect、vbe-com、test-writer、docs-ja
- `.cursor/rules/supremevbe.mdc` と `AGENTS.md` — 記憶、モデル、日本語

## 自動で見られること

- `dotnet build SupremeVBE.sln -c Release`。2026-12-03 に Linux（.NET SDK 8.0.428）で警告 0 件。同じ日の Actions（run 47025172165、commit `9f8077f`）でも成功
- `dotnet test`。この Linux では `net48` のテストホストが完走しなかった。上記の Actions では 3 件成功、失敗 0
- `powershell.exe -File scripts\Register-SupremeVBE.ps1 -WhatIf`。run 47025172165 で成功。COM クラス 2、アドイン入口 1。`SupremeVBE.Connect` は Addins と Addins64、`ToolWindowHost` は Control キーだけ。途中で配列が結合された失敗は GOTCHAS に残してある
- `scripts\Build-WithFrameworkCsc.cmd`。ソースは C# 5。2026-12-03 の Actions（run 47029302568、commit `2e6c04e`）で付属 `csc.exe` のビルド、検証、成果物 `SupremeVBE-net48-csc` のアップロードが成功した。同じ run の SDK ビルドもテスト 3 件成功。登録 dry run は COM クラス 2、アドイン入口 1

## 次の一手

1. Windows の Excel で README の手動確認を行い、結果を GOTCHAS に残す。特に `CreateToolWindow` が成功するか
2. 成功も失敗も、ログ `%APPDATA%\SupremeVBE\logs\supremevbe.log` の文言を添える
3. 段階 1 は、`VBProjects` / `VBComponents` のツリーと、ネイティブコードペインへのジャンプ

六つの目標機能（テーマ、ハイライト、テスト生成、AI、仮想フォルダ、Git）は未実装。方針は ARCHITECTURE のロードマップどおり、段階 1 の次は書き出しと Git。
