# Installs the period installer compiler, Inno Setup 5.6.1 (Unicode), to C:/is5 for after-build.ps1.
# The exact installer is pinned by SHA-256, so no other compiler can stand in. The download is retried because
# the hosted runners occasionally lose the connection.
param([string]$Sha256 = "27D49E9BC769E9D1B214C153011978DB90DC01C2ACD1DDCD9ED7B3FE3B96B538")
$ErrorActionPreference = "Stop"
$ProgressPreference = "SilentlyContinue"
$url = "https://files.jrsoftware.org/is/5/innosetup-5.6.1-unicode.exe"
New-Item -ItemType Directory -Force .lane | Out-Null
$ok = $false
$lastError = ""
for ($attempt = 1; $attempt -le 5 -and -not $ok; $attempt++) {
    try {
        Invoke-WebRequest $url -OutFile .lane/is5.exe
        if ((Test-Path .lane/is5.exe) -and ((Get-FileHash .lane/is5.exe -Algorithm SHA256).Hash -eq $Sha256)) {
            $ok = $true
        } else {
            $lastError = "file missing or checksum mismatch"
            Write-Host "Inno Setup download attempt $attempt failed: $lastError"
        }
    } catch {
        $lastError = $_.Exception.Message
        Write-Host "Inno Setup download attempt $attempt failed: $lastError"
    }
    if (-not $ok -and $attempt -lt 5) { Start-Sleep -Seconds (10 * $attempt) }
}
if (-not $ok) { throw "Inno Setup download failed after 5 attempts: $lastError" }
$installer = Start-Process .lane/is5.exe -ArgumentList "/VERYSILENT", "/SUPPRESSMSGBOXES", "/NORESTART", "/DIR=C:\is5" -Wait -PassThru
if ($installer.ExitCode -ne 0) { throw "Inno Setup installation failed: $($installer.ExitCode)" }
if (!(Test-Path C:/is5/ISCC.exe)) { throw "Inno Setup compiler was not installed" }
if ($env:GITHUB_PATH) { "C:/is5" | Out-File -FilePath $env:GITHUB_PATH -Append }
