@echo off
echo ======================================
echo Turing Screen Test - ビルドスクリプト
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

echo .NET SDK が見つかりました
dotnet --version
echo.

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
REM ビルド
echo プロジェクトをビルドしています...
dotnet build -c Release

if %errorlevel% neq 0 (
    echo.
    echo ビルドに失敗しました
    pause
    exit /b 1
)

echo.
echo ======================================
echo ビルド成功！
echo ======================================
echo.
echo 実行ファイルの場所:
echo bin\Release\net8.0-windows\TuringScreenTest.exe
echo.
pause

