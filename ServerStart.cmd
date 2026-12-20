@echo off
cd /d "%~dp0"
dotnet run --project Source\Starlight --configuration Release --verbosity quiet %*
if errorlevel 1 pause
