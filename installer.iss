[Setup]
AppId={{BB22EB60-97FB-4B65-B199-167015F0D60B}
AppName=FrameSnap
AppVersion=1.2.0
AppVerName=FrameSnap 1.2.0 — запись видео и скриншоты
DefaultDirName={localappdata}\Programs\FrameSnap
DisableDirPage=no
DisableProgramGroupPage=yes
DefaultGroupName=FrameSnap
PrivilegesRequired=lowest
WizardStyle=modern
SetupIconFile=assets\screen-recorder.ico
UninstallDisplayIcon={app}\FrameSnap.exe
OutputDir=.
OutputBaseFilename=FrameSnap-Setup-1.2.0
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
function RegisterWindowMessage(lpString: String): Cardinal;
  external 'RegisterWindowMessageW@user32.dll stdcall';
function PostMessage(hWnd: Integer; Msg: Cardinal; wParam, lParam: Integer): Boolean;
  external 'PostMessageW@user32.dll stdcall';

function PrepareToInstall(var NeedsRestart: Boolean): String;
var Attempts: Integer;
begin
  Result := '';
  if CheckForMutexes('Local\ScreenRecorder.Desktop.SingleInstance') then
  begin
    PostMessage($FFFF, RegisterWindowMessage('ScreenRecorder.Desktop.ExitForUpdate.01'), 0, 0);
    for Attempts := 1 to 600 do
    begin
      if not CheckForMutexes('Local\ScreenRecorder.Desktop.SingleInstance') then Exit;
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
