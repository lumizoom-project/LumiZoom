#define AppTitle "LumiZoom RC6"
#define BinaryName "LumiZoom.exe"
#define BuildNumber "1.0.0.16"

[Setup]
AppId={{A5FB6844-5990-4427-97BF-82DFD685DE6C}
AppName={#AppTitle}
AppVersion={#BuildNumber}
AppVerName={#AppTitle}
AppPublisher=Łukasz Kuczek
AppPublisherURL=https://github.com/lumizoom-project/LumiZoom
AppSupportURL=https://github.com/lumizoom-project/LumiZoom/issues
DefaultDirName={localappdata}\Programs\{#AppTitle}
DisableDirPage=yes
DisableProgramGroupPage=yes
UsePreviousAppDir=no
UsePreviousTasks=no
PrivilegesRequired=lowest
#if VER >= EncodeVer(7, 0, 0)
SetupArchitecture=x64
#endif
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.17763
AppMutex=Local\LumiZoom.SingleInstance
CloseApplications=no
RestartApplications=no
WizardStyle=modern
ShowLanguageDialog=yes
SetupIconFile=input\LumiZoom.ico
UninstallDisplayName={#AppTitle}
UninstallDisplayIcon={app}\{#BinaryName}
VersionInfoVersion={#BuildNumber}
VersionInfoProductVersion={#BuildNumber}
VersionInfoCompany=Łukasz Kuczek
VersionInfoDescription={#AppTitle} Setup
VersionInfoProductName={#AppTitle}
OutputDir=out
OutputBaseFilename=LumiZoom-RC6-Setup-x64
Compression=lzma2/normal
SolidCompression=yes
TimeStampsInUTC=yes

[Languages]
Name: "polish"; MessagesFile: "compiler:Languages\Polish.isl"
Name: "english"; MessagesFile: "compiler:Default.isl"

[Messages]
polish.SetupAppRunningError=Przed instalacją %1 zamknij wszystkie wersje LumiZoom. Kliknij prawym przyciskiem ikonę obok zegara, wybierz „Zamknij” i kliknij OK, aby kontynuować.
english.SetupAppRunningError=Before installing %1, exit all copies of LumiZoom from the notification area. Click OK to continue.
polish.UninstallAppRunningError=Przed odinstalowaniem %1 zamknij wszystkie wersje LumiZoom z menu ikony obok zegara. Kliknij OK, aby kontynuować.
english.UninstallAppRunningError=Before uninstalling %1, exit all copies of LumiZoom from the notification area. Click OK to continue.

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
Source: "input\{#BinaryName}"; DestDir: "{app}"; Flags: ignoreversion
Source: "input\LICENSE"; DestDir: "{app}"; DestName: "LICENSE.txt"; Flags: ignoreversion

[Icons]
Name: "{userprograms}\{#AppTitle}"; Filename: "{app}\{#BinaryName}"; WorkingDir: "{app}"
Name: "{userdesktop}\{#AppTitle}"; Filename: "{app}\{#BinaryName}"; WorkingDir: "{app}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#BinaryName}"; Description: "{cm:LaunchProgram,{#AppTitle}}"; Flags: nowait postinstall skipifsilent runasoriginaluser

[Code]
const
  RunKey = 'Software\Microsoft\Windows\CurrentVersion\Run';

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var
  Cmd: String;
begin
  if CurUninstallStep = usUninstall then
    if RegQueryStringValue(HKCU, RunKey, '{#AppTitle}', Cmd) then
      if CompareText(Cmd, ExpandConstant('"{app}\{#BinaryName}"')) = 0 then
        RegDeleteValue(HKCU, RunKey, '{#AppTitle}');
end;
