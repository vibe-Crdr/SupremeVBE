# SupremeVBE アーキテクチャ

この文書は、Excel の VBA エディター（VBE）をモダンなコードエディターに近づけるアドインの、最初の設計判断です。実装の現状と次の作業は [docs/memory/STATUS.md](memory/STATUS.md)、判断の履歴は [docs/memory/DECISIONS.md](memory/DECISIONS.md)、落とし穴は [docs/memory/GOTCHAS.md](memory/GOTCHAS.md) に分けてあります。

## 結論

SupremeVBE は **VBE のプロセス内で動く COM アドイン** にします。中身は **C# / .NET Framework 4.8** のクラスライブラリで、入口クラス `SupremeVBE.Connect` が `IDTExtensibility2` を実装します。登録は管理者権限のない **HKCU** だけです。32 ビット Office と 64 ビット Office の両方に、同じ AnyCPU の DLL を載せます。

画面の骨格は次の二つです。

- VBE のメニューバーに `SupremeVBE` メニューを足す
- `Windows.CreateToolWindow` でドッキングできるプレースホルダーを出す。これが失敗したときは、VBE のメインウィンドウをオーナーにしたモードレスフォームに切り替える

コードペインそのものの描画は置き換えません。VBE が自分で描いているウィンドウを、サブクラスして塗り替える方式は採りません。

## なぜこの形か

やりたいことは「Excel のリボンにボタンを足す」ではなく、「VBE を開いたときに、その中で動く」ことです。これを満たす公開の入り口は、VBIDE が読む COM アドインです。VBE は起動時にレジストリを見て `IDTExtensibility2` のクラスを `CoCreateInstance` し、同じプロセスにロードします。Rubberduck や MZ-Tools もこの形です。

.NET Framework 4.8 を選んだ理由は次のとおりです。

- Windows 10 / 11 にランタイムが入っている。利用者に別のランタイムを入れさせなくてよい
- AnyCPU の DLL 一つで、32 ビットの Excel と 64 ビットの Excel の両方に載る。COM の実体は `mscoree.dll` で、プロセスのビット数に合った CLR が同じ DLL を読む
- Office の COM アドインとして長年使われている活性化の仕方である
- ソースは C# 5 に制限する。SDK の無い PC でも、Windows に入っている `csc.exe` だけで同じ DLL を作るためである。Office のプライマリ相互運用アセンブリは参照しない。`IDTExtensibility2` などはソースに定義し、コンパイル時の参照は Framework 同梱の `System.dll`、`System.Drawing.dll`、`System.Windows.Forms.dll` だけにする

メニューとツールウィンドウは、VBE が最初から持っている拡張点です。メニューは Office のコマンドバー、ドッキングウィンドウは `VBIDE.Windows.CreateToolWindow` です。後者は VB6 の資料に出てくる API ですが、Office の VBE でも、アドインのインスタンスと COM から作れる ActiveX コントロールの ProgID を渡すと使えます。

## 比較した代替

| 案 | 採らない理由 |
| --- | --- |
| Excel の `.xlam` や VSTO、Excel-DNA | Excel には載るが、VBE のアドインとしてはロードされない。VBE のメニューやツールウィンドウに届かない |
| .NET 8 以降の COM ホスト（`comhost.dll`） | 32 ビット用と 64 ビット用で別のネイティブホストが要る。利用者の PC に対応するランタイムが要る。VBE での実績が .NET Framework より薄い |
| twinBASIC / VB6 | VBE アドインとしては自然で、64 ビットも twinBASIC なら作れる。ただし AvalonEdit、Git、HTTP の AI クライアントまで含めると C# のライブラリの方が先に進む |
| C++ / ATL | プロセス内 COM としては最も素直。機能を足すたびにコストが高い |
| コードペインのサブクラスで独自描画 | IME、選択、デバッガ、Office の更新で壊れやすい。VBE の描画と戦うことになる |
| `VBE7.DLL` のパレットを書き換えて暗い色を出す | 管理者権限が要り、Office の更新で消える。サポート対象にしない |

Rubberduck は同じ土俵の先行実装です。参照するのは「VBE で何ができて何ができないか」までで、コードはコピーしません。

## VBE がアドインを読む手順

1. VBE が `HKCU\Software\Microsoft\VBA\VBE\6.0\Addins`（32 ビット）または `Addins64`（64 ビット）を列挙する。ここの `6.0` は古い名前のままで、新しい Office でもこのキーです
2. `LoadBehavior` が 3（起動時にロード）のサブキーを採用する。サブキー名が ProgID
3. `HKCU\Software\Classes\<ProgID>\CLSID` から CLSID を得る
4. 32 ビットプロセスは `Classes\Wow6432Node\CLSID`、64 ビットプロセスは `Classes\CLSID` の `InprocServer32` を読む
5. `mscoree.dll` が `Assembly` と `CodeBase` を見て .NET Framework 4.8 のクラスを作る
6. `IDTExtensibility2.OnConnection` が呼ばれる。引数の `Application` は `VBE` オブジェクト、`AddInInst` は `CreateToolWindow` に渡すアドインインスタンス

