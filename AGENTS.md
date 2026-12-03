# SupremeVBE のエージェント向け規約

利用者向けの文書（`README.md` と `docs/`）は日本語で書く。識別子、レジストリパス、コマンドは英語のまま残してよい。

## 記憶

作業を始める前に、次を読む。

- `docs/memory/STATUS.md`
- `docs/memory/DECISIONS.md`
- `docs/memory/GOTCHAS.md`
- `docs/memory/GLOSSARY.md`

作業を終える前に `STATUS.md` を、いまのツリーと次の一手に合わせる。方針を変えたら `DECISIONS.md`、再現した落とし穴は `GOTCHAS.md` に、日付（YYYY-MM-DD）付きで一行以上残す。秘密情報は書かない。

この記憶は git 上のファイルが正である。クラウドの VM は毎回まっさらなので、VM の中だけに残したメモは次のエージェントに届かない。

## モデル

Grok 4.7、推論は xhigh、Fast はオフ。

- `.cursor/agents/` の `model` は `grok-4.7[reasoning_effort=xhigh,fast=false]`（YAML では引用する）
- Task ツールへスラッグを渡すときは `grok-4.7-xhigh`。`-fast` は付けない
- Grok 4.7 の努力値のキーは `reasoning_effort` である。`effort=` は 4.7 では解決されない

## サブエージェント

実装や調査は、仕事に合うものへ渡す。

| 名前 | 渡す仕事 |
| --- | --- |
| `architect` | 設計の見直し、ロードマップ、PR の意図とリスク |
| `vbe-com` | `IDTExtensibility2`、レジストリ、コマンドバー、ツールウィンドウ |
| `test-writer` | Excel なしで回せるテストと CI |
| `docs-ja` | README、アーキテクチャ、メモリ文書の日本語 |

## 確認の境界

この環境には Excel が無い。`dotnet build` と、CI が実行する `dotnet test`、Framework 付属 `csc.exe` のビルド、登録スクリプトの `-WhatIf` までが自動で確認できる範囲である。VBE へのロード、メニュー、ドッキングは README の手動確認に書き、動いたことにしない。アドイン本体のソースは C# 5 のままにする。

設計の全体は `docs/ARCHITECTURE.md` を読む。
