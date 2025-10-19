@echo off
echo ======================================
echo Turing Screen Test - 実行
echo ======================================
echo.

REM .NET SDKのチェック
dotnet --version >nul 2>&1
if %errorlevel% neq 0 (
    echo エラー: .NET SDK がインストールされていません
    echo https://dotnet.microsoft.com/download からダウンロードしてください
    pause
    exit /b 1
)

REM NuGetパッケージの復元
echo NuGetパッケージを復元しています...
dotnet restore

if %errorlevel% neq 0 (
    echo.
    echo パッケージの復元に失敗しました
    pause
    exit /b 1
)

echo.
echo アプリケーションを起動しています...
echo.
dotnet run

if %errorlevel% neq 0 (
    echo.
    echo 実行に失敗しました
    pause
    exit /b 1
)

