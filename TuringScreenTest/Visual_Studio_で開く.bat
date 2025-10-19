@echo off
echo ======================================
echo Visual Studio でソリューションを開く
echo ======================================
echo.

REM Visual Studio 2022 のパスを確認
set VS2022_PATH="%ProgramFiles%\Microsoft Visual Studio\2022\Community\Common7\IDE\devenv.exe"
set VS2022_PRO_PATH="%ProgramFiles%\Microsoft Visual Studio\2022\Professional\Common7\IDE\devenv.exe"
set VS2022_ENT_PATH="%ProgramFiles%\Microsoft Visual Studio\2022\Enterprise\Common7\IDE\devenv.exe"

if exist %VS2022_PATH% (
    echo Visual Studio 2022 Community を起動しています...
    start "" %VS2022_PATH% "TuringScreenTest.sln"
    exit /b 0
)

if exist %VS2022_PRO_PATH% (
    echo Visual Studio 2022 Professional を起動しています...
    start "" %VS2022_PRO_PATH% "TuringScreenTest.sln"
    exit /b 0
)

if exist %VS2022_ENT_PATH% (
    echo Visual Studio 2022 Enterprise を起動しています...
    start "" %VS2022_ENT_PATH% "TuringScreenTest.sln"
    exit /b 0
)

REM Visual Studio が見つからない場合は既定のアプリケーションで開く
echo Visual Studio 2022 が見つかりません
echo 既定のアプリケーションでソリューションを開きます...
echo.
start "" "TuringScreenTest.sln"



