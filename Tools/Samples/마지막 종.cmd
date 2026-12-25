@echo off
rem Plays a copy of a sample save. The real save is never opened or changed.
copy /y "%~dp0finale.json" "%TEMP%\lake-finale.json" >nul
del "%TEMP%\lake-finale.json.bak" 2>nul
for %%f in ("%~dp0..\*.exe") do if /i not "%%~nf"=="UnityCrashHandler64" start "" "%%~ff" -save "%TEMP%\lake-finale.json"
