@echo off
rem Plays a copy of a sample save. The real save is never opened or changed.
copy /y "%~dp0after.json" "%TEMP%\lake-after.json" >nul
del "%TEMP%\lake-after.json.bak" 2>nul
for %%f in ("%~dp0..\*.exe") do if /i not "%%~nf"=="UnityCrashHandler64" start "" "%%~ff" -save "%TEMP%\lake-after.json"
