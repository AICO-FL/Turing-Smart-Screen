# Turing Smart Screen テストツール

USB接続のTuring Smart Screenを制御するためのWindowsアプリケーションです。

## 機能

### 📡 接続機能
- **自動検出**: デバイスの自動検出と接続
- **自動接続**: 起動時に前回接続したデバイスへ自動接続
- **管理者権限**: ハードウェアセンサー（CPU温度）へのアクセス

### 🖼️ 起動時ロゴ表示
- 管理画面で画像を設定可能（PNG、JPG、BMP、GIF対応）
- 接続時に2秒間表示
- 画面サイズに自動リサイズ（アスペクト比維持）
- 白背景で中央配置

### 📝 テキスト表示
- 任意の位置にテキスト表示
- フォントサイズ、色、背景色のカスタマイズ
- 日本語対応（メイリオフォント使用）

### 📊 システムモニター（リアルタイム表示）
かっこいいデザインのリアルタイムシステム情報表示
- **日付と時刻**: 「2025年10月19日　土曜日 15:30:45」形式
- **CPU使用率**: プログレスバーで視覚化（緑→赤のグラデーション）
- **CPU温度**: LibreHardwareMonitor使用、温度に応じた色変化（青→緑→黄→赤）
- **メモリ使用率**: プログレスバーで視覚化（黄→赤のグラデーション）
- **更新間隔**: 1秒
- **デザイン**: サイバー風のネオンカラー、アンチエイリアス処理

### 📜 マーキー（文字スクロール）
- 右から左へ文字をスクロール表示
- 速度調整可能（10〜500ms）
- カスタマイズ可能なテキスト

### ₿ ビットコイン価格モニター
- CoinGecko APIを使用（無料・認証不要）
- リアルタイム価格表示（USD/JPY）
- 複数時間足対応（30分、1時間、4時間、日足、週足）
- ローソク足チャート表示（移動平均線付き）
- 5秒ごとに時間足を自動切り替え
- 価格は60秒ごとに更新（API制限対策）

### 📧 Gmail監視機能（Gmail API版）
- **Gmail API使用**で安定した監視（GmailのUI変更に影響されない）
- **ワンクリック設定**: Chrome拡張機能で「Googleで接続する」だけ
- **自動認証**: chrome.identity APIで認証を自動処理
- 新着メールを60秒ごとに自動検出
- デバイスに送信者、件名、本文を表示
- Windows通知も表示
- Native Messaging経由で安全に通信
- テストメール送信機能付き
- トークン自動更新で再ログイン不要

### ⚙️ 画面設定
- **輝度調整**: 0〜100%
- **画面向き**: 縦、横、縦（反転）、横（反転）
- **画面クリア**: ワンクリックでクリア
- **🆘 画面リセット**: ハードウェアリセット（緊急用）

### 📄 ログ機能
- exeと同じフォルダーに`log`フォルダーを自動作成
- 実行日時付きログファイル（例：`TuringScreen_20251019_153045.log`）
- エラー、情報、デバッグログを記録
- CPU温度取得の詳細ログ

## 動作環境

### 必須要件
- **OS**: Windows 10/11
- **ディスプレイ**: Turing Smart Screen（Rev. A）
- **接続**: USB接続
- **.NET**: .NET 8.0 以降

### 推奨環境
- **管理者権限**: CPU温度取得に必要

## インストール

### 必要なパッケージ
プロジェクトは以下のNuGetパッケージを使用しています：

```xml
<PackageReference Include="System.IO.Ports" Version="8.0.0" />
<PackageReference Include="System.Management" Version="8.0.0" />
<PackageReference Include="LibreHardwareMonitorLib" Version="0.9.3" />
```

### ビルド方法

1. Visual Studio 2022以降を開く
2. `TuringScreenTest.sln`を開く
3. ビルド構成を「Release」に設定
4. F5キーでビルド＆実行

または、コマンドラインから：

```bash
cd TuringScreenTest
dotnet build -c Release
```

## 使い方

### 初回起動

1. **管理者権限で実行**（CPU温度取得とNative Messaging Hostに必要）
2. アプリが起動すると自動的にデバイスを検出
3. 検出されたら自動接続
4. バックグラウンドでGmail監視を開始（Chrome拡張機能がインストールされている場合）

### 手動接続

1. 「COMポート」のドロップダウンから選択
2. 「接続」ボタンをクリック
3. または「自動検出」ボタンでデバイスを検索

### ロゴ画像の設定

1. 「🖼️ 起動時ロゴ設定」セクション
2. 「画像を選択」ボタンをクリック
3. 画像ファイルを選択（PNG、JPG推奨）
4. 次回接続時から自動表示

### システムモニターの使用

1. デバイスに接続
2. 「📊 システムモニター」セクション
3. 「モニター開始」ボタンをクリック
4. 画面に時刻、CPU使用率、温度、メモリ使用率が表示される

停止方法：
- 「停止」ボタンをクリック
- 「画面クリア」ボタンをクリック（自動停止）
- 「🆘 画面リセット」をクリック（自動停止）

### ビットコイン価格モニターの使用

1. デバイスに接続
2. 「₿ ビットコイン価格モニター」セクション
3. 「₿ 価格監視開始」ボタンをクリック
4. 画面にチャートと価格が表示される

