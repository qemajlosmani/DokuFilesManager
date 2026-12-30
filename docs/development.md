# Developer guide

## Folders

| Folder | Content |
| --- | --- |
| `backend/` | API: .NET 10, Entity Framework Core, SQLite. `DokuFilesManager.Scanner` is the Windows scanner agent. |
| `frontend/` | Web app: Angular 21 |
| `docker-compose.yml` | Builds and starts both |
| `.env.example` | All settings and secrets, to copy to `.env` |

## Run it on your computer

You need the .NET 10 SDK and Node.js 22.

```bash
# API on https://localhost:7253, Swagger under /swagger
cd backend
dotnet run --project DokuFilesManager.API --launch-profile https
```

```bash
# Web app on http://localhost:4200, passes /api on to the API
cd frontend
npm ci
npm start
```

The API reads the same `.env` in the main folder and creates or updates its database when it starts.

## Text recognition outside Docker

Put `eng.traineddata`, `deu.traineddata` and `sqi.traineddata` from <https://github.com/tesseract-ocr/tessdata_fast> into `backend/DokuFilesManager.API/tessdata/`. Git ignores them because of their size.

## Database changes

A new migration after changing an entity:

```bash
cd backend
dotnet ef migrations add NameOfTheChange -p DokuFilesManager.Infrastructure -s DokuFilesManager.API
```

## Build the scanner agent

You need Windows, Visual Studio and [Inno Setup 6](https://jrsoftware.org/isinfo.php). `dotnet publish` does not work here, because the agent uses the Windows scanner interface (a COM reference). Use the MSBuild of Visual Studio, in the *Developer PowerShell*:

```powershell
cd backend\DokuFilesManager.Scanner
msbuild /restore /t:Publish /p:Configuration=Release /p:RuntimeIdentifier=win-x64 /p:SelfContained=true /p:PublishDir=bin\Release\net10.0\publish\
iscc Setup.iss
```

The result is `output\DokuScannerSetup.exe`. It contains .NET, so users do not have to install it.

The agent listens on `http://localhost:5200`. `/api/scanner/status` shows whether it runs, and `/api/scanner/devices` lists the scanners. Its log files are in `C:\ProgramData\DokuFilesScanner\logs`.
