param([string]$OutputDirectory = $PSScriptRoot)
$ErrorActionPreference = 'Stop'
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
New-Item -ItemType Directory -Force -Path $OutputDirectory | Out-Null
& $compiler /nologo /target:winexe /optimize+ /win32icon:"$PSScriptRoot\assets\screen-recorder.ico" /win32manifest:"$PSScriptRoot\src\app.manifest" /out:"$OutputDirectory\FrameSnap.exe" /reference:System.Web.Extensions.dll /reference:System.Windows.Forms.dll /reference:System.Drawing.dll /reference:"$PSScriptRoot\NAudio.dll" "/resource:$PSScriptRoot\NAudio.dll,ScreenRecorder.NAudio.dll" "/resource:$PSScriptRoot\src\Languages.txt,FrameSnap.Languages" "$PSScriptRoot\src\Localization.cs" "$PSScriptRoot\src\AppUpdater.cs" "$PSScriptRoot\src\AssemblyInfo.cs" "$PSScriptRoot\src\Bootstrap.cs" "$PSScriptRoot\src\Recorder.cs" "$PSScriptRoot\src\AudioTrack.cs" "$PSScriptRoot\src\ScreenshotEditor.cs" "$PSScriptRoot\src\Settings.cs" "$PSScriptRoot\src\VideoPreset.cs" "$PSScriptRoot\src\WindowsStartup.cs" "$PSScriptRoot\src\RecordingPanel.cs" "$PSScriptRoot\src\RecordingFrame.cs" "$PSScriptRoot\src\HotkeyWindow.cs"
if ($LASTEXITCODE -ne 0) { throw 'Ошибка сборки' }