### Gmail監視機能の使用（Gmail API版）

詳細な手順は `ChromeExtension/README.md` を参照してください。

**超簡単な3ステップ:**

1. **Google Cloud Projectを作成してClient IDを取得**
   - https://console.cloud.google.com/ でプロジェクト作成
   - Gmail APIを有効化
   - OAuth同意画面を設定
   - Client IDを取得
   
2. **Chrome拡張機能をインストール**
   - `manifest.json` にClient IDを設定
   - `chrome://extensions/` で拡張機能を読み込む
   - 拡張機能IDをGoogle Cloudに設定
   
3. **Native Messaging Hostをインストール**
   - `install_host.bat` を管理者権限で実行
   - 拡張機能IDを設定ファイルに記入

**使い方:**
1. アプリケーションを起動
2. Chrome拡張機能のアイコンをクリック
3. 「🚀 Googleで接続する」ボタンをクリック
4. Googleアカウントで許可
5. 完了！自動的に監視開始

**テスト方法:**
- 拡張機能アイコンをクリック
- 「✉️ テストメール送信」ボタンをクリック
- デバイスにテストメールが表示されればOK

## トラブルシューティング

### デバイスが検出されない
- USBケーブルを抜き差しする
- デバイスマネージャーで「ポート (COMとLPT)」を確認
- VID=1A86、PID=5722のデバイスがあるか確認

### CPU温度が「N/A」と表示される
- 管理者権限で実行しているか確認
- `log`フォルダーのログファイルを確認
- マザーボードが温度センサーに対応しているか確認

### 画面が乱れた場合
1. 「🆘 画面リセット」ボタンをクリック
2. 約5秒待つ
3. それでも直らない場合はUSBケーブルを抜き差し

### セマフォタイムアウトエラー
- 画面クリアまたはリセットを実行
- 大きな画像を送信している場合は小さくする
- ログファイルでエラー詳細を確認

### ログファイルの確認
実行ファイルと同じフォルダーの`log`フォルダーを確認：
```
log/
  TuringScreen_20251019_153045.log
  TuringScreen_20251019_160230.log
```

## 設定ファイル

設定は以下の場所に保存されます：
```
%AppData%\TuringScreenTest\settings.json
```

保存される設定：
- 前回接続したCOMポート
- 輝度設定
- 画面向き
- 自動接続の有効/無効
- ロゴ画像のパス

## プロジェクト構造

```
TuringScreenTest/
├── MainForm.cs              # メインフォーム
├── LcdComm.cs               # LCD通信クラス
├── AppSettings.cs           # 設定管理
├── BitcoinMonitor.cs        # ビットコイン価格取得
├── ChartRenderer.cs         # チャート描画
├── Logger.cs                # ログ出力
├── NativeMessagingHost.cs   # Chrome拡張機能との通信
├── Program.cs               # エントリーポイント
├── app.manifest             # 管理者権限設定
└── TuringScreenTest.csproj  # プロジェクトファイル

ChromeExtension/
├── manifest.json            # Chrome拡張機能マニフェスト
├── background.js            # バックグラウンドスクリプト
├── content.js               # Gmailページで動作するスクリプト
├── popup.html/js            # 拡張機能ポップアップ
├── install_host.bat         # Native Messaging Hostインストーラー
├── icons/                   # 拡張機能アイコン
└── README.md                # 詳細なインストール手順
```

## 技術詳細

### 通信プロトコル
- **ボーレート**: 115200
- **データビット**: 8
- **ストップビット**: 1
- **パリティ**: なし
- **フロー制御**: RTS

### 画像送信
- RGB565形式（リトルエンディアン）
- チャンク分割送信（Width * 4 bytes）
- 送信間隔: 2ms
- タイムアウト: 5秒

### CPU温度取得
LibreHardwareMonitorLibを使用：
1. CPU Package温度を優先取得
2. なければ最初の温度センサーを使用
3. WMIよりも高精度・高互換性

### 非同期処理
- システムモニター更新は`Task.Run`で別スレッド実行
- UIスレッドをブロックせず常に操作可能
- タイマー間隔: 1000ms（1秒）

## ライセンス

GPL-3.0-or-later

## 貢献

バグ報告や機能要望は Issues へお願いします。

## 変更履歴

### v2.0.0
- 📧 Gmail監視機能をGmail API方式に全面刷新
- ワンクリックOAuth認証（初心者に優しいUI）
- chrome.identity APIで自動トークン管理
- GmailのUI変更に影響されない安定動作
- 60秒ごとの自動ポーリング

### v1.1.0
- Gmail監視機能を追加（DOM読み取り方式）
- Chrome拡張機能との連携
- Native Messaging Host実装

### v1.0.0
- 初回リリース
- 基本的な画面制御機能
- システムモニター（10fps高速表示）
- ビットコイン価格モニター
- 起動時ロゴ表示
- ログ出力機能
- CPU温度監視（LibreHardwareMonitor）

## 参考

- [Turing Smart Screen](https://turingmachines.com/)
- [LibreHardwareMonitor](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor)
- [CoinGecko API](https://www.coingecko.com/en/api)

