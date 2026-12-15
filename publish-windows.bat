@echo off
rem Publishes a self-contained win-x64 build of the compiler to publish\win-x64.
rem Extra arguments are passed through to dotnet publish.
setlocal

dotnet publish "%~dp0Compiler\Raptor.Console\Raptor.Console.csproj" -p:PublishProfile=win-x64 %*
if errorlevel 1 exit /b %errorlevel%

del /q "%~dp0publish\win-x64\*.pdb"

echo.
echo Published to %~dp0publish\win-x64
