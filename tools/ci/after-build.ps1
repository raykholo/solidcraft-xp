# Lane A calls this after tools/ci/build.ps1 has produced out/.
param([string]$Out = ".lane/windows", [switch]$SkipSmoke, [switch]$Release, [switch]$Screenshots)
$ErrorActionPreference = "Stop"
function Checked([scriptblock]$Command) {
    & $Command
    if ($LASTEXITCODE -ne 0) { throw "Release check failed: $Command" }
}
Checked { python tools/test_mkiso.py }
Checked { python tools/mksetupart.py }
if (-not $SkipSmoke) {
    New-Item -ItemType Directory -Force shots | Out-Null
    Checked { python tests/NoNetworkTest.py "$Out/SolidCraftXP.exe" shots/no-network.log }
    Checked { python tools/ci/smoke.py "$Out/SolidCraftXP.exe" shots --lan }
}
if (-not $Release -and -not $Screenshots) { return }
# Inno Setup 5.6.1 is installed to C:/is5 by the workflow from the exact installer, checked by SHA-256
# (INNO_SHA256), so the version is fixed there; never substitute another compiler.
$iscc = "C:/is5/ISCC.exe"
if (-not (Test-Path $iscc)) { throw "Inno Setup 5.6.1 is required at C:/is5 (see the workflow's install step)" }
Checked { & $iscc /DAppVer=1.0 "/DSrc=$((Resolve-Path $Out).Path)" "/DOut=$((Resolve-Path $Out).Path)" setup/SolidCraftXP.iss }
Checked { python tools/ci/setuptest.py "$Out/SolidCraftXP-1.0-Setup.exe" shots }
if (-not $Release) { return }
$cd = "$Out/cd"
New-Item -ItemType Directory -Force "$cd/SAMPLES", "$cd/EXTRAS" | Out-Null
Copy-Item "$Out/SolidCraftXP-1.0-Setup.exe" "$cd/SETUP.EXE"
Copy-Item setup/AUTORUN.INF, setup/README.TXT $cd
Copy-Item samples/* "$cd/SAMPLES" -Recurse
Copy-Item "$Out/SolidCraftXP.exe" "$cd/EXTRAS/TOUR.EXE"
# TOUR.EXE uses the same Core assembly and /TOUR entry point.
Copy-Item "$Out/SolidCraft.Core.dll" "$cd/EXTRAS"
Copy-Item "$Out/SolidCraftXP.exe.config" "$cd/EXTRAS/TOUR.EXE.config"
Checked { python tools/mkiso.py $cd "$Out/SolidCraftXP-1.0.iso" }
Checked { 7z t "$Out/SolidCraftXP-1.0.iso" }
Checked { 7z l "$Out/SolidCraftXP-1.0.iso" }
if ((Get-Item "$Out/SolidCraftXP-1.0.iso").Length -gt 650MB) { throw "CD over 650 MB" }
$zip = "$Out/zip"
New-Item -ItemType Directory -Force $zip | Out-Null
Copy-Item "$Out/SolidCraftXP.exe", "$Out/SolidCraft.Core.dll", "$Out/SolidCraftXP.exe.config", setup/README.TXT $zip
Copy-Item LICENSE "$zip/LICENSE.TXT"
Copy-Item NOTICE "$zip/NOTICE.TXT"
Copy-Item samples "$zip/samples" -Recurse
Compress-Archive "$zip/*" "$Out/SolidCraftXP-1.0.zip" -Force
$names = "SolidCraftXP-1.0.zip", "SolidCraftXP-1.0-Setup.exe", "SolidCraftXP-1.0.iso"
$lines = foreach ($name in $names) {
    $hash = (Get-FileHash "$Out/$name" -Algorithm SHA256).Hash.ToLowerInvariant()
    "$hash  $name"
}
[IO.File]::WriteAllLines("$((Resolve-Path $Out).Path)/SHA256SUMS", $lines, [Text.Encoding]::ASCII)
