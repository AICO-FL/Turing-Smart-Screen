# 開発者向けセットアップガイド

このファイルは、Gmail Monitor拡張機能を**配布する開発者**向けの手順です。

## 📋 一度だけ実行する手順（開発者が実施）

### 1. Google Cloud Projectを作成

#### 1-1. Google Cloud Consoleにアクセス
https://console.cloud.google.com/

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

#### 1-5. スコープを追加
1. 「スコープを追加または削除」をクリック
2. フィルタで `gmail` を検索
3. 「`.../auth/gmail.readonly`」にチェック
4. 「更新」→「保存して次へ」

#### 1-6. テストユーザーは後で追加
「保存して次へ」で先に進む（ユーザーごとに追加）

#### 1-7. OAuth クライアントIDを作成
1. 左メニュー「認証情報」
2. 「認証情報を作成」→「OAuth クライアントID」
3. アプリケーションの種類: **「Chrome拡張機能」**
4. 名前: `Turing Screen Extension`
5. アプリケーションID: 拡張機能をアップロード後に設定
6. 「作成」

**⚠️ クライアントIDをコピー**: 例: `123456789-abcdefg.apps.googleusercontent.com`

### 2. manifest.jsonにClient IDを埋め込む

`ChromeExtension/manifest.json` を編集：

```json
"oauth2": {
  "client_id": "123456789-abcdefg.apps.googleusercontent.com",  ← ここに実際のIDを設定
  "scopes": [
    "https://www.googleapis.com/auth/gmail.readonly"
  ]
}
```

### 3. Chrome Web Storeに公開（推奨）

公開すれば、ユーザーは以下の手順だけで使えます：
1. Web Storeからインストール
2. 「Googleで接続する」をクリック
3. 完了！

### 4. 未公開で配布する場合

#### 4-1. 拡張機能IDを固定

拡張機能を読み込んで、IDをコピー

#### 4-2. Google CloudにIDを設定

1. Google Cloud Console の「認証情報」
2. OAuth クライアントIDを編集
3. アプリケーションID: 拡張機能IDを貼り付け
4. 「保存」

#### 4-3. ユーザーをテストユーザーに追加

各ユーザーのGmailアドレスを「OAuth同意画面」→「テストユーザー」に追加

---

## 📦 配布用パッケージの作成

### 必要なファイル

```
配布パッケージ/
├── ChromeExtension/
│   ├── manifest.json      ← Client ID設定済み
│   ├── background.js
│   ├── popup.html
│   ├── popup.js
│   ├── install_host.bat
│   └── icons/
│       ├── icon16.png
│       ├── icon48.png
│       └── icon128.png
├── TuringScreenTest.exe   ← ビルド済み
└── README_USER.md         ← ユーザー向け簡単ガイド
```

### ユーザー向け手順書（配布用）

「README_USER.md」に以下を記載：

```markdown
# Gmail Monitor - ユーザー向けガイド

## 超簡単！2ステップで完了

### ステップ1: Chrome拡張機能をインストール
1. `chrome://extensions/` を開く
2. 「デベロッパーモード」をON
3. 「パッケージ化されていない拡張機能を読み込む」
4. `ChromeExtension` フォルダーを選択

### ステップ2: Googleで接続
1. 拡張機能アイコンをクリック
2. 「🚀 Googleで接続する」をクリック
3. Googleアカウントで許可

完了！自動的にGmail監視開始！
```

---

## 🎯 ユーザー体験の最適化

### Client ID事前設定済みの場合

**ユーザーの手順:**
1. 拡張機能をインストール
2. 「Googleで接続する」をクリック
3. 完了！

**これだけ！** ✨

---

## ライセンス

GPL-3.0-or-later


