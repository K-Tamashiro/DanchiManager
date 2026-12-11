# 自治会向け団地マネージャー（WPF / MVVM）

自治会向けの日本語アプリです。VB6 版の後継です。入居者情報は **この PC のローカル SQLite だけ** に置きます。ネットワーク送信はありません。

## 必要環境

- Windows 10 / 11
- Visual Studio 2022（17.14 以降）または .NET 10 SDK
- ワークロード: **.NET デスクトップ開発**

## 起動

1. `DanchiManager.sln` を開く
2. 構成は `Debug | Any CPU`
3. 開始（F5）

初回起動で `%AppData%\KINRIN\data\danchi.db` を作り、錦林の棟レイアウト（空室）を入れます。氏名は入りません。

## 既存の `danchi.db` を使う

ロックを外し（パスワードは従来どおり `1502`）、「データ保存先」から保存先（フォルダ、または .db ファイル）を指定します。
共有フォルダ（`\\サーバー\共有\...`）も指定できます。既存の DB があればそれを使い、なければ新規作成します（現在のデータのコピーも選べます）。
起動時に保存先が見つからない・開けない場合も、同じ選択ダイアログが開きます。
ネットワーク上の DB は WAL を使わず（`journal_mode=DELETE`）、書き込み待ちを30秒にして開きます。複数台から使えますが、同時に書き込めるのは1台ずつです。
テーブル `danchi` / `kaihi` の列名は VB6 版と揃えてあります。

## データの場所

| 用途 | 場所 |
|---|---|
| 既定 DB | `%AppData%\KINRIN\data\danchi.db` |
| 設定 | `%AppData%\KINRIN\danchi.settings.json` |
| バックアップ | 画面の「バックアップ」（SQLite の複製） |
| CSV | 「CSV出力」（UTF-8 BOM） |

ブラウザやクラウドには保存しません。

## 構成（MVVM）

```
View          MainWindow / *Window.xaml     {Binding ...}
ViewModel     MainViewModel ほか            INotifyPropertyChanged
Model         RoomRecord / Building         業務データ
Service       DatabaseService               SQLite（ローカル）
```

部屋カードは階ごとの `ItemsControl` + `UniformGrid` で表示します。行数・列数は棟の階数と部屋数に合わせて変わります。

## 画面

- メイン: 棟コンボ、部屋カード、件数、ロック
- 部屋編集: 氏名（IME 読み取りでフリガナ）、人数、バイク、自転車、電話、備考、会員、会費
- 棟編集: 階数・部屋数、4号飛ばし、部屋番号の手編集
- 駐車場 / 全棟集計 / 会費 / 封筒印刷 / 検索

印刷は Excel コンポーネントではなく、Windows の印刷ダイアログ（FlowDocument）です。

## 配布用Release（DIMと同じランタイム別インストール方式）

配布先には **.NET 10 Desktop Runtime（Windows x64）** が必要です。
通常ビルドの出力ではなく、次の発行コマンドで配布用ZIPを作成します。

```powershell
powershell -File .\scripts\Build-Release.ps1
```

`release` に `DanchiManager-v<バージョン>-win-x64.zip` を作成します。
ZIPを展開し、同梱ファイルを同じフォルダーに置いて `DanchiManager.exe` を実行してください。
SQLiteなどの必要なDLLは同梱しますが、.NET本体は同梱しません。
Visual Studioでは発行プロファイル `Release-win-x64` を選択することもできます。

## インストーラー

```powershell
powershell -File .\scripts\Build-Installer.ps1
```

Inno Setup 6 が必要です。`release\DanchiManager-Setup-<バージョン>.exe` を作成します（バージョンは `DanchiManager.csproj` の `<Version>`）。
`Program Files` にインストールし、スタートメニュー・デスクトップのショートカットとアンインストーラーを作ります。
DB と設定は `%AppData%\KINRIN`（または指定した保存先）に置くため、インストール先には書き込みません。アンインストールでもデータは削除しません。
.NET 10 Desktop Runtime（x64）は同梱しません。未導入の PC では、インストーラーが開始時に警告します。
