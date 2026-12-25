@echo off
rem Plays a copy of a sample save. The real save is never opened or changed.
copy /y "%~dp0visits.json" "%TEMP%\lake-visits.json" >nul
del "%TEMP%\lake-visits.json.bak" 2>nul
for %%f in ("%~dp0..\*.exe") do if /i not "%%~nf"=="UnityCrashHandler64" start "" "%%~ff" -save "%TEMP%\lake-visits.json"