`OnConnection` の `ConnectMode` が起動時（`ext_cm_Startup`）のときは、VBE 自身の構築が終わっていないことがあります。メニューとウィンドウは `OnStartupComplete` まで遅らせます。アドインマネージャから後でロードされたときは `ext_cm_AfterStartup` で、`OnStartupComplete` が来ないことがあるので、その場で UI を作ります。

例外は `OnConnection` の外へ出しません。ログは `%APPDATA%\SupremeVBE\logs\supremevbe.log` です。CLR に到達する前の失敗（レジストリ違い、DLL の欠落）は、このログには残りません。

## 32 ビットと 64 ビット

| 見るもの | 32 ビット Office | 64 ビット Office |
| --- | --- | --- |
| アドイン一覧 | `...\VBE\6.0\Addins\<ProgID>` | `...\VBE\6.0\Addins64\<ProgID>` |
| CLSID | `HKCU\Software\Classes\Wow6432Node\CLSID\{...}` | `HKCU\Software\Classes\CLSID\{...}` |
| 読み込む CLR | 32 ビットの .NET Framework 4.8 | 64 ビットの .NET Framework 4.8 |

登録スクリプトは、64 ビット Windows では CLSID を両方のレジストリビューに書きます。`InprocServer32` の既定値はパスではなく `mscoree.dll` です。活性化したプロセスが、自分のビット数の `mscoree.dll` をロードします。`CodeBase` は同じ AnyCPU DLL です。

ProgID と `VBE\6.0\Addins` / `Addins64` は WOW64 でリダイレクトされないので、片方に書けば両方のプロセスから見えます。アドイン一覧は `Addins` と `Addins64` の両方に同じ ProgID を書きます。

HKCU への COM 登録は、昇格したプロセスからは見えません。Excel を「管理者として実行」すると、このアドインはロードされないことがあります。通常のユーザー権限で起動してください。

`regasm /codebase` は使いません。あれは HKLM に書き、管理者権限が要ります。

アセンブリは現時点では強名署名していません。`Assembly` 値は `PublicKeyToken=null` になります。デスクトップの完全信頼で `CodeBase` から読む分にはこれで足ります。ホストが強名を要求するようであれば、そのときに署名を足します。

## この骨格が行うこと

- VBE 起動時にロードされる COM アドインとして登録できる
- メニューバーに `SupremeVBE` を出し、「ツールウィンドウを表示」と「バージョン情報」を実行できる
- 可能ならドッキングできるツールウィンドウを出す。だめなら VBE に従属する別ウィンドウを出す
- 失敗はメッセージボックスとログに残し、VBE を落とさない

まだやらないことは、配色、ハイライト、テスト生成、AI、仮想フォルダ、Git です。方針だけを下に書きます。

## 機能ごとの実現方針

### 1. 見た目とテーマ

VBE のコードペインは、アドインからスタイルシートを当てられるコントロールではありません。公開されている見た目の設定は、レジストリの限られた項目です。

- 場所: `HKCU\Software\Microsoft\VBA\7.1\Common`（Office 2013 以降の VBA 7.1）。Office 2010 は `7.0`
- `FontFace`、`FontHeight`、`FontCharSet`
- `CodeForeColors` と `CodeBackColors` は RGB ではなく、16 色パレットの番号。パレット本体は `VBE7.DLL` の中にある

したがって「フォントを Consolas や Cascadia にする」「コメントとキーワードの色を、用意された番号の範囲で暗い組み合わせにする」まではアドインからできます。任意の RGB や、トークンごとの自由なテーマは、DLL を書き換えることになり、更新で消えます。それはやりません。

本命の見た目は、後述の自前エディター側で作ります。ネイティブのコードペインは、デバッグ実行とブレークポイントのために残します。

### 2. シンタックスハイライト

VBE の色分けは、おおよそ次の種類だけです。標準、選択、構文エラー、実行行、ブレークポイント、コメント、キーワード、識別子、ブックマーク、呼び出し元。文字列リテラルや数値の独立した色はありません。

これより細かいハイライトは、コードペインを塗るのではなく、**ドッキングウィンドウの中に別のエディターを置く** ことで実現します。第一候補は **AvalonEdit**（WPF）です。WinForms の `ElementHost` で `CreateToolWindow` の中に載せられます。VBA の文法は自分で定義します。

WebView2 と Monaco はハイライトの品質は高いですが、ActiveX のツールウィンドウとの重なり、WebView2 ランタイム、プロセス内ブラウザの重さが先に来ます。最初のエディターにはしません。

編集内容は `CodeModule` の行 API（`Lines`、`InsertLines`、`DeleteLines`、`ReplaceLine`）と同期します。キャレット、Undo、VBE 側で同時に行われた編集の突き合わせが難しいので、最初は「このウィンドウがアクティブなモジュールの編集面」とし、デバッガはネイティブペインに残します。

### 3. テストコード生成

`CodeModule` の `ProcOfLine`、`ProcStartLine`、`ProcCountLines`、`ProcBodyLine` でプロシージャを列挙できます。選んだプロシージャに対して、標準モジュールへテスト手続きの雛形を挿入します。

