#define Product "Grid Launcher"
#define ProductId "MarlooSA.GridLauncher"
#define Exe "GridLauncher.exe"
#define Home "https://github.com/MarlooSA/GridLauncher"

[Setup]
AppId={#ProductId}
AppName={#Product}
AppVersion={#AppVersion}
AppVerName={#Product} v{#AppVersion}
AppPublisher=MarlooSA
AppPublisherURL={#Home}
AppSupportURL={#Home}/issues
AppUpdatesURL={#Home}/releases/latest
VersionInfoVersion={#AppVersion}
VersionInfoDescription={#Product} Setup
VersionInfoCompany=MarlooSA
DefaultDirName={localappdata}\Programs\{#Product}
DisableDirPage=no
UsePreviousAppDir=yes
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
AppMutex=3ArabSim.GridLauncher.SingleInstance
SetupMutex=MarlooSA.GridLauncher.Setup
CloseApplications=no
RestartApplications=no
ShowLanguageDialog=yes
WizardStyle=modern dynamic
SetupIconFile=..\src\Assets\icon.ico
UninstallFilesDir={app}\Uninstall
UninstallDisplayName={#Product}
UninstallDisplayIcon={app}\{#Exe}
OutputBaseFilename=GridLauncher-Setup-v{#AppVersion}-x64
Compression=lzma2/normal
SolidCompression=yes

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"
Name: "arabic"; MessagesFile: "compiler:Languages\Arabic.isl"

[Messages]
english.SelectDirBrowseLabel=For a new install, browse to an empty folder you can write to.%nProfiles and settings stay in your Windows user folder.
arabic.SelectDirBrowseLabel=للتثبيت لأول مرة، اختر مجلدًا فارغًا تملك صلاحية الكتابة فيه.%nتُحفظ البروفايلات والإعدادات في مجلد المستخدم الخاص بك في ويندوز.
english.SetupAppRunningError=Quit %1 before installing. If it is in the system tray, right-click its icon and choose Quit. Then click OK.
arabic.SetupAppRunningError=أغلق %1 قبل التثبيت. إذا كان يعمل في الخلفية، اضغط بزر الفأرة الأيمن على أيقونته بجانب الساعة واختر «خروج»، ثم اضغط موافق.
english.UninstallAppRunningError=Quit %1 before uninstalling. If it is in the system tray, right-click its icon and choose Quit. Then click OK.
arabic.UninstallAppRunningError=أغلق %1 قبل الإزالة. إذا كان يعمل في الخلفية، اضغط بزر الفأرة الأيمن على أيقونته بجانب الساعة واختر «خروج»، ثم اضغط موافق.
english.ConfirmUninstall=Remove %1 and its shortcuts?%n%nYour profiles, settings and activity log will be kept on this PC.
arabic.ConfirmUninstall=هل تريد إزالة %1 واختصاراته؟%n%nستبقى البروفايلات والإعدادات وسجل العمليات محفوظة على جهازك.

[CustomMessages]
english.UsedFolder=This folder contains other files. Choose an empty folder or create a new one for Grid Launcher.
arabic.UsedFolder=المجلد يحتوي على ملفات أخرى. اختر مجلدًا فارغًا أو أنشئ مجلدًا جديدًا لبرنامج Grid Launcher.
english.MoveFirst=Grid Launcher is already installed in %1.%nSelect that folder to update, or uninstall the current copy first to change folders. Your profiles will be kept.
arabic.MoveFirst=البرنامج مثبّت في %1.%nاختر نفس المجلد للتحديث، أو أزل النسخة المثبّتة أولًا لتغيير المسار. ستبقى بروفايلاتك محفوظة.
english.DataFolder=This folder is reserved for your profiles. Choose a different folder.
arabic.DataFolder=هذا المجلد مخصص لحفظ بروفايلاتك. اختر مجلدًا آخر.

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
Source: "{#Payload}\{#Exe}"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#Payload}\*.dll"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{userprograms}\{#Product}\{#Product}"; Filename: "{app}\{#Exe}"; WorkingDir: "{app}"
Name: "{userprograms}\{#Product}\{cm:UninstallProgram,{#Product}}"; Filename: "{uninstallexe}"
Name: "{userdesktop}\{#Product}"; Filename: "{app}\{#Exe}"; WorkingDir: "{app}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#Exe}"; WorkingDir: "{app}"; Description: "{cm:LaunchProgram,{#Product}}"; Flags: postinstall nowait skipifsilent

[Code]
const
  RunKey = 'Software\Microsoft\Windows\CurrentVersion\Run';
  RunName = 'GridLauncher';
  UninstallKey = 'Software\Microsoft\Windows\CurrentVersion\Uninstall\{#ProductId}_is1';

function StartupCommand: String;
begin
  Result := '"' + ExpandConstant('{app}\{#Exe}') + '" --startup';
end;

function DirectoryProblem: String;
var
  Previous, Chosen: String;
  Entry: TFindRec;
begin
  Result := '';
  Chosen := RemoveBackslashUnlessRoot(ExpandFileName(WizardDirValue));
  if CompareText(Chosen, ExpandConstant('{localappdata}\GridLauncher')) = 0 then
  begin
    Result := CustomMessage('DataFolder');
    Exit;
  end;
  if RegQueryStringValue(HKCU, UninstallKey, 'InstallLocation', Previous) and (Previous <> '') then
  begin
    if CompareText(RemoveBackslashUnlessRoot(Previous), Chosen) <> 0 then
      Result := FmtMessage(CustomMessage('MoveFirst'), [Previous]);
    Exit;
  end;
  if FindFirst(AddBackslash(Chosen) + '*', Entry) then
  try
    repeat
      if (Entry.Name <> '.') and (Entry.Name <> '..') then
      begin
        Result := CustomMessage('UsedFolder');
        Exit;
      end;
    until not FindNext(Entry);
  finally
    FindClose(Entry);
  end;
end;

function NextButtonClick(CurPageID: Integer): Boolean;
var
  Problem: String;
begin
  Result := True;
  if CurPageID = wpSelectDir then
  begin
    Problem := DirectoryProblem;
    if Problem <> '' then
    begin
      SuppressibleMsgBox(Problem, mbError, MB_OK, IDOK);
      Result := False;
    end;
  end;
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
begin
  Result := DirectoryProblem;
end;

procedure CurStepChanged(CurStep: TSetupStep);
var
  Existing: String;
begin
  { Preserve an existing opt-in when switching from the portable launcher. }
  if CurStep = ssPostInstall then
    if RegQueryStringValue(HKCU, RunKey, RunName, Existing) then
      if (Copy(Existing, 1, 1) = '"') and
         (CompareText(ExtractFileName(Existing), '{#Exe}" --startup') = 0) then
        RegWriteStringValue(HKCU, RunKey, RunName, StartupCommand);
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var
  Existing: String;
begin
  if CurUninstallStep = usPostUninstall then
    if RegQueryStringValue(HKCU, RunKey, RunName, Existing) then
      if CompareText(Existing, StartupCommand) = 0 then
        RegDeleteValue(HKCU, RunKey, RunName);
end;
