[Setup]
AppId={{BB22EB60-97FB-4B65-B199-167015F0D60B}
AppName=Экран
AppVersion=1.1.6
AppVerName=Экран — запись видео и скриншоты
DefaultDirName={localappdata}\Programs\Экран
DisableDirPage=no
DisableProgramGroupPage=yes
DefaultGroupName=Экран
PrivilegesRequired=lowest
WizardStyle=modern
SetupIconFile=assets\screen-recorder.ico
UninstallDisplayIcon={app}\Экран.exe
OutputDir=.
OutputBaseFilename=Экран-Установка
Compression=lzma2
SolidCompression=yes
MinVersion=10.0.19041
CloseApplications=yes
RestartApplications=no
UninstallDisplayName=Экран — запись экрана и скриншоты

[Languages]
Name: "russian"; MessagesFile: "compiler:Languages\Russian.isl"

[Tasks]
Name: "startup"; Description: "Запускать Экран при входе в Windows"; GroupDescription: "Дополнительно:"

[Files]
Source: "release\Экран\Экран.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "README.txt"; DestDir: "{app}"; Flags: ignoreversion
Source: "NAudio-LICENSE.txt"; DestDir: "{app}"; Flags: ignoreversion
Source: "tools\ffmpeg.exe"; DestDir: "{app}\tools"; Flags: ignoreversion
Source: "tools\FFmpeg-LICENSE"; DestDir: "{app}\tools"; Flags: ignoreversion
Source: "tools\FFmpeg-README.txt"; DestDir: "{app}\tools"; Flags: ignoreversion

[Icons]
Name: "{userdesktop}\Запись экрана"; Filename: "{app}\Экран.exe"; WorkingDir: "{app}"; IconFilename: "{app}\Экран.exe"; Check: not WizardNoIcons
Name: "{userprograms}\Экран\Запись экрана"; Filename: "{app}\Экран.exe"; WorkingDir: "{app}"; IconFilename: "{app}\Экран.exe"; Check: not WizardNoIcons

[Run]
Filename: "{app}\Экран.exe"; Description: "Запустить программу Экран"; Flags: nowait postinstall skipifsilent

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
    if WizardIsTaskSelected('startup') then
      RegWriteStringValue(HKCU, 'Software\Microsoft\Windows\CurrentVersion\Run', 'ScreenRecorder', '"' + ExpandConstant('{app}\Экран.exe') + '" --startup');
    if not WizardIsTaskSelected('startup') then
      RegDeleteValue(HKCU, 'Software\Microsoft\Windows\CurrentVersion\Run', 'ScreenRecorder');
  end;
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var StartupCommand: String;
begin
  if CurUninstallStep = usUninstall then
  begin
    if RegQueryStringValue(HKCU, 'Software\Microsoft\Windows\CurrentVersion\Run', 'ScreenRecorder', StartupCommand) then
      if CompareText(StartupCommand, '"' + ExpandConstant('{app}\Экран.exe') + '" --startup') = 0 then
        RegDeleteValue(HKCU, 'Software\Microsoft\Windows\CurrentVersion\Run', 'ScreenRecorder');
  end;
end;
