@echo off
rem Put this file beside Drawdown.exe and double-click it. The game goes to seven places by itself and closes again.
rem Then there is a folder "Checkup" beside it, with a page of numbers and 21 pictures. Nothing is sent anywhere.
if not exist "%~dp0Drawdown.exe" (
  echo Put this file into the folder where Drawdown.exe is, and try again.
  pause
  exit /b 1
)
echo Drawdown looks how quick it is on this computer. That takes about two minutes. Please wait until it closes.
start "" /wait "%~dp0Drawdown.exe" -checkup "%~dp0Checkup" -logFile "%~dp0Checkup log.txt"
if exist "%~dp0Checkup\Drawdown checkup.txt" (type "%~dp0Checkup\Drawdown checkup.txt") else (echo It did not get that far. "Checkup log.txt" says why.)
pause
