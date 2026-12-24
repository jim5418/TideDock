@echo off
setlocal
if not exist "%~dp0TideDock.exe" (
    echo Extract the ZIP first and keep this file beside TideDock.exe.
    pause
    exit /b 1
)
"%~dp0TideDock.exe" --restore
exit /b %errorlevel%
