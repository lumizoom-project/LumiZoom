#define AppTitle "LumiZoom RC6 Test 2"
#define BinaryName "LumiZoom.exe"
#define BuildNumber "1.0.0.12"

[Setup]
AppId={{2EB71A65-59C3-4BA0-9AB5-CDC8525D89E2}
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
SetupArchitecture=x64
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
OutputBaseFilename=LumiZoom-RC6-Test2-Setup-x64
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
