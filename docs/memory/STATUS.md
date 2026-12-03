# 現状

更新: 2026-12-03

## いまの位置

段階 0 の骨格をリポジトリに置いた。VBE のプロセス内で動く .NET Framework 4.8 の COM アドインで、入口は `SupremeVBE.Connect`（`IDTExtensibility2`）。メニューと、ドッキング用のプレースホルダー（失敗時は別ウィンドウ）まで。

Excel 上でのロードは、まだ誰も確認していない。

## ツリー

- `src/SupremeVBE.AddIn/` — アドイン本体（`net48`、AnyCPU、強名なし）
- `tests/SupremeVBE.Tests/` — COM 識別子と登録契約のテスト
- `scripts/Register-SupremeVBE.ps1` — HKCU への登録と解除。`-WhatIf` あり
- `.github/workflows/build.yml` — `windows-latest` で build、test、登録の dry run
- `docs/ARCHITECTURE.md` — 設計
- `.cursor/agents/` — architect、vbe-com、test-writer、docs-ja
- `.cursor/rules/supremevbe.mdc` と `AGENTS.md` — 記憶、モデル、日本語

## 自動で見られること

- `dotnet build SupremeVBE.sln -c Release`。2026-12-03 に Linux（.NET SDK 8.0.428）で警告 0 件の Release ビルドが通った
- `dotnet test`。テストは `net48` 向けにコンパイル済み。この Linux ではテストホストが完走しなかったので、実行は GitHub Actions の `windows-latest` に任せる
- `powershell.exe -File scripts\Register-SupremeVBE.ps1 -WhatIf`。2026-12-03 の最初の Actions（run 47024174726）では build と test は成功し、この dry run だけが `Argument types do not match` で失敗した。原因と修正は GOTCHAS に書いた。再実行の結果はまだ出ていない

## 次の一手

1. Windows の Excel で README の手動確認を行い、結果を GOTCHAS に残す。特に `CreateToolWindow` が成功するか
2. 成功も失敗も、ログ `%APPDATA%\SupremeVBE\logs\supremevbe.log` の文言を添える
3. 段階 1 は、`VBProjects` / `VBComponents` のツリーと、ネイティブコードペインへのジャンプ

六つの目標機能（テーマ、ハイライト、テスト生成、AI、仮想フォルダ、Git）は未実装。方針は ARCHITECTURE のロードマップどおり、段階 1 の次は書き出しと Git。
