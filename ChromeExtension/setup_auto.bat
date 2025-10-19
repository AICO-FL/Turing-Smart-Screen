@echo off
chcp 65001 >nul
echo ========================================
echo Gmail Monitor 自動セットアップ
echo ========================================
echo.

REM 管理者権限チェック
net session >nul 2>&1
if %errorLevel% neq 0 (
    echo ❌ エラー: 管理者権限が必要です
    echo.
    echo 右クリック →「管理者として実行」してください
    echo.
    pause
    exit /b 1
)

echo ✅ 管理者権限で実行中
echo.

REM 現在のディレクトリを取得
set CURRENT_DIR=%~dp0
set CURRENT_DIR=%CURRENT_DIR:~0,-1%

REM 親ディレクトリ（TuringScreenTest.exeがある場所）
for %%I in ("%CURRENT_DIR%\..") do set "PARENT_DIR=%%~fI"
set EXE_PATH=%PARENT_DIR%\TuringScreenTest\bin\Release\net8.0-windows\TuringScreenTest.exe

echo 📁 実行ファイル: %EXE_PATH%
echo.

REM exeが存在するかチェック
if not exist "%EXE_PATH%" (
    echo ❌ エラー: TuringScreenTest.exe が見つかりません
    echo.
    echo 先にアプリケーションをビルドしてください:
    echo   cd TuringScreenTest
    echo   dotnet build -c Release
    echo.
    pause
    exit /b 1
)

echo ✅ アプリケーションを確認しました
echo.

REM ステップ1: Chrome拡張機能の情報を表示
echo ========================================
echo ステップ1: Chrome拡張機能をインストール
echo ========================================
echo.
echo 以下の手順を実行してください:
echo.
echo 1. Chromeで chrome://extensions/ を開く
echo 2. 右上の「デベロッパーモード」をON
echo 3. 「パッケージ化されていない拡張機能を読み込む」をクリック
echo 4. このフォルダーを選択: %CURRENT_DIR%
echo.
echo インストール後、拡張機能の「ID」をコピーしてください
echo （例: abcdefghijklmnopqrstuvwxyz123456）
echo.
set /p EXTENSION_ID="拡張機能IDを貼り付けてEnter: "

if "%EXTENSION_ID%"=="" (
    echo.
    echo ❌ エラー: IDが入力されていません
    pause
    exit /b 1
)

echo.
echo ✅ 拡張機能ID: %EXTENSION_ID%
echo.

REM ステップ2: Native Messaging Hostのマニフェストを作成
echo ========================================
echo ステップ2: Native Messaging Host設定
echo ========================================
echo.

set MANIFEST_PATH=%CURRENT_DIR%\com.turingscreen.gmailmonitor.json

echo マニフェストファイルを作成中...
echo { > "%MANIFEST_PATH%"
echo   "name": "com.turingscreen.gmailmonitor", >> "%MANIFEST_PATH%"
echo   "description": "Gmail Monitor for Turing Screen", >> "%MANIFEST_PATH%"
echo   "path": "%EXE_PATH:\=\\%", >> "%MANIFEST_PATH%"
echo   "type": "stdio", >> "%MANIFEST_PATH%"
echo   "allowed_origins": [ >> "%MANIFEST_PATH%"
echo     "chrome-extension://%EXTENSION_ID%/" >> "%MANIFEST_PATH%"
echo   ] >> "%MANIFEST_PATH%"
echo } >> "%MANIFEST_PATH%"

echo ✅ マニフェスト作成完了
echo.

REM レジストリに登録
echo レジストリに登録中...
reg add "HKCU\Software\Google\Chrome\NativeMessagingHosts\com.turingscreen.gmailmonitor" /ve /t REG_SZ /d "%MANIFEST_PATH%" /f >nul 2>&1

if %ERRORLEVEL% == 0 (
    echo ✅ レジストリ登録完了
) else (
    echo ❌ レジストリ登録失敗
    pause
    exit /b 1
)

echo.
echo ========================================
echo 🎉 セットアップ完了！
echo ========================================
echo.
echo 次のステップ:
echo.
echo 1. TuringScreenTest.exe を起動
echo 2. Chrome拡張機能のアイコンをクリック
echo 3. 「🚀 Googleで接続する」をクリック
echo 4. Googleアカウントで「許可」をクリック
echo.
echo これで完了です！
echo 新着メールが自動的にTuring Screenに表示されます。
echo.
pause


