# Gmail Monitor for Turing Screen

## 🎯 ユーザー向け：超簡単！Gmail監視開始

Gmail APIを使用してGmailを監視し、新着メールをTuring Smart Screenに表示します。

### ✨ 特徴

- **ワンクリック設定**: 「Googleで接続する」ボタンを押すだけ
- **自動認証**: chrome.identity APIで認証を自動処理
- **安定動作**: Gmail APIを使用（GmailのUI変更に影響されない）
- **バックエンド不要**: サーバー不要、拡張機能内で完結
- **自動ログイン維持**: トークン自動更新で再ログイン不要

---

## 🚀 超簡単！インストール手順

### 🎁 最速セットアップ（推奨）

> **開発者がClient IDを設定済み**の場合

#### ステップ1: 自動セットアップを実行 (1分)

1. **`setup_auto.bat` を右クリック**
2. **「管理者として実行」**をクリック
3. 画面の指示に従う：
   - Chrome拡張機能をインストール
   - 拡張機能IDをコピー＆貼り付け

#### ステップ2: Googleで接続 (10秒)

1. **TuringScreenTest.exeを起動**
2. **拡張機能アイコンをクリック**
3. **「🚀 Googleで接続する」をクリック**
4. Googleで「許可」をクリック

**🎉 完了！** たったこれだけ！

---

### 方法B: 自分でClient IDを取得する（上級者向け）

> 詳細は `SETUP_FOR_DEVELOPER.md` を参照

---

## 💡 重要な注意事項

### 「この拡張機能は検証されていません」という警告について

個人使用の場合は問題ありません。警告が出ても：
- **「詳細」**をクリック
- **「（安全ではないページに）移動」**をクリック
- **「許可」**をクリック

これで使えます！公開する場合のみ、Google OAuth検証が必要になります。

---

## 🎯 実際の使い方

### 1回目（初回設定）

```
拡張機能をインストール
    ↓
「🚀 Googleで接続する」をクリック
    ↓
Googleアカウントで許可
    ↓
✅ 完了！監視開始
```

### 2回目以降

```
アプリを起動するだけ！
自動的にGmail監視が開始されます
```

---

## 🔧 開発者が事前にやっておくこと（1回だけ）

開発者がClient IDを用意して配布する場合：

### 1. Google Cloud Projectを作成（5分）

#### 1-1. Google Cloud Consoleにアクセス

https://console.cloud.google.com/ を開く

#### 1-2. 新しいプロジェクトを作成

1. 左上の「プロジェクトを選択」→「新しいプロジェクト」
2. プロジェクト名: `TuringScreenGmail`（任意）
3. 「作成」をクリック

#### 1-3. Gmail APIを有効化

1. 左メニュー「APIとサービス」→「ライブラリ」
2. 検索ボックスに「Gmail API」と入力
3. 「Gmail API」をクリック
4. 「有効にする」をクリック

#### 1-4. OAuth同意画面を設定

1. 左メニュー「APIとサービス」→「OAuth同意画面」
2. ユーザータイプ: **「外部」** を選択して「作成」
3. アプリ情報:
   - アプリ名: `Turing Screen Gmail Monitor`
   - ユーザーサポートメール: 自分のメールアドレス
   - デベロッパーの連絡先情報: 自分のメールアドレス
4. 「保存して次へ」

#### 1-5. スコープを追加（重要！）

1. 「スコープを追加または削除」をクリック
2. フィルタで `gmail` を検索
3. 「`.../auth/gmail.readonly`」にチェック
4. 「更新」→「保存して次へ」

#### 1-6. テストユーザーを追加

1. 「ADD USERS」をクリック
2. 自分のGmailアドレスを入力
3. 「追加」→「保存して次へ」

#### 1-7. OAuth クライアントIDを作成

1. 左メニュー「認証情報」
2. 「認証情報を作成」→「OAuth クライアントID」
3. アプリケーションの種類: **「Chrome拡張機能」**
4. 名前: `Turing Screen Extension`
5. アプリケーションID: **後で設定**（まだ空欄でOK）
6. 「作成」

**⚠️ 重要**: クライアントIDをコピー（例: `123456789-abcdefg.apps.googleusercontent.com`）

---

### ステップ2️⃣: Chrome拡張機能をインストール

#### 2-1. manifest.jsonを編集

1. `ChromeExtension/manifest.json` を開く
2. `YOUR_CLIENT_ID.apps.googleusercontent.com` を実際のクライアントIDに置き換える

```json
"oauth2": {
  "client_id": "123456789-abcdefg.apps.googleusercontent.com",
  "scopes": [
    "https://www.googleapis.com/auth/gmail.readonly"
  ]
}
```

#### 2-2. アイコンを配置（オプション）

`ChromeExtension/icons/` フォルダーに以下のアイコンを配置（なくてもOK）：
- `icon16.png`, `icon48.png`, `icon128.png`

簡単なアイコンは https://www.flaticon.com/ などから取得できます

#### 2-3. Chrome拡張機能を読み込む

1. Chromeで `chrome://extensions/` を開く
2. 右上の「デベロッパーモード」を**ON**にする
3. 「パッケージ化されていない拡張機能を読み込む」をクリック
4. `ChromeExtension` フォルダーを選択

