#define MyAppName "Doku Scanner Extension"
#define MyAppVersion "1.1.0"
#define MyAppPublisher "Qemajl Osmani"
#define MyAppExeName "DokuFilesManager.Scanner.exe"
#define MyServiceName "DokuFilesScanner"
#ifndef MySourceDir
  #define MySourceDir "bin\Release\net10.0\publish"
#endif

[Setup]
AppId={{71832F48-08C7-4AF0-AD04-C280819B6592}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher={#MyAppPublisher}
DefaultDirName={autopf}\{#MyAppName}
UninstallDisplayIcon={app}\{#MyAppExeName}
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
DefaultGroupName={#MyAppName}
OutputDir=.\output
OutputBaseFilename=DokuScannerSetup
SolidCompression=yes
WizardStyle=modern
PrivilegesRequired=admin

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Files]
Source: "{#MySourceDir}\*"; Excludes: "*.pdb,appsettings.Development.json"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "licenses\*"; DestDir: "{app}\licenses"; Flags: ignoreversion
Source: "..\..\LICENSE"; DestDir: "{app}\licenses"; DestName: "Doku-Files-Manager-MIT.txt"; Flags: ignoreversion
Source: "..\..\THIRD-PARTY-NOTICES.md"; DestDir: "{app}\licenses"; Flags: ignoreversion

[Run]
; Stop existing service first in case of reinstall
Filename: "sc.exe"; Parameters: "stop {#MyServiceName}";   Flags: runhidden waituntilterminated; Check: ServiceExists
Filename: "sc.exe"; Parameters: "delete {#MyServiceName}"; Flags: runhidden waituntilterminated; Check: ServiceExists
; Register and start the service
Filename: "sc.exe"; Parameters: "create {#MyServiceName} binPath=""{app}\{#MyAppExeName}"" start=auto DisplayName=""Doku Scanner Extension"""; Flags: runhidden waituntilterminated
Filename: "sc.exe"; Parameters: "description {#MyServiceName} ""Local scanner agent for DokuFiles Manager"""; Flags: runhidden waituntilterminated
Filename: "sc.exe"; Parameters: "start {#MyServiceName}"; Flags: runhidden waituntilterminated

[UninstallRun]
Filename: "sc.exe"; Parameters: "stop {#MyServiceName}";   Flags: runhidden waituntilterminated
Filename: "sc.exe"; Parameters: "delete {#MyServiceName}"; Flags: runhidden waituntilterminated

[Code]

// ── Variables ────────────────────────────────────────────────────────────────
var
  ApiUrlPage : TInputQueryWizardPage;

// ── Helper: read existing BaseUrl from appsettings.json (reinstall support) ──
function GetExistingApiUrl: String;
var
  AppSettingsPath : String;
  Lines           : TArrayOfString;
  FileContent     : String;
  I               : Integer;
  StartPos        : Integer;
  EndPos          : Integer;
  Fragment        : String;
begin
  Result := 'http://localhost:8084'; // default fallback

  AppSettingsPath := ExpandConstant('{app}\appsettings.json');

  if not FileExists(AppSettingsPath) then
    Exit;

  // LoadStringsFromFile reads the file line by line into a string array
  if not LoadStringsFromFile(AppSettingsPath, Lines) then
    Exit;

  // Join all lines into one string for simple substring search
  FileContent := '';
  for I := 0 to GetArrayLength(Lines) - 1 do
    FileContent := FileContent + Lines[I];

  StartPos := Pos('"BaseUrl"', FileContent);
  if StartPos = 0 then Exit;

  Fragment := Copy(FileContent, StartPos + 9, Length(FileContent));
  StartPos := Pos('"', Fragment);
  if StartPos = 0 then Exit;

  Fragment := Copy(Fragment, StartPos + 1, Length(Fragment));
  EndPos   := Pos('"', Fragment);
  if EndPos = 0 then Exit;

  Result := Copy(Fragment, 1, EndPos - 1);
end;

// ── Custom wizard page ───────────────────────────────────────────────────────
procedure InitializeWizard;
begin
  ApiUrlPage := CreateInputQueryPage(
    wpSelectDir,
    'Address of the web app',
    'Which address do you use to open Doku Files Manager?',
    'Enter it exactly as in the browser, for example http://192.168.1.10:8084 or https://doku.example.com. ' +
    'The agent sends scans there and accepts requests only from this address.');

  ApiUrlPage.Add('Address of the web app:', False);

  // Default value — will be overwritten in CurPageChanged if reinstalling
  ApiUrlPage.Values[0] := 'http://localhost:8084';
end;

// ── Pre-fill URL when the config page is shown (safe — {app} is set by now) ──
procedure CurPageChanged(CurPageID: Integer);
begin
  if CurPageID = ApiUrlPage.ID then
    ApiUrlPage.Values[0] := GetExistingApiUrl;
end;

// ── Validation ───────────────────────────────────────────────────────────────
function NextButtonClick(CurPageID: Integer): Boolean;
var
  Url: String;
begin
  Result := True;

  if CurPageID = ApiUrlPage.ID then
  begin
    Url := Trim(ApiUrlPage.Values[0]);

    if Url = '' then
    begin
      MsgBox('Please enter the address of the web app before continuing.', mbError, MB_OK);
      Result := False;
      Exit;
    end;

    // Basic check — must start with http
    if (Pos('http://', Url) <> 1) and (Pos('https://', Url) <> 1) then
    begin
      MsgBox('The URL must start with http:// or https://', mbError, MB_OK);
      Result := False;
      Exit;
    end;
  end;
end;

// ── Write appsettings.json after files are copied ────────────────────────────
procedure CurStepChanged(CurStep: TSetupStep);
var
  AppSettingsPath : String;
  ApiUrl          : String;
  JsonContent     : String;
begin
  if CurStep = ssPostInstall then
  begin
    ApiUrl          := Trim(ApiUrlPage.Values[0]);
    AppSettingsPath := ExpandConstant('{app}\appsettings.json');

    // Build the full appsettings.json content with the user-supplied URL.
    // Using a simple string replace keeps this self-contained with no
    // external dependencies (no PowerShell, no jq).
    JsonContent :=
      '{' + #13#10 +
      '  "Logging": {' + #13#10 +
      '    "LogLevel": {' + #13#10 +
      '      "Default": "Information",' + #13#10 +
      '      "Microsoft.AspNetCore": "Warning"' + #13#10 +
      '    }' + #13#10 +
      '  },' + #13#10 +
      '  "AllowedHosts": "*",' + #13#10 +
      '  "MainApi": {' + #13#10 +
      '    "BaseUrl": "' + ApiUrl + '"' + #13#10 +
      '  }' + #13#10 +
      '}';

    if not SaveStringToFile(AppSettingsPath, JsonContent, False) then
      MsgBox('Warning: Could not write appsettings.json. You may need to set the address of the web app manually in: ' + AppSettingsPath, mbError, MB_OK);
  end;
end;

// ── Helper: check whether the Windows service already exists ─────────────────
function ServiceExists: Boolean;
var
  ResultCode: Integer;
begin
  Exec('sc.exe', 'query {#MyServiceName}', '', SW_HIDE, ewWaitUntilTerminated, ResultCode);
  Result := (ResultCode = 0);
end;
