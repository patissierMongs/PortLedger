$ErrorActionPreference = 'Stop'
Set-Location -LiteralPath $PSScriptRoot
& .\build.cmd test
if ($LASTEXITCODE -ne 0) { throw 'Build or test failed' }
$files = @('out\PortLedger.exe','out\example.html','README.md','example.csv')
$dir = New-Item -Path .\dist -ItemType Directory -Force
$zip = Join-Path $dir.FullName 'PortLedger-Windows.zip'
Compress-Archive -LiteralPath $files -DestinationPath $zip -Force
Add-Type -AssemblyName System.IO.Compression.FileSystem
$archive = [System.IO.Compression.ZipFile]::Open($zip, [System.IO.Compression.ZipArchiveMode]::Update)
try {
    foreach ($name in 'start','review','report') {
        $entry = "docs/images/$name.png"
        $path = Join-Path $PSScriptRoot $entry
        [void][System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive, $path, $entry)
    }
} finally {
    $archive.Dispose()
}
$hash = (Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash.ToLowerInvariant()
Set-Content -LiteralPath "$zip.sha256" -Value "$hash  PortLedger-Windows.zip" -Encoding Ascii
