[Setup]
AppId={{BB22EB60-97FB-4B65-B199-167015F0D60B}
AppName=FrameSnap
AppVersion=1.4.0
AppVerName=FrameSnap 1.4.0
DefaultDirName={localappdata}\Programs\FrameSnap
DisableDirPage=no
DisableProgramGroupPage=yes
DefaultGroupName=FrameSnap
PrivilegesRequired=lowest
WizardStyle=modern
LanguageDetectionMethod=uilanguage
ShowLanguageDialog=auto
UsePreviousLanguage=yes
SetupIconFile=assets\screen-recorder.ico
UninstallDisplayIcon={app}\FrameSnap.exe
OutputDir=.
OutputBaseFilename=FrameSnap-Setup-1.4.0
Compression=lzma2
SolidCompression=yes
MinVersion=10.0.19041
CloseApplications=yes
RestartApplications=no
UninstallDisplayName=FrameSnap

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"
Name: "german"; MessagesFile: "compiler:Languages\German.isl"
Name: "spanish"; MessagesFile: "compiler:Languages\Spanish.isl"
Name: "russian"; MessagesFile: "compiler:Languages\Russian.isl"
Name: "ukrainian"; MessagesFile: "compiler:Languages\Ukrainian.isl"

[CustomMessages]
english.LanguageCode=en
english.StartupTask=Start FrameSnap with Windows
english.ExtraTasks=Additional options:
english.LaunchApp=Launch FrameSnap
english.SetupCancelled=Installation cancelled.
english.StillRunning=FrameSnap is still running. Wait for the recording to save. For older versions, choose Exit in the tray menu and try again.
german.LanguageCode=de
german.StartupTask=FrameSnap mit Windows starten
german.ExtraTasks=Weitere Optionen:
german.LaunchApp=FrameSnap starten
german.SetupCancelled=Installation abgebrochen.
german.StillRunning=FrameSnap wird noch ausgeführt. Warten Sie, bis die Aufnahme gespeichert ist. Bei älteren Versionen im Infobereich Beenden wählen und erneut versuchen.
spanish.LanguageCode=es
spanish.StartupTask=Iniciar FrameSnap con Windows
spanish.ExtraTasks=Opciones adicionales:
spanish.LaunchApp=Iniciar FrameSnap
spanish.SetupCancelled=Instalación cancelada.
spanish.StillRunning=FrameSnap sigue en ejecución. Espera a que se guarde la grabación. En versiones anteriores, elige Salir en la bandeja e inténtalo de nuevo.
russian.LanguageCode=ru
russian.StartupTask=Запускать FrameSnap при входе в Windows
russian.ExtraTasks=Дополнительно:
russian.LaunchApp=Запустить FrameSnap
russian.SetupCancelled=Установка отменена.
russian.StillRunning=Программа ещё работает. Дождитесь сохранения записи. Для старой версии выберите «Выход» в меню трея и повторите установку.
ukrainian.LanguageCode=uk
ukrainian.StartupTask=Запускати FrameSnap разом із Windows
ukrainian.ExtraTasks=Додатково:
ukrainian.LaunchApp=Запустити FrameSnap
ukrainian.SetupCancelled=Встановлення скасовано.
ukrainian.StillRunning=Програма ще працює. Дочекайтеся збереження запису. Для старої версії виберіть «Вихід» у меню трея та повторіть встановлення.

[Tasks]
Name: "startup"; Description: "{cm:StartupTask}"; GroupDescription: "{cm:ExtraTasks}"

[Files]
Source: "release\FrameSnap\FrameSnap.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "README.txt"; DestDir: "{app}"; Flags: ignoreversion
Source: "NAudio-LICENSE.txt"; DestDir: "{app}"; Flags: ignoreversion
Source: "tools\ffmpeg.exe"; DestDir: "{app}\tools"; Flags: ignoreversion
Source: "tools\FFmpeg-LICENSE"; DestDir: "{app}\tools"; Flags: ignoreversion
Source: "tools\FFmpeg-README.txt"; DestDir: "{app}\tools"; Flags: ignoreversion

[Icons]
Name: "{userdesktop}\FrameSnap"; Filename: "{app}\FrameSnap.exe"; WorkingDir: "{app}"; IconFilename: "{app}\FrameSnap.exe"; Check: not WizardNoIcons
Name: "{userprograms}\FrameSnap\FrameSnap"; Filename: "{app}\FrameSnap.exe"; WorkingDir: "{app}"; IconFilename: "{app}\FrameSnap.exe"; Check: not WizardNoIcons

[InstallDelete]
Type: files; Name: "{app}\Экран.exe"
Type: files; Name: "{userdesktop}\Запись экрана.lnk"
Type: files; Name: "{userprograms}\Экран\Запись экрана.lnk"
Type: dirifempty; Name: "{userprograms}\Экран"

[Run]
Filename: "{app}\FrameSnap.exe"; Description: "{cm:LaunchApp}"; Flags: nowait postinstall skipifsilent

[Code]
procedure InitializeWizard();
begin
  if RegKeyExists(HKCU, 'Software\Microsoft\Windows\CurrentVersion\Uninstall\{BB22EB60-97FB-4B65-B199-167015F0D60B}_is1') then
  begin
    if RegValueExists(HKCU, 'Software\Microsoft\Windows\CurrentVersion\Run', 'FrameSnap') or RegValueExists(HKCU, 'Software\Microsoft\Windows\CurrentVersion\Run', 'ScreenRecorder') then WizardSelectTasks('startup')
    else WizardSelectTasks('!startup');
  end;
end;

function RegisterWindowMessage(lpString: String): Cardinal;
  external 'RegisterWindowMessageW@user32.dll stdcall';
function PostMessage(hWnd: Integer; Msg: Cardinal; wParam, lParam: Integer): Boolean;
  external 'PostMessageW@user32.dll stdcall';

function OpenEvent(DesiredAccess: Cardinal; InheritHandle: Boolean; Name: String): THandle;
  external 'OpenEventW@kernel32.dll stdcall';
function SetEvent(EventHandle: THandle): Boolean;
  external 'SetEvent@kernel32.dll stdcall';
function CloseHandle(Handle: THandle): Boolean;
  external 'CloseHandle@kernel32.dll stdcall';
function FindWindow(ClassName: Integer; WindowName: String): THandle;
  external 'FindWindowW@user32.dll stdcall';

type
  TUpdateMessage = record
    Window: THandle;
    Msg: Cardinal;
    WParam: LongWord;
    LParam: Longint;
    Time: Cardinal;
    X: Longint;
    Y: Longint;
    PrivateData: Cardinal;
  end;
function PeekMessage(var Msg: TUpdateMessage; Window: THandle; MinFilter, MaxFilter, Remove: Cardinal): Boolean;
  external 'PeekMessageW@user32.dll stdcall';
function TranslateMessage(var Msg: TUpdateMessage): Boolean;
  external 'TranslateMessage@user32.dll stdcall';
function DispatchMessage(var Msg: TUpdateMessage): Longint;
  external 'DispatchMessageW@user32.dll stdcall';

function PrepareToInstall(var NeedsRestart: Boolean): String;
var Attempts: Integer; Signal, Window: THandle; Pending: TUpdateMessage;
begin
  Result := '';
  if CheckForMutexes('Local\ScreenRecorder.Desktop.SingleInstance') then
  begin
    Signal := OpenEvent(2, False, 'Local\FrameSnap.ExitForUpdate');
    if Signal <> 0 then begin SetEvent(Signal); CloseHandle(Signal); end;
    Window := FindWindow(0, 'FrameSnap 1.2.0 • Видео и скриншоты');
    if Window <> 0 then PostMessage(Window, RegisterWindowMessage('ScreenRecorder.Desktop.ExitForUpdate.01'), 0, 0);
    PostMessage($FFFF, RegisterWindowMessage('ScreenRecorder.Desktop.ExitForUpdate.01'), 0, 0);
    for Attempts := 1 to 600 do
    begin
      if not CheckForMutexes('Local\ScreenRecorder.Desktop.SingleInstance') then Exit;
      while PeekMessage(Pending, 0, 0, 0, 1) do
      begin
        if Pending.Msg = $0012 then begin Result := CustomMessage('SetupCancelled'); Exit; end;
        TranslateMessage(Pending);
        DispatchMessage(Pending);
      end;
      Sleep(100);
    end;
    Result := CustomMessage('StillRunning');
  end;
end;

procedure CurStepChanged(CurStep: TSetupStep);
begin
  if CurStep = ssPostInstall then
  begin
    RegWriteStringValue(HKCU, 'Software\FrameSnap', 'InstallLanguage', ExpandConstant('{cm:LanguageCode}'));
    RegDeleteValue(HKCU, 'Software\Microsoft\Windows\CurrentVersion\Run', 'ScreenRecorder');
    if WizardIsTaskSelected('startup') then
      RegWriteStringValue(HKCU, 'Software\Microsoft\Windows\CurrentVersion\Run', 'FrameSnap', '"' + ExpandConstant('{app}\FrameSnap.exe') + '" --startup');
    if not WizardIsTaskSelected('startup') then
      RegDeleteValue(HKCU, 'Software\Microsoft\Windows\CurrentVersion\Run', 'FrameSnap');
  end;
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var StartupCommand: String;
begin
  if CurUninstallStep = usUninstall then
  begin
    if RegQueryStringValue(HKCU, 'Software\Microsoft\Windows\CurrentVersion\Run', 'FrameSnap', StartupCommand) then
      if CompareText(StartupCommand, '"' + ExpandConstant('{app}\FrameSnap.exe') + '" --startup') = 0 then
        RegDeleteValue(HKCU, 'Software\Microsoft\Windows\CurrentVersion\Run', 'FrameSnap');
  end;
end;
