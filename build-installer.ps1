$ErrorActionPreference = 'Stop'
& (Join-Path $PSScriptRoot 'build.ps1') -OutputDirectory (Join-Path $PSScriptRoot 'release\FrameSnap')
if ($LASTEXITCODE -ne 0) { throw 'Ошибка сборки программы' }
$innoCompiler = Join-Path $PSScriptRoot 'tools\inno\tools\ISCC.exe'
if (!(Test-Path -LiteralPath $innoCompiler)) { throw 'Не найден компилятор Inno Setup: tools\inno\tools\ISCC.exe' }
& $innoCompiler '/Qp' (Join-Path $PSScriptRoot 'installer.iss')
if ($LASTEXITCODE -ne 0) { throw 'Ошибка сборки установщика' }
