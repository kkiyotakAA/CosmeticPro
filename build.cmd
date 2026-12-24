@echo off
cd /d "%~dp0"
"%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe" /nologo /target:winexe /win32icon:app.ico /out:CosmeticPro.exe Main.cs Db.cs
if errorlevel 1 exit /b 1
start "" /wait CosmeticPro.exe --init
