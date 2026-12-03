$ErrorActionPreference = 'Stop'
Set-Location (Join-Path $PSScriptRoot '../..')
python tools/vb2003check.py src
if ($LASTEXITCODE -ne 0) { throw 'VB 2003 check failed' }
New-Item -ItemType Directory -Force .lane/windows | Out-Null
$vbc = Join-Path $env:WINDIR 'Microsoft.NET/Framework/v4.0.30319/vbc.exe'
& $vbc '@src\Core\core.rsp'
if ($LASTEXITCODE -ne 0) { throw 'Core compilation failed' }
& $vbc '@src\App\app.rsp'
if ($LASTEXITCODE -ne 0) { throw 'App compilation failed' }
Copy-Item -Recurse -Force src/App/Gags/Sounds .lane/windows/Sounds
Copy-Item src/App/App.config .lane/windows/SolidCraftXP.exe.config
Copy-Item -Recurse -Force src/App/Art .lane/windows/Art
dotnet run --project tests/Core/SolidCraft.Core.Tests.vbproj -f net48
if ($LASTEXITCODE -ne 0) { throw 'Core tests failed' }
