# 用語

| 用語 | 意味 |
| --- | --- |
| VBE | Visual Basic Editor。Excel などで `Alt+F11` で開くエディタ |
| VBIDE | VBE のオブジェクトモデル。`VBE`、`VBProject`、`VBComponent`、`CodeModule`、`CodePane`、`Windows` |
| IDTExtensibility2 | ホストがアドインをロードするときに呼ぶ COM インターフェイス。`OnConnection` から `OnBeginShutdown` まで |
| ProgID | 人が読む COM の名前。例: `SupremeVBE.Connect`。VBE のアドインキーの名前にもなる |
| CLSID | クラスの GUID。`InprocServer32` が DLL の場所を示す |
| LoadBehavior | `3` は起動時にロード。`0` はロードしない |
| Addins / Addins64 | `HKCU\Software\Microsoft\VBA\VBE\6.0\` の下。32 ビット VBE が Addins、64 ビット VBE が Addins64 を読む。`6.0` は現在の Office でもこの名前 |
| CodeModule | モジュールのソースを行単位で読む・書く API |
| CodePane | VBE が表示しているコードのペイン。デバッガはここにつながる |
| CreateToolWindow | `Windows` のメソッド。アドインがドッキングウィンドウを作るときに使う |
| ToolWindowPosition | ドック位置を VBE が覚えるための GUID。CLSID ではない |
| @Folder | モジュール先頭の注釈。仮想フォルダの予定している表現 |
| AnyCPU | 32 ビットプロセスでも 64 ビットプロセスでも読める IL。ホストのビット数に従う |
| mscoree.dll | .NET Framework の COM 活性化に使うネイティブ DLL。プロセスのビット数のものがロードされる |
| CCW | COM Callable Wrapper。.NET オブジェクトを COM から呼ぶための側 |
| HKCU | 現在のユーザーのレジストリ。管理者権限が要らない |
| CodeBase | GAC に入っていない .NET アセンブリの場所。`file:///` URL |
| csc.exe | .NET Framework に同梱の C# コンパイラ。`Framework64\v4.0.30319\csc.exe` は C# 5 まで。SDK の `dotnet build` とは別物 |
