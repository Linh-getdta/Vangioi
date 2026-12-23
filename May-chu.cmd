@echo off
setlocal
cd /d "%~dp0"
echo Van Gioi - UDP 7777 - 50 nguoi
echo Nhat ky: %CD%\realm.log
echo Nho thoat game truoc khi tat may chu.
powershell.exe -NoProfile -Command "if (Get-NetUDPEndpoint -LocalPort 7777 -ErrorAction SilentlyContinue) {exit 1}; exit 0"
if errorlevel 1 (
  echo Cong 7777 da duoc su dung. Neu may chu da chay, mo VanGioi.exe de choi.
  pause
  exit /b 1
)
"%~dp0VanGioi.exe" -batchmode -nographics --realm-server -logFile realm.log
endlocal
