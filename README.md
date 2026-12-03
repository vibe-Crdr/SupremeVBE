# SupremeVBE

Excel の VBA エディター（VBE）を、モダンなコードエディターに近づけるアドインです。VBE のプロセスの中で動く COM アドインとして読み込まれます。

設計は [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md)、いまの到達点は [docs/memory/STATUS.md](docs/memory/STATUS.md) です。

## いまできること

- VBE の起動時にロードされる
- メニューバーに `SupremeVBE` が出る
- 「ツールウィンドウを表示」で、ドッキングできるプレースホルダー、またはそれに失敗したときの別ウィンドウが開く
- 「バージョン情報」でバージョンとログの場所を見る

配色、シンタックスハイライト、テスト生成、AI、仮想フォルダ、Git は、まだ入っていません。方針はアーキテクチャ文書にあります。

## 必要なもの

- Windows 10 または 11（.NET Framework 4.8 が入っています）
- ビルドは次のどちらかです
  - .NET SDK 8 以降があるときは `dotnet build`
  - SDK が無いときは、Windows に入っている `csc.exe`（下の「SDKなしでビルド」）
- 動作確認用の Office（32 ビットでも 64 ビットでもよい）。Excel を通常のユーザー権限で起動する。コンパイルには Office は要りません

このリポジトリのビルド確認は GitHub Actions の `windows-latest` でも行います。SDK でのビルドと、付属 `csc.exe` だけのビルドを別々に実行します。Linux 上では SDK によるコンパイルまでしかできません。

## ビルド

リポジトリのルートで次を実行します。

```powershell
dotnet build SupremeVBE.sln -c Release
```

成果物は `src\SupremeVBE.AddIn\bin\Release\net48\SupremeVBE.dll` です。

## SDKなしでビルド

.NET SDK も NuGet も無い Windows で、入っている .NET Framework 4.8 の C# コンパイラだけで `SupremeVBE.dll` を作ります。コンパイラは `C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe` です（32 ビットの Windows では `Framework` 側）。これは C# 5 までしか受け付けません。32 ビット用と 64 ビット用のどちらの `csc.exe` でも、出力は同じ AnyCPU の DLL です。Office のビット数に合わせてコンパイラを選ぶ必要はありません。

Office の `Microsoft.Vbe.Interop` や `Extensibility` は参照しません。必要な COM の形はソースに書いてあり、参照するのは Framework に入っている `System.dll`、`System.Drawing.dll`、`System.Windows.Forms.dll` だけです。Office が入っていない PC でもコンパイルできます。

コマンドプロンプトで、リポジトリのルートから次を実行します。

```bat
scripts\Build-WithFrameworkCsc.cmd
```

成果物は `bin\csc\SupremeVBE.dll` です。登録するときは、このパスを渡します。

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\scripts\Register-SupremeVBE.ps1 -DllPath .\bin\csc\SupremeVBE.dll
```

自分でビルドしない場合は、GitHub Actions の `framework-csc` ジョブが同じコマンドで作った DLL を成果物 `SupremeVBE-net48-csc` として残します。その run の Artifacts から `SupremeVBE.dll` を保存し、上の `-DllPath` にそのファイルを指定して登録します。Excel での動作はまだ確認していないので、GitHub Release には載せていません。

## 登録と解除

管理者権限は要りません。登録先は現在のユーザーの HKCU だけです。**Windows PowerShell 5.1** を使います。PowerShell 7（`pwsh`）では .NET Framework の DLL を正しく読めないため、スクリプトが止まります。

Excel をすべて閉じてから実行します。

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\scripts\Register-SupremeVBE.ps1
```

何が書かれるかだけ見るときは `-WhatIf` を付けます。

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\scripts\Register-SupremeVBE.ps1 -WhatIf
```

解除は次です。DLL が残っている必要があります。

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\scripts\Register-SupremeVBE.ps1 -Unregister
```

スクリプトは DLL の `ProgId` と `Guid` を読んで、次を書きます。

- `HKCU\Software\Classes\<ProgID>` と、32 ビット / 64 ビット両方の `CLSID\{...}\InprocServer32`
- `HKCU\Software\Microsoft\VBA\VBE\6.0\Addins\SupremeVBE.Connect`
- `HKCU\Software\Microsoft\VBA\VBE\6.0\Addins64\SupremeVBE.Connect`

`LoadBehavior` は 3（起動時にロード）です。DLL を別の場所へ移したら、もう一度登録してください。`CodeBase` は登録時のフルパスです。

## Windows で確認すること

ここから先は、Excel がインストールされた Windows でしか確認できません。

1. Excel をすべて閉じる
2. `dotnet build SupremeVBE.sln -c Release` が成功する
3. 上の登録コマンドがエラーなく終わる
4. `regedit` で `Addins` と `Addins64` の両方に `SupremeVBE.Connect` があり、`LoadBehavior` が `3` である
5. Excel を通常起動し、`Alt+F11` で VBE を開く
6. **アドイン** → **アドイン マネージャ** に SupremeVBE があり、ロード済みになっている
7. メニューバーに `SupremeVBE` があり、「バージョン情報」で `0.1.0.0` とログのパスが出る
8. 「ツールウィンドウを表示」でウィンドウが開く。ドッキングできるなら、イミディエイトウィンドウと同じように枠をドラッグしてドッキングできる。ログに `CreateToolWindow` の失敗があり、別ウィンドウで開いた場合も、この骨格としては許容する
9. メニューの操作が VBE をクラッシュさせない。Excel を閉じてもクラッシュしない
10. `%APPDATA%\SupremeVBE\logs\supremevbe.log` に `OnConnection` と `UI を初期化しました` が残っている
11. 解除してから Excel を開き直すと、メニューが消えている
12. 32 ビットと 64 ビットの Office が両方あるなら、もう一方でも 6 から 10 を行う

うまく出ないときの切り分け:

| 症状 | 見る場所 |
| --- | --- |
| アドインマネージャに名前がない | `Addins` と `Addins64` のどちらを、起動した Excel のビット数が読んでいるか。登録スクリプトをもう一度実行する |
| 一覧にあるがロードされない | `LoadBehavior`。ログが無いなら CLR まで到達していない。DLL のパス、`InprocServer32`、Excel を管理者として実行していないかを確認する |
| ロードされるがメニューが無い | ログの `ActiveMenuBar` と「メニューバーが見つかりません」 |
| メニューはあるがクリックできない | ログの接続ポイント。ボタンの参照が切れていないかは、次回の修正ポイント |
| 別ウィンドウになる | ログの `CreateToolWindow`。失敗理由を [docs/memory/GOTCHAS.md](docs/memory/GOTCHAS.md) に残す |

ログが最初から無い場合、例外はアドインのコードに入る前です。

## 開発の約束

エージェント向けの作業規約は [AGENTS.md](AGENTS.md) です。利用者向けの文書は日本語で書きます。
