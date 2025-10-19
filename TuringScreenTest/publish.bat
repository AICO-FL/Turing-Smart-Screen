@echo off
echo ======================================
echo Turing Screen Test - 実行ファイル生成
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
REM 公開（単一実行ファイル生成）
echo 単一実行ファイルを生成しています...
echo （自己完結型 - .NET ランタイム不要）
echo.

dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true

if %errorlevel% neq 0 (
    echo.
    echo 実行ファイル生成に失敗しました
    pause
    exit /b 1
)

echo.
echo ======================================
echo 実行ファイル生成成功！
echo ======================================
echo.
echo 実行ファイルの場所:
echo bin\Release\net8.0-windows\win-x64\publish\TuringScreenTest.exe
echo.
echo このファイルは他のPCでも実行可能です（.NET不要）
echo.

REM 実行ファイルのサイズを表示
for %%A in ("bin\Release\net8.0-windows\win-x64\publish\TuringScreenTest.exe") do (
    set size=%%~zA
    set /A sizeMB=!size! / 1048576
    echo ファイルサイズ: !sizeMB! MB
)

pause

