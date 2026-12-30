@echo off
rem Builds and starts Doku Files Manager in Docker. Run it again after an update.
cd /d "%~dp0"

docker info >nul 2>&1
if errorlevel 1 (
    echo Docker is not running. Please start Docker Desktop first.
    pause
    exit /b 1
)

if not exist .env (
    echo Creating .env with a new signing key...
    powershell -NoProfile -Command "$b = New-Object byte[] 48; [Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($b); $t = (Get-Content .env.example -Raw) -replace '(?m)^Jwt__SigningKey=', ('Jwt__SigningKey=' + [Convert]::ToBase64String($b)); [IO.File]::WriteAllText((Join-Path $PWD '.env'), $t)"
    echo Fill in the e-mail settings, save the file and close Notepad.
    notepad .env
)

docker compose up -d --build --wait
if errorlevel 1 (
    echo.
    echo Something went wrong. Details: docker compose logs api
    pause
    exit /b 1
)

echo.
docker compose ps
echo.
echo Doku Files Manager is running. Open http://localhost:8084 (or the WEB_PORT set in .env).
pause
