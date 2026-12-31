; Built by build.ps1, which passes Version and PublishDir.
#define App "Jinn Sticky Notes"
#define Exe "JinnStickyNotes.exe"
; The same name as in App.xaml.cs.
#define Instance "JinnStickyNotes.SingleInstance"

[Setup]
AppId={{B1D5B0E4-5C0B-4E57-9C39-2F6B7D1C8A43}
AppName={#App}
AppVersion={#Version}
AppPublisher=Jinn Widgets
VersionInfoVersion={#Version}
DefaultDirName={autopf}\Jinn Widgets\Sticky Notes
; For the current user only, so no administrator password is needed.
PrivilegesRequired=lowest
DisableProgramGroupPage=yes
DisableDirPage=auto
LicenseFile=..\LICENSE
SetupIconFile=..\src\app.ico
UninstallDisplayIcon={app}\{#Exe}
UninstallDisplayName={#App}
WizardStyle=modern
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.17763
Compression=lzma2
SolidCompression=yes
; The app has no ordinary window, so it is asked to quit in code below.
CloseApplications=no
OutputDir=..\dist
OutputBaseFilename=JinnStickyNotes-Setup-{#Version}

[Tasks]
Name: startup; Description: "Start with Windows"

[InstallDelete]
Type: files; Name: "{app}\*.dll"

[Files]
Source: "{#PublishDir}\*"; DestDir: "{app}"; Flags: recursesubdirs ignoreversion
Source: "..\LICENSE"; DestDir: "{app}"; DestName: "LICENSE.txt"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\{#App}"; Filename: "{app}\{#Exe}"

[Registry]
; The same entry as "Start with Windows" in the app.
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "JinnStickyNotes"; ValueData: """{app}\{#Exe}"""; Tasks: startup

[Run]
Filename: "{app}\{#Exe}"; Description: "Open {#App}"; Flags: nowait postinstall skipifsilent

[Code]
const RunKey = 'Software\Microsoft\Windows\CurrentVersion\Run';

function OpenEvent(Access: LongWord; Inherit: BOOL; Name: String): THandle; external 'OpenEventW@kernel32.dll stdcall';
function SetEvent(Event: THandle): BOOL; external 'SetEvent@kernel32.dll stdcall';
function CloseHandle(Handle: THandle): BOOL; external 'CloseHandle@kernel32.dll stdcall';

{ Asks a running copy, from any folder, to save and quit, and waits up to 10 seconds. }
function AppClosed: Boolean;
var Event: THandle; I: Integer;
begin
  Event := OpenEvent(2, False, '{#Instance}.Quit'); { EVENT_MODIFY_STATE }
  if Event <> 0 then
  begin
    SetEvent(Event);
    CloseHandle(Event);
  end;
  for I := 1 to 40 do
    if CheckForMutexes('{#Instance}') then Sleep(250) else break;
  Result := not CheckForMutexes('{#Instance}');
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
begin
  if AppClosed then Result := ''
  else Result := '{#App} is still running. Right-click its icon by the clock, choose Quit, then try again.';
end;

function InitializeUninstall: Boolean;
begin
  Result := AppClosed;
  if not Result then
    SuppressibleMsgBox('{#App} is still running. Right-click its icon by the clock, choose Quit, then try again.', mbError, MB_OK, IDOK);
end;

procedure CurUninstallStepChanged(Step: TUninstallStep);
var Value: String;
begin
  { "Start with Windows" may have been turned on in the app. Leave it if it belongs to another copy. }
  if (Step = usPostUninstall) and RegQueryStringValue(HKCU, RunKey, 'JinnStickyNotes', Value) and (Pos(Lowercase(ExpandConstant('{app}\')), Lowercase(Value)) > 0) then
    RegDeleteValue(HKCU, RunKey, 'JinnStickyNotes');
end;
