@echo off
echo ========================================
echo Build and Deploy to Quest 3
echo ========================================

set "UNITY_PATH=C:\Program Files\Unity\Hub\Editor\6000.4.2f1\Editor\Unity.exe"
set "PROJECT_PATH=C:\VR Projects\DMA295\DMA295"
set "ADB_PATH=C:\Program Files\Unity\Hub\Editor\6000.4.2f1\Editor\Data\PlaybackEngines\AndroidPlayer\SDK\platform-tools\adb.exe"
set "APK_PATH=C:\VR Projects\DMA295\DMA295\DMA295.apk"
set "LOG_PATH=C:\VR Projects\DMA295\DMA295\build_log.txt"
set "PACKAGE_NAME=com.dma295.standguard"

echo.
echo [1/4] Checking for connected Quest device...
"%ADB_PATH%" devices | findstr /r "device$" >nul
if errorlevel 1 (
    echo WARNING: No authorized Quest device found.
    echo Make sure Quest is connected and USB debugging is enabled.
    echo Continuing with build anyway...
) else (
    echo Quest device found!
)

echo.
echo [2/4] Building Unity project...
echo This may take a few minutes...
"%UNITY_PATH%" -quit -batchmode -projectPath "%PROJECT_PATH%" -executeMethod BuildScript.BuildAndroidQuest -logFile "%LOG_PATH%"

REM Check if build succeeded by looking for the APK
if not exist "%APK_PATH%" (
    echo ERROR: Build failed - APK not found!
    echo Check build_log.txt for details.
    if "%1"=="" pause
    exit /b 1
)

REM Check log for success message
findstr /C:"Build succeeded" "%LOG_PATH%" >nul
if errorlevel 1 (
    echo ERROR: Build may have failed! Check build_log.txt for details.
    findstr /C:"error" "%LOG_PATH%"
    if "%1"=="" pause
    exit /b 1
)

REM Show version from log
echo.
for /f "tokens=*" %%a in ('findstr /C:"Version incremented" "%LOG_PATH%"') do echo %%a
echo Build complete!

echo.
echo [3/4] Installing APK to Quest 3...
"%ADB_PATH%" install -r "%APK_PATH%"
if errorlevel 1 (
    echo ERROR: Install failed!
    if "%1"=="" pause
    exit /b 1
)
echo Install complete!

echo.
echo [4/4] Launching app on Quest 3...
"%ADB_PATH%" shell am start -n %PACKAGE_NAME%/com.unity3d.player.UnityPlayerGameActivity

REM Verify installed version
echo.
echo Verifying installed version...
"%ADB_PATH%" shell dumpsys package %PACKAGE_NAME% | findstr /C:"versionName"

echo.
echo ========================================
echo SUCCESS! App deployed and launched.
echo ========================================

REM Only pause if running interactively (no arguments)
if "%1"=="" (
    echo Press any key to exit...
    pause >nul
)
