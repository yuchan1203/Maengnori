@echo off
rem Shows the web build in the browser. Only this computer can open the address. Close this window to stop.
cd /d "%~dp0"
where python >nul 2>nul || (echo Python is needed to open the web build. & pause & exit /b 1)
start "" /b cmd /c "ping -n 2 127.0.0.1 >nul & start http://localhost:8033"
python -m http.server 8033 --bind 127.0.0.1 --directory Web
if errorlevel 1 pause
