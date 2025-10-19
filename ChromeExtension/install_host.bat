@echo off
echo Gmail Monitor Native Messaging Hostをインストールしています...

REM 現在のディレクトリを取得
set CURRENT_DIR=%~dp0
set CURRENT_DIR=%CURRENT_DIR:~0,-1%

REM 親ディレクトリ（TuringScreenTest.exeがある場所）を取得
for %%I in ("%CURRENT_DIR%\..") do set "PARENT_DIR=%%~fI"
set EXE_PATH=%PARENT_DIR%\TuringScreenTest\bin\Release\net8.0-windows\TuringScreenTest.exe

echo 実行ファイルパス: %EXE_PATH%

REM マニフェストファイルを作成（--native-messaging-host引数付き）
set MANIFEST_PATH=%CURRENT_DIR%\com.turingscreen.gmailmonitor.json

echo { > "%MANIFEST_PATH%"
echo   "name": "com.turingscreen.gmailmonitor", >> "%MANIFEST_PATH%"
echo   "description": "Gmail Monitor for Turing Screen", >> "%MANIFEST_PATH%"
echo   "path": "%EXE_PATH:\=\\%", >> "%MANIFEST_PATH%"
echo   "type": "stdio", >> "%MANIFEST_PATH%"
echo   "allowed_origins": [ >> "%MANIFEST_PATH%"
echo     "chrome-extension://EXTENSION_ID_HERE/" >> "%MANIFEST_PATH%"
echo   ] >> "%MANIFEST_PATH%"
echo } >> "%MANIFEST_PATH%"

echo マニフェストファイルを作成しました: %MANIFEST_PATH%

REM レジストリに登録
echo レジストリに登録しています...
reg add "HKCU\Software\Google\Chrome\NativeMessagingHosts\com.turingscreen.gmailmonitor" /ve /t REG_SZ /d "%MANIFEST_PATH%" /f

if %ERRORLEVEL% == 0 (
    echo.
    echo ✓ インストール完了！
    echo.
    echo 次のステップ:
    echo 1. Chrome拡張機能をインストール
    echo 2. 拡張機能のIDを確認（chrome://extensions/ で「デベロッパーモード」を有効にして確認）
    echo 3. com.turingscreen.gmailmonitor.json の EXTENSION_ID_HERE を実際のIDに置き換え
    echo 4. もう一度このスクリプトを実行
    echo.
) else (
    echo.
    echo ✗ インストールに失敗しました
    echo 管理者権限で実行してください
    echo.
)

pause

