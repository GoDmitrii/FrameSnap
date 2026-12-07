$ErrorActionPreference = 'Stop'
[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
$toolsPath = Join-Path $PSScriptRoot 'tools'
New-Item -ItemType Directory -Force $toolsPath | Out-Null
$zipPath = Join-Path $toolsPath 'ffmpeg.zip'
$extractPath = Join-Path $toolsPath 'unpacked'
Write-Host 'Загрузка FFmpeg с gyan.dev...'
& curl.exe -L --fail --connect-timeout 20 --max-time 240 'https://www.gyan.dev/ffmpeg/builds/ffmpeg-release-essentials.zip' -o $zipPath
if ($LASTEXITCODE -ne 0) { throw 'Не удалось загрузить FFmpeg. Проверьте подключение к интернету и повторите запуск.' }
Expand-Archive -LiteralPath $zipPath -DestinationPath $extractPath -Force
$binary = Get-ChildItem -LiteralPath $extractPath -Filter ffmpeg.exe -Recurse | Select-Object -First 1
if (!$binary) { throw 'FFmpeg не найден в архиве' }
Copy-Item -LiteralPath $binary.FullName -Destination (Join-Path $toolsPath 'ffmpeg.exe') -Force
$packagePath = Split-Path (Split-Path $binary.FullName)
foreach ($name in @('LICENSE','README.txt')) {
    $sourcePath = Join-Path $packagePath $name
    if (Test-Path -LiteralPath $sourcePath) { Copy-Item -LiteralPath $sourcePath -Destination (Join-Path $toolsPath ('FFmpeg-' + $name)) -Force }
}
Write-Host 'Готово. Можно запускать FrameSnap.exe'
