$ErrorActionPreference = 'Stop'
& (Join-Path $PSScriptRoot 'build.ps1')
$out = Join-Path $PSScriptRoot 'dist'
$stage = Join-Path $out 'OrbitLayout-1.5.6-beta.1'
New-Item -ItemType Directory -Force -Path $stage | Out-Null
Copy-Item -LiteralPath (Join-Path $out 'OrbitLayout.exe') -Destination $stage -Force
foreach ($name in @('LICENSE','README.md','README.ru.md','README.ro.md','CHANGELOG.md','Chrome-test.html','OrbitLayout.ico')) {
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot $name) -Destination $stage -Force
}
$archive = Join-Path $out 'OrbitLayout-1.5.6-beta.1-windows.zip'
Compress-Archive -Path (Join-Path $stage '*') -DestinationPath $archive -Force
$hash = (Get-FileHash -LiteralPath $archive -Algorithm SHA256).Hash.ToLowerInvariant()
Set-Content -LiteralPath ($archive + '.sha256') -Value ($hash + '  ' + [IO.Path]::GetFileName($archive)) -Encoding ASCII
Write-Output $archive
