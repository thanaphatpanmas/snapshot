; Inno Setup 6 script. Build Snapshot.exe first (.\build.ps1), then: ISCC installer\Snapshot.iss
; The version is read from Snapshot.exe, which gets it from AppInfo.Version.

#define AppName "Snapshot"
#define AppExe "Snapshot.exe"
; ISCC /DSourceExe=<path> packages an exe built elsewhere (build.ps1 -Output).
#ifndef SourceExe
  #define SourceExe AddBackslash(SourcePath) + "..\" + AppExe
#endif
#define AppVersion GetStringFileInfo(SourceExe, "ProductVersion")
#define AppUrl "https://github.com/thanaphatpanmas/snapshot"

[Setup]
; Never change AppId: it is how upgrades and uninstall find an existing installation.
AppId={{6F3C2A1E-8B4D-4E7A-9C51-2D7E0B9F4A63}
AppName={#AppName}
AppVersion={#AppVersion}
AppVerName={#AppName} {#AppVersion}
AppPublisher=Thanaphat Panmas
AppPublisherURL={#AppUrl}
AppSupportURL={#AppUrl}/issues
AppUpdatesURL={#AppUrl}/releases
VersionInfoVersion={#AppVersion}
; Installs for all users into C:\Program Files\<AppName> by default, so it asks for administrator rights.
; The folder can be changed on the first install (DisableDirPage=auto); updates keep the folder that was chosen.
PrivilegesRequired=admin
DefaultDirName={autopf}\{#AppName}
DisableProgramGroupPage=yes
DisableDirPage=auto
; Snapshot holds this mutex while running, so Setup asks the user to quit it before replacing or removing files.
AppMutex={#AppName}.SingleInstance
CloseApplications=yes
MinVersion=10.0.15063
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
LicenseFile=..\LICENSE
SetupIconFile=..\assets\Snapshot.ico
UninstallDisplayIcon={app}\{#AppExe}
OutputDir=..\dist
OutputBaseFilename=Snapshot-Setup-{#AppVersion}
Compression=lzma2
SolidCompression=yes
WizardStyle=modern

[Languages]
; Inno Setup ships no official Thai translation, so the wizard is English only.
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked
Name: "startup"; Description: "{cm:AutoStartProgram,{#AppName}}"; GroupDescription: "{cm:AutoStartProgramGroupDescription}"

[Files]
Source: "{#SourceExe}"; DestDir: "{app}"; DestName: "{#AppExe}"; Flags: ignoreversion
Source: "..\LICENSE"; DestDir: "{app}"; DestName: "LICENSE.txt"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\{#AppName}"; Filename: "{app}\{#AppExe}"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExe}"; Tasks: desktopicon

[Registry]
; Same value the app's own "Start when Windows starts" setting writes, so either side can turn it off.
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "{#AppName}"; ValueData: """{app}\{#AppExe}"" --startup"; Tasks: startup; Flags: uninsdeletevalue

[Run]
Filename: "{app}\{#AppExe}"; Description: "{cm:LaunchProgram,{#AppName}}"; Flags: nowait postinstall skipifsilent
; An in-app update (/UPDATE=1) starts Snapshot again as the signed-in user, not as the administrator Setup may run as.
Filename: "{app}\{#AppExe}"; Flags: nowait runasoriginaluser; Check: IsUpdate

[Code]
const
  RunKey = 'Software\Microsoft\Windows\CurrentVersion\Run';
  PerUserUninstallKey = 'Software\Microsoft\Windows\CurrentVersion\Uninstall\{6F3C2A1E-8B4D-4E7A-9C51-2D7E0B9F4A63}_is1';

// Earlier versions could also install for one user into %LOCALAPPDATA%\Programs. That copy is removed here so only
// one is left. Its own uninstaller is not used: it finishes in the background and would then delete the "start with
// Windows" value this setup has just written. The value is moved to the new folder instead.
procedure RemovePerUserInstall;
var
  OldDir, RunValue: String;
begin
  if not RegQueryStringValue(HKCU, PerUserUninstallKey, 'InstallLocation', OldDir) then Exit;
  OldDir := AddBackslash(OldDir);
  if FileExists(OldDir + '{#AppExe}') then DelTree(OldDir, True, True, True);
  DeleteFile(ExpandConstant('{userprograms}\{#AppName}.lnk'));
  DeleteFile(ExpandConstant('{userdesktop}\{#AppName}.lnk'));
  RegDeleteKeyIncludingSubkeys(HKCU, PerUserUninstallKey);
  if RegQueryStringValue(HKCU, RunKey, '{#AppName}', RunValue) and (Pos(Lowercase(OldDir), Lowercase(RunValue)) > 0) then
    RegWriteStringValue(HKCU, RunKey, '{#AppName}', '"' + ExpandConstant('{app}\{#AppExe}') + '" --startup');
end;

procedure CurStepChanged(CurStep: TSetupStep);
begin
  if CurStep = ssInstall then RemovePerUserInstall;
end;

function IsUpdate: Boolean;
begin
  Result := ExpandConstant('{param:UPDATE|0}') = '1';
end;

// Snapshot starts an update by running this installer and quits once it sees the "Updating" mutex,
// i.e. after any administrator prompt was accepted. Wait (up to 30 s) for it to be gone before installing.
function InitializeSetup: Boolean;
var
  Waited: Integer;
begin
  if IsUpdate then
  begin
    CreateMutex('{#AppName}.Updating');
    Waited := 0;
    while CheckForMutexes('{#AppName}.SingleInstance') and (Waited < 30000) do
    begin
      Sleep(250);
      Waited := Waited + 250;
    end;
  end;
  Result := True;
end;

// The app may have written the Run value itself even if the "startup" task was not chosen.
procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
begin
  if CurUninstallStep = usPostUninstall then
    RegDeleteValue(HKEY_CURRENT_USER, 'Software\Microsoft\Windows\CurrentVersion\Run', '{#AppName}');
end;
