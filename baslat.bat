@echo off
py "%~dp0baslat.py"
if errorlevel 1 python "%~dp0baslat.py"
pause
