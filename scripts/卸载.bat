@echo off
chcp 65001 >nul
echo 正在退出校园网自动登录程序...
taskkill /IM CampusNetLogin.exe /F >nul 2>&1
echo 正在取消开机自启...
reg delete "HKCU\Software\Microsoft\Windows\CurrentVersion\Run" /v CampusNetAutoLogin /f >nul 2>&1
echo.
echo 已取消开机自启并退出程序。
echo 如果以后都不再使用，可以直接删除整个文件夹。
echo.
pause