✅ 拡張機能がインストールされました！

#### 2-4. 拡張機能IDをコピー

- インストールした拡張機能の下に表示されている**ID**をコピー
- 例: `abcdefghijklmnopqrstuvwxyz123456`

#### 2-5. Google CloudにIDを設定

1. Google Cloud Console の「認証情報」に戻る
2. 先ほど作成したOAuthクライアントIDを編集
3. アプリケーションID: コピーした拡張機能IDを貼り付け
4. 「保存」

---

### ステップ3️⃣: Native Messaging Hostをインストール

#### 3-1. アプリケーションをビルド

```bash
cd TuringScreenTest
dotnet build -c Release
```

#### 3-2. Native Messaging Hostをインストール

1. `ChromeExtension/install_host.bat` を**右クリック**
2. 「管理者として実行」を選択
3. 生成された `com.turingscreen.gmailmonitor.json` をメモ帳で開く
4. `EXTENSION_ID_HERE` をステップ2-4でコピーした**拡張機能ID**に置き換える
5. 保存
6. もう一度 `install_host.bat` を**管理者として実行**

✅ セットアップ完了！

---

## 🚀 使い方（超簡単！）

### 初回設定

1. **アプリケーションを起動**（管理者権限）
   ```
   TuringScreenTest.exe
   ```

2. **Chrome拡張機能のアイコンをクリック**
   
3. **「🚀 Googleで接続する」ボタンをクリック**
   - Googleのログイン画面が開きます
   - アカウントを選択
   - 「許可」をクリック
   
4. **完了！**
   - 自動的にGmail監視が開始されます
   - 60秒ごとに新着メールをチェック

### テスト方法

1. 拡張機能アイコンをクリック
2. 「✉️ テストメール送信」をクリック
3. Turing Screenにテストメールが表示されればOK！

---

## 💡 よくある質問

### Q. Client IDの取得が難しい...

**A.** 上記の「ステップ1」を順番に実行すれば大丈夫です。わからない場合：
- Google Cloud Consoleの「APIとサービス」→「認証情報」
- 作成済みのOAuthクライアントIDをクリック
- 「クライアントID」をコピー

### Q. 「この拡張機能は検証されていません」と警告が出る

**A.** 個人使用の場合は問題ありません。
- 「詳細」→「（安全ではないページに）移動」で進めます
- または、テストユーザーに自分のメールアドレスを追加してください

### Q. メールが検出されない

**A.** 以下を確認：
1. 拡張機能アイコンをクリックして「✅ Gmail監視中」と表示されているか
2. Chromeのデベロッパーツール（F12）でエラーがないか確認
3. `log` フォルダーのログファイルを確認

### Q. アプリと通信できない

**A.** 以下を確認：
1. `install_host.bat` を管理者権限で実行したか
2. `com.turingscreen.gmailmonitor.json` の `EXTENSION_ID_HERE` を置き換えたか
3. アプリケーションが起動しているか

---

## 🔧 技術詳細

### Gmail API方式のメリット

✅ **安定性**: GmailのUI変更に影響されない  
✅ **公式API**: Google公式のため信頼性が高い  
✅ **高精度**: メール情報を正確に取得  
✅ **認証管理**: chrome.identityが自動でトークン更新  

### 通信フロー

```
Gmail API → Chrome拡張機能 → Native Messaging → TuringScreenTest.exe → Turing Screen
```

### ポーリング間隔

- **60秒ごと**に新着メールをチェック
- Gmail API制限を考慮した最適な間隔
- 個人利用なら十分な頻度

### 認証方式

- **OAuth 2.0** 使用
- **スコープ**: `gmail.readonly`（読み取り専用）
- **トークン管理**: chrome.identityが自動管理
- **再認証**: 期限切れ時に自動実行

---

## 🗑️ アンインストール

### Native Messaging Host

```bash
reg delete "HKCU\Software\Google\Chrome\NativeMessagingHosts\com.turingscreen.gmailmonitor" /f
```

### Chrome拡張機能

`chrome://extensions/` から「削除」をクリック

### Google Cloud Project（オプション）

https://console.cloud.google.com/ から削除可能

---

## 📝 開発者向け情報

### ファイル構成

```
ChromeExtension/
├── manifest.json       # 拡張機能マニフェスト（OAuth設定含む）
├── background.js       # Gmail API連携、Native Messaging
├── popup.html          # ポップアップUI（ログインボタン）
├── popup.js            # ポップアップロジック
├── install_host.bat    # Native Messaging Hostインストーラー
└── icons/              # 拡張機能アイコン
```

### API使用状況

- **Gmail API**: `messages.list`（最新1件取得）、`messages.get`（詳細取得）
- **chrome.identity**: OAuth認証
- **chrome.alarms**: 定期実行（60秒）
- **chrome.notifications**: Chrome通知
- **chrome.runtime.connectNative**: Native Messaging

### デバッグ方法

1. `chrome://extensions/` でデベロッパーモードON
2. 拡張機能の「Service Worker」をクリック
3. コンソールでログを確認
4. `log` フォルダーでアプリ側のログを確認

---

## ライセンス

GPL-3.0-or-later

