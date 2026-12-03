# 決定ログ

新しい決定は日付の新しいものを上に足す。捨てた案も理由を残す。

## 2026-12-03 アドインのソースは C# 5、ビルドは付属の csc でもできる

会社の PC には .NET SDK が無く、あるのは .NET Framework 4.8 と `C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe` だけである。この csc は C# 5 までしかコンパイルしない。文字列補間、`nameof`、`?.`、式本体のメンバー、get だけの自動プロパティ、呼び出し側での `out` 変数宣言、型パターンの `switch`、`#nullable` はアドイン本体に置かない。テストプロジェクトは SDK のままなので、この制限の外である。

参照は NuGet も Office の PIA も使わない。`Microsoft.Vbe.Interop` や `Extensibility` は Office のインストール先にあり、GitHub の `windows-latest` にも会社 PC の「Office が無い状態でのコンパイル」にも置けない。`IDTExtensibility2` とコマンドバーの接続ポイントはソースに定義してある。csc が参照するのは `csc.exe` と同じディレクトリの `System.dll`、`System.Drawing.dll`、`System.Windows.Forms.dll` だけである。

ビルド済み DLL は CI の成果物 `SupremeVBE-net48-csc` として残す。GitHub Release には載せない。この DLL はまだ Excel で確認しておらず、未マージのブランチからリポジトリの公開バージョンを切ると、動く成果物と誤解される。

## 2026-12-03 記憶は git 上の Markdown にする

クラウドのエージェントは毎回新しい VM で始まる。VM の中だけに残るメモは次に届かない。`docs/memory/` をコミットする方式なら、差分レビューもでき、日本語のまま読める。

MCP は足さなかった。

- `@modelcontextprotocol/server-memory` は、この VM で秘密情報なしに起動できた（`npx -y @modelcontextprotocol/server-memory` が `Knowledge Graph MCP Server running on stdio` を出して待ち受けた）。ただし保存先はファイルで、次の VM に残すには結局 git に載せる。Markdown と二重になり、エージェントがツールを呼び忘れれば読まれない。`npx` は初回にネットワークへ依存する
- `mcp-memory-service` はこのセッションのツール一覧に無く、接続できなかった。サーバと自前のデータベースが要る
- codebase-memory（呼び出しグラフの索引）も、このセッションには接続されていない。索引は VM ごとに作り直しで、いまのリポジトリはファイルを直接読んだ方が確かである
- ユーザ環境の knowledge graph は空で、リポジトリの外にある。次のクラウドエージェントが同じサーバを持っている保証がない

`.cursor/mcp.json` は置いていない。

## 2026-12-03 モデルは Grok 4.7、xhigh、Fast オフ

プロジェクトのサブエージェントは `.cursor/agents/*.md` の `model` に `"grok-4.7[reasoning_effort=xhigh,fast=false]"` を書く。Cursor のサブエージェント文書は、モデル ID に `[fast=false]` や努力値を付けられると説明している。Grok 4.7 の努力値のパラメータ名は `reasoning_effort` で、`effort=` では解決されない（Cursor フォーラムでのスタッフ回答。`grok-4.7-high[fast=false]` のようにスラッグと括弧を混ぜる形も認識されない）。

Task ツールが受け付けるスラッグは別一覧で、Fast なしの xhigh は `grok-4.7-xhigh` である。ファイルの frontmatter にはこのスラッグを書かない。

この形式でピンできる。IDE が frontmatter を無視して親モデルへ戻す既知の不具合はある。その場合でも AGENTS.md が親に同じ設定を要求する。

## 2026-12-03 アドインはプロセス内の .NET Framework 4.8 COM

`IDTExtensibility2` を実装し、VBE が `HKCU\...\VBE\6.0\Addins` と `Addins64` からロードする。Excel の VSTO や `.xlam` は VBE の中では動かない。NET 8 の comhost はビット数ごとにネイティブホストが要り、ランタイムのインストールも要る。twinBASIC と C++/ATL は COM としては成立するが、この先のエディターと HTTP と Git を C# のライブラリで進める。

アセンブリは AnyCPU で、強名は付けない。`CodeBase` と `PublicKeyToken=null` で HKCU から読む。管理者の `regasm` は使わない。

## 2026-12-03 ツールウィンドウは CreateToolWindow、失敗時は別ウィンドウ

ドッキングの公開 API は `Windows.CreateToolWindow` である。ProgID `SupremeVBE.ToolWindowHost` の WinForms `UserControl` を渡す。ActiveX の寿命管理を本格的にやる前に、失敗してもメニューから使えるよう、VBE メインウィンドウをオーナーにしたフォームへ切り替える。

コードペインのサブクラス描画と、`VBE7.DLL` のパレット書き換えはしない。

## 2026-12-03 六機能の順番

1. テーマの本命は自前エディター。レジストリのフォントとパレット番号は弱い先行機能に留める
2. ハイライトは AvalonEdit。Monaco / WebView2 は最初のエディターにしない
3. テスト生成は、プロシージャ読み書きの後。Rubberduck 必須にはしない
4. AI は明示操作のときだけ送り、適用も明示
5. 仮想フォルダは `@Folder` 注釈。ネイティブのプロジェクトエクスプローラーは変更しない
6. Git は `Export` / `Import` と `git.exe`。ドキュメントモジュールは行の置き換え

段階 0 の次はモジュールツリー、その次が書き出しと Git。理由は、エディターと AI が同じ読み書きに依存するため。
