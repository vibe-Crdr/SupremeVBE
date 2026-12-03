# 落とし穴

再現したものと、Windows で確認するまで断定しないものを分ける。確認が終わったら「未確認」を外すか、結果を足す。

## 実装で踏まないこと

- `OnConnection` の `ConnectMode` が `Startup` のとき、VBE はまだ構築中のことがある。メニューと `CreateToolWindow` は `OnStartupComplete` まで遅らせる。アドインマネージャからのロードは `AfterStartup` で、`OnStartupComplete` が来ないことがあるので、その場で UI を作る
- `OnConnection` から例外を外へ出さない。ログに残して VBE を生かす
- コマンドバーのボタン、接続ポイント、シンクの参照をフィールドに残す。GC されるとクリックが黙って止まる
- メニューバーの名前は UI 言語で変わる。`ActiveMenuBar` を試し、失敗したら種類がメニューバーのバーを探す
- `Window.HWnd` はタイプライブラリ上 32 ビットの `Long`。64 ビットのハンドルが切れないか、フォールバックウィンドウのオーナーで確認する
- `CreateToolWindow` の第 4 引数（`ToolWindowPosition`）はドック位置の ID であり、CLSID ではない。COM 登録には書かない
- `Marshal.ReleaseComObject` を終了順序なしに呼ばない。RCW を壊してシャットダウン時に落ちることがある
- 登録スクリプトは Windows PowerShell 5.1（`powershell.exe`）。`pwsh` では止めるようにしてある
- Windows PowerShell 5.1 で `List[object]` を `@()` に包むと、`PSToObjectArrayBinder` が `Argument types do not match` を投げる。2026-12-03 の Actions（run 47024174726 と 47024526058）で再現した
- その次の run 47024813156 は終了コード 0 だったが、配列を `return ,$array` したあと呼び出し側の `@()` が包み直した。`ProgId` と CLSID が空白で連結され、`SupremeVBE.Connect` と `ToolWindowHost` が 1 件の登録になった。件数表示も 1 だった。COM クラスは 1 件ずつ `Write-Output` し、受け側は `ArrayList` に積む。空白を含む ProgId はスクリプトが失敗させる。修正後の run 47025172165 では COM クラス 2、アドイン入口 1 になり、キーは分かれた
- パラメータ名を型アクセラレータと同じにしない（`param([Guid]$Guid)` など）。別の呼び出しで同じ例外になる
- `Type.GetCustomAttributes(Type, bool)` はオーバーロード解決に失敗することがある。`GetCustomAttributes($false)` で取って `-is` で選ぶ
- 64 ビット Windows では CLSID を Registry64 と Registry32 の両方に書く。パスに `Wow6432Node` を自分で足しつつ `RegistryView.Registry32` を使うと、二重になって正しいキーを外す
- `InprocServer32` の既定値は `mscoree.dll`。フルパスにするとビット数を間違える
- ProgID と `VBE\6.0\Addins` はリダイレクトされない。CLSID はされる
- Excel を管理者として実行すると、HKCU の登録が見えないことがある
- アドインの登録キーは Excel 専用ではない。Word や Access の VBE でもロードされる
- 日本語を含む `.ps1` は UTF-8 BOM にする。無いと Windows PowerShell 5.1 が ANSI とみなす
- アドイン本体は C# 5。Framework 付属の `csc.exe` はそれより新しい構文を拒否する。SDK のプロジェクトは `<LangVersion>5</LangVersion>` にしてある
- `AssemblyVersion` は `SupremeVBE.AddIn.csproj` と `scripts/FrameworkAssemblyInfo.cs` の両方にある。csc ビルドは後者を使い、CI が csproj の値と一致するか見る
- `scripts/Build-WithFrameworkCsc.cmd` は `src/SupremeVBE.AddIn` 以下の `*.cs` をすべて渡す。ソースの文字コードは UTF-8 で、csc には `/codepage:65001` を付ける。付けないと、日本語以外の ANSI コードページで文字列が壊れる
- csc の出力は `bin\csc\SupremeVBE.dll`。SDK の `bin\Release\net48` とは別ファイルなので、登録時は `-DllPath` で渡す

## Windows でまだ確認していないこと

- `CreateToolWindow` がこの UserControl で実際にドッキングウィンドウを作るか。失敗するとログに残り、別ウィンドウになる。骨格としては許容するが、理由の HRESULT はここに残す
- コマンドボタンの `IConnectionPoint.Advise` が VBE のコマンドバーで届くか
- 起動時の例外で `LoadBehavior` が 3 以外に戻るか。Office の COM アドインでは起きうる。VBE で同じかは未確認
- ツールウィンドウのリサイズと、VBE 終了時のリークまたはクラッシュ
- 強名なしの `CodeBase` を、この VBE が拒否しないか
