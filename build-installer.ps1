$ErrorActionPreference = 'Stop'
& (Join-Path $PSScriptRoot 'build.ps1') -OutputDirectory (Join-Path $PSScriptRoot 'release\FrameSnap')
if ($LASTEXITCODE -ne 0) { throw 'Ошибка сборки программы' }
$innoCompiler = Join-Path $PSScriptRoot 'tools\inno\tools\ISCC.exe'
if (!(Test-Path -LiteralPath $innoCompiler)) { throw 'Не найден компилятор Inno Setup: tools\inno\tools\ISCC.exe' }
& $innoCompiler '/Qp' (Join-Path $PSScriptRoot 'installer.iss')
if ($LASTEXITCODE -ne 0) { throw 'Ошибка сборки установщика' }

$releaseVersion = (Get-Item (Join-Path $PSScriptRoot 'release\FrameSnap\FrameSnap.exe')).VersionInfo.ProductVersion
$setupName = 'FrameSnap-Setup-' + $releaseVersion + '.exe'
$setupPath = Join-Path $PSScriptRoot $setupName
$manifest = @{ version = $releaseVersion; url = 'https://raw.githubusercontent.com/GoDmitrii/FrameSnap/main/dist/' + $setupName; sha256 = (Get-FileHash -LiteralPath $setupPath -Algorithm SHA256).Hash.ToLowerInvariant() }
$manifestJson = $manifest | ConvertTo-Json
[IO.File]::WriteAllText((Join-Path $PSScriptRoot 'update.json'), $manifestJson, (New-Object Text.UTF8Encoding($false)))
