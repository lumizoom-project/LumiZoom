#define MyAppName "LumiZoom"
#define MyAppVersion "1.0.0 RC5"
#define MyAppPublisher "Łukasz Kuczek"
#define MyAppExeName "LumiZoom.exe"

[Setup]
AppId={{93BA52B9-3AE3-4FBF-BB1D-B87C1C789BE9}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppVerName={#MyAppName} {#MyAppVersion}
AppPublisher={#MyAppPublisher}
AppPublisherURL=https://github.com/lumizoom-project/LumiZoom
AppSupportURL=https://github.com/lumizoom-project/LumiZoom/issues
DefaultDirName={autopf}\LumiZoom
DisableDirPage=yes
UsePreviousAppDir=no
DefaultGroupName=LumiZoom
DisableProgramGroupPage=yes
PrivilegesRequired=admin
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir=out
OutputBaseFilename=LumiZoom-1.0-RC5-x64
SetupIconFile=assets\LumiZoom.ico
UninstallDisplayIcon={app}\LumiZoom.ico
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
CloseApplications=yes
CloseApplicationsFilter=LumiZoom.exe
AppMutex=Local\LumiZoom.SingleInstance
VersionInfoVersion=1.0.0.10
VersionInfoCompany={#MyAppPublisher}
VersionInfoDescription=LumiZoom — instalator
VersionInfoProductName={#MyAppName}
VersionInfoProductVersion=1.0.0.10

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"
Name: "polish"; MessagesFile: "compiler:Languages\Polish.isl"

[CustomMessages]
english.TrustTitle=Local certificate for LumiZoom
polish.TrustTitle=Lokalny certyfikat LumiZoom
english.TrustSubtitle=Separate confirmation for a Windows trust change
polish.TrustSubtitle=Osobna zgoda na zmianę zaufania w systemie Windows
english.TrustDetails=To make mouse clicks work in the magnified view, Setup must sign LumiZoom using a new certificate created on this PC and add its public part to the computer's trusted roots. This trust applies to the whole PC. Setup does not import a certificate from another PC. If you do not agree, cancel now.
polish.TrustDetails=Aby kliknięcia trafiały w powiększony obraz, instalator podpisze LumiZoom nowym certyfikatem utworzonym na tym komputerze i doda jego część publiczną do zaufanych certyfikatów głównych całego komputera. Instalator nie importuje certyfikatu z innego komputera. Jeśli nie wyrażasz zgody, anuluj instalację.
english.TrustAccept=I agree to add this new local certificate.
polish.TrustAccept=Zgadzam się na dodanie nowego lokalnego certyfikatu.
english.TrustRequired=Setup needs your explicit consent to add the local certificate. Without it, cancel Setup. Silent installation is not supported.
polish.TrustRequired=Wymagana jest osobna zgoda na dodanie lokalnego certyfikatu. Bez zgody anuluj instalację. Tryb cichy nie jest obsługiwany.
english.TrustFailed=LumiZoom was not started because local signing or Windows trust verification failed. Check LumiZoom-UIAccess.log in the installation folder, if available.
polish.TrustFailed=LumiZoom nie został uruchomiony: podpis lokalny lub weryfikacja zaufania nie powiodły się. Sprawdź plik LumiZoom-UIAccess.log w folderze programu, jeśli jest dostępny.
english.AppRunning=LumiZoom is currently running. Close it from the tray icon menu and run the installer again.
polish.AppRunning=LumiZoom jest obecnie uruchomiony. Zamknij go z menu ikony w zasobniku i ponownie uruchom instalator.
english.AlreadyInstalled=LumiZoom version %1 is already installed.%n%nDo you want to update or repair it?
polish.AlreadyInstalled=LumiZoom w wersji %1 jest już zainstalowany.%n%nCzy chcesz go zaktualizować lub naprawić?

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"

[Files]
Source: "app-publish\LumiZoom.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "assets\LumiZoom.ico"; DestDir: "{app}"; Flags: ignoreversion
Source: "Prepare-LumiZoom.ps1"; DestDir: "{app}"; Flags: ignoreversion

[InstallDelete]
Type: files; Name: "{commondesktop}\LumiZoom.lnk"

[Icons]
Name: "{autoprograms}\LumiZoom"; Filename: "{app}\{#MyAppExeName}"; WorkingDir: "{app}"; IconFilename: "{app}\LumiZoom.ico"
Name: "{commondesktop}\LumiZoom"; Filename: "{app}\{#MyAppExeName}"; WorkingDir: "{app}"; IconFilename: "{app}\LumiZoom.ico"; Tasks: desktopicon

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "{cm:LaunchProgram,LumiZoom}"; Flags: shellexec nowait postinstall skipifsilent runasoriginaluser unchecked; Check: CanLaunchLumiZoom

[UninstallRun]
Filename: "{sys}\WindowsPowerShell\v1.0\powershell.exe"; Parameters: "-NoProfile -NonInteractive -ExecutionPolicy RemoteSigned -File ""{app}\Prepare-LumiZoom.ps1"" -Remove"; Flags: runhidden waituntilterminated; RunOnceId: "RemoveOwnedUIAccessCert"

[UninstallDelete]
Type: files; Name: "{app}\LumiZoom-UIAccess.log"

[Code]
var
  TrustPage: TInputOptionWizardPage;
  SigningSucceeded: Boolean;

procedure InitializeWizard();
begin
  TrustPage := CreateInputOptionPage(wpSelectTasks,
    ExpandConstant('{cm:TrustTitle}'), ExpandConstant('{cm:TrustSubtitle}'),
    ExpandConstant('{cm:TrustDetails}'), False, False);
  TrustPage.Add(ExpandConstant('{cm:TrustAccept}'));
  TrustPage.Values[0] := False;
end;

function NextButtonClick(CurPageID: Integer): Boolean;
begin
  Result := True;
  if (CurPageID = TrustPage.ID) and not TrustPage.Values[0] then
  begin
    MsgBox(ExpandConstant('{cm:TrustRequired}'), mbInformation, MB_OK);
    Result := False;
  end;
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
begin
  Result := '';
  if WizardSilent or not TrustPage.Values[0] then
    Result := ExpandConstant('{cm:TrustRequired}');
end;

procedure CurStepChanged(CurStep: TSetupStep);
var
  Code: Integer;
  Started: Boolean;
begin
  if CurStep = ssPostInstall then
  begin
    if WizardSilent or not TrustPage.Values[0] then
      RaiseException(ExpandConstant('{cm:TrustRequired}'));
    Code := -1;
    Started := Exec(
      ExpandConstant('{sys}\WindowsPowerShell\v1.0\powershell.exe'),
      ExpandConstant('-NoProfile -NonInteractive -ExecutionPolicy RemoteSigned -File "{app}\Prepare-LumiZoom.ps1"'),
      ExpandConstant('{app}'), SW_HIDE, ewWaitUntilTerminated, Code);
    if not Started or (Code <> 0) then
    begin
      Log(Format('Local UIAccess signing failed. Exit/system code: %d', [Code]));
      RaiseException(ExpandConstant('{cm:TrustFailed}'));
    end;
    SigningSucceeded := True;
  end;
end;

function CanLaunchLumiZoom(): Boolean;
begin
  Result := SigningSucceeded;
end;

function InitializeUninstall(): Boolean;
begin
  Result := not CheckForMutexes('Local\LumiZoom.SingleInstance');
  if not Result then
    MsgBox(ExpandConstant('{cm:AppRunning}'), mbError, MB_OK);
end;

function InitializeSetup(): Boolean;
var
  InstalledVersion: String;
  UninstallKey: String;
begin
  Result := False;

  if CheckForMutexes('Local\LumiZoom.SingleInstance') then
  begin
    MsgBox(ExpandConstant('{cm:AppRunning}'), mbError, MB_OK);
    Exit;
  end;

  UninstallKey := 'Software\Microsoft\Windows\CurrentVersion\Uninstall\{93BA52B9-3AE3-4FBF-BB1D-B87C1C789BE9}_is1';
  if RegQueryStringValue(HKLM64, UninstallKey, 'DisplayVersion', InstalledVersion) then
  begin
    if not WizardSilent then
    begin
      if MsgBox(FmtMessage(ExpandConstant('{cm:AlreadyInstalled}'), [InstalledVersion]),
        mbConfirmation, MB_YESNO) <> IDYES then
        Exit;
    end;
  end;

  Result := True;
end;
