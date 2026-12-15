@echo off
rem Publishes a self-contained win-x64 build of the compiler to publish\win-x64\raptor and zips it to
rem publish\raptor-win-x64.zip. Extra arguments are passed through to dotnet publish.
setlocal

set "OUT=%~dp0publish\win-x64"
set "ARCHIVE=%~dp0publish\raptor-win-x64.zip"

dotnet publish "%~dp0Compiler\Raptor.Console\Raptor.Console.csproj" -p:PublishProfile=win-x64 %*
if errorlevel 1 exit /b %errorlevel%

del /q "%OUT%\raptor\*.pdb"

rem The system tar (bsdtar) is used explicitly, as other tars on PATH can't write zips
if exist "%ARCHIVE%" del /q "%ARCHIVE%"
"%SystemRoot%\System32\tar.exe" -a -c -f "%ARCHIVE%" -C "%OUT%" raptor
if errorlevel 1 exit /b %errorlevel%

echo.
echo Published to %OUT%\raptor
echo Archive: %ARCHIVE%
