@echo off
rem Compila o FonteMt2BR com o compilador C# que ja vem no Windows e gera o zip de distribuicao.
setlocal
set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist "%CSC%" set CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe
if not exist "%CSC%" (
  echo Compilador C# do .NET Framework 4 nao encontrado.
  exit /b 1
)
if not exist "%~dp0dist" mkdir "%~dp0dist"
"%CSC%" -nologo -optimize+ -target:winexe -r:System.Windows.Forms.dll -r:System.Drawing.dll -win32icon:"%~dp0src\app.ico" -out:"%~dp0dist\FonteMt2BR.exe" "%~dp0src\EterPack.cs" "%~dp0src\Program.cs" "%~dp0src\MainForm.cs"
if errorlevel 1 exit /b 1
if exist "%~dp0dist\FonteMt2BR.zip" del "%~dp0dist\FonteMt2BR.zip"
powershell -NoProfile -Command "Compress-Archive -Path '%~dp0dist\FonteMt2BR.exe','%~dp0LEIA-ME.txt' -DestinationPath '%~dp0dist\FonteMt2BR.zip'"
if errorlevel 1 exit /b 1
echo.
echo OK: dist\FonteMt2BR.exe e dist\FonteMt2BR.zip
