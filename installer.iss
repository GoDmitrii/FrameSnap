[Setup]
AppId={{BB22EB60-97FB-4B65-B199-167015F0D60B}
AppName=FrameSnap
AppVersion=1.3.1
AppVerName=FrameSnap 1.3.1 — запись видео и скриншоты
DefaultDirName={localappdata}\Programs\FrameSnap
DisableDirPage=no
DisableProgramGroupPage=yes
DefaultGroupName=FrameSnap
PrivilegesRequired=lowest
WizardStyle=modern
SetupIconFile=assets\screen-recorder.ico
UninstallDisplayIcon={app}\FrameSnap.exe
OutputDir=.
OutputBaseFilename=FrameSnap-Setup-1.3.1
Compression=lzma2
SolidCompression=yes
MinVersion=10.0.19041
CloseApplications=yes
RestartApplications=no
UninstallDisplayName=FrameSnap — запись экрана и скриншоты

[Languages]
Name: "russian"; MessagesFile: "compiler:Languages\Russian.isl"

[Tasks]
Name: "startup"; Description: "Запускать FrameSnap при входе в Windows"; GroupDescription: "Дополнительно:"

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
Filename: "{app}\FrameSnap.exe"; Description: "Запустить программу FrameSnap"; Flags: nowait postinstall skipifsilent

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
        if Pending.Msg = $0012 then begin Result := 'Установка отменена.'; Exit; end;
        TranslateMessage(Pending);
        DispatchMessage(Pending);
      end;
      Sleep(100);
    end;
    Result := 'Программа ещё работает. Дождитесь сохранения записи. Если установлена старая версия, выберите «Выход» в её меню трея и повторите установку.';
  end;
end;

procedure CurStepChanged(CurStep: TSetupStep);
begin
  if CurStep = ssPostInstall then
  begin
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
