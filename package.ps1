$ErrorActionPreference = 'Stop'
Set-Location -LiteralPath $PSScriptRoot
& .\build.cmd test
if ($LASTEXITCODE -ne 0) { throw 'Build or test failed' }
$files = @('out\PortLedger.exe','out\example.html','README.md','example.csv')
$dir = New-Item -Path .\dist -ItemType Directory -Force
$zip = Join-Path $dir.FullName 'PortLedger-Windows.zip'
Compress-Archive -LiteralPath $files -DestinationPath $zip -Force
$hash = (Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash.ToLowerInvariant()
Set-Content -LiteralPath "$zip.sha256" -Value "$hash  PortLedger-Windows.zip" -Encoding Ascii