最初のランナーは、このアドイン自身が挿入する小さなものにします。Rubberduck の `@TestMethod` への出力は、後から選べるようにしてよいですが、Rubberduck のインストールは必須にしません。

プロジェクトがパスワードで保護されていると、コードの読み書きはできません。ドキュメントモジュール（`ThisWorkbook` やシート）は標準モジュールのようには削除できないので、テストは標準モジュールに置きます。

### 4. AI

選択範囲か、キャレット位置のプロシージャを、利用者が明示的に送ったときだけ LLM に出します。送り先は OpenAI 互換の HTTP API とし、エンドポイントとモデル名は設定で変えます。API キーは `%APPDATA%\SupremeVBE\` に置き、Windows では DPAPI で保護します。

結果はツールウィンドウに出し、利用者が適用を選んだときだけ `CodeModule` を書き換えます。バックグラウンドでコードを送る機能は入れません。

### 5. 仮想フォルダ

VBIDE にフォルダ API はありません。ネイティブのプロジェクトエクスプローラーは並べ替えられません。

モジュール先頭の注釈 `'@Folder("会計.請求")` を、ツールウィンドウのツリーがフォルダとして表示します。注釈はエクスポートすれば Git に乗ります。フォルダは実体ではなく、注釈の描画です。モジュール名はプロジェクト内で一意のままです。空のフォルダは、それを指すモジュールが無い限り存在しません。

ドラッグで移動する操作は、この注釈を書き換えることで実現します。

### 6. Git

`VBComponent.Export` は `.bas` / `.cls` / `.frm` を書き出せます。取り込みは `VBComponents.Import` ですが、同名があると別名で増えるため、標準モジュールとクラスは消してから取り込みます。ドキュメントモジュールは削除できないので、`CodeModule` の行を置き換えます。フォームの `.frx` はバイナリのまま扱います。

差分とコミットは、利用者がインストールした `git.exe` を呼び出します。ライブラリで Git を再実装しません。書き出し先のディレクトリは利用者が選びます。

## リスクと制限

- このアドインは Excel 専用の登録ではありません。Word や Access の VBE でも同じ HKCU キーを読みます。Excel の型には依存しないでください
- .NET Framework のアドインが他にもあると、プロセス内の CLR が衝突することがあります。読み込みに失敗したら、他の VBE アドインを外して切り分けます
- `CreateToolWindow` に渡す UserControl は、本来は ActiveX としての寿命管理（`IOleObject`）を丁寧にやる必要があります。骨格は WinForms の COM 公開に頼っています。リサイズや終了時のリークは、Windows 上で確認してから本実装に進みます。失敗しても別ウィンドウで操作は続けられます
- コマンドバーのクリックは接続ポイントです。ボタンとシンクの参照を切ると、クリックが黙って死にます。メニュー名は言語で変わるので、`ActiveMenuBar` を使い、ダメなら種類がメニューバーのバーを探します
- `Window.HWnd` はタイプライブラリ上は 32 ビットの `Long` です。64 ビットでハンドルが 32 ビットに収まらないと、オーナー指定が外れます
- 保護された VBA プロジェクト、ドキュメントモジュール、フォームの `.frx` は、エクスポートとテスト生成の例外です
- ドッキング位置は `ToolWindowPosition` の GUID で VBE が記憶します。これは CLSID ではないので、COM 登録には書きません
- ビルドと単体テストは Excel なしでできます。ロード、メニュー、ドッキング、フォールバックは Windows 上の Office でしか確認できません

## ロードマップ

| 段階 | 内容 | 狙い |
| --- | --- | --- |
| 0（この骨格） | ロード、メニュー、ツールウィンドウ、HKCU 登録、CI | VBE の中で動くことを先に固定する |
| 1 | `VBProjects` / `VBComponents` のツリーと、ネイティブコードペインへのジャンプ | 読み取り API を固める |
| 2 | エクスポート / インポートと `git status` / `diff` / `commit` | 機能 6。安定した VBIDE API の上に乗る |
| 3 | `@Folder` の仮想フォルダ | 機能 5。ツリーの見方を足す |
| 4 | レジストリのフォントと、パレット番号の範囲の配色プリセット | 機能 1 の弱い版。これだけでテーマ完了にはしない |
| 5 | AvalonEdit と `CodeModule` の同期 | 機能 1 と 2 の本命 |
| 6 | テスト雛形の生成 | 機能 3。プロシージャの読み書きが固まってから |
| 7 | 説明、補完、リファクタ提案の AI | 機能 4。送信は常に明示操作 |

先に Git とフォルダを置くのは、エディター置換と AI の両方が「モジュールを正しく読む・書く」に依存するからです。配色レジストリは早いですが、表現力が足りないので、テーマ機能の完了条件にはしません。

## ビルドできること

ソリューションは `net48` です。開発マシンに Office の PIAs は要りません。`IDTExtensibility2` とコマンドバーの接続ポイントは、このリポジトリのソースで COM インターフェイスとして定義しています。CI は `windows-latest` で `dotnet build` と `dotnet test`、および登録スクリプトの `-WhatIf` を実行します。

Windows での手順は [README](../README.md) にあります。
