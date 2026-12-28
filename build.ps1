param([string]$OutDir = (Join-Path $PSScriptRoot 'dist'))
$ErrorActionPreference = 'Stop'
$framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
if (-not (Test-Path -LiteralPath (Join-Path $framework 'csc.exe'))) {
    $framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319'
}
$compiler = Join-Path $framework 'csc.exe'
New-Item -ItemType Directory -Force -Path $OutDir | Out-Null
$arguments = @(
    '/nologo', '/target:winexe', '/platform:anycpu', '/optimize+',
    ('/out:' + (Join-Path $OutDir 'OrbitLayout.exe')),
    '/reference:System.Windows.Forms.dll', '/reference:System.Drawing.dll',
    ('/reference:' + (Join-Path $framework 'WPF\WindowsBase.dll')), '/reference:Microsoft.CSharp.dll' , '/reference:System.Web.Extensions.dll', '/reference:System.IO.Compression.dll',
    ('/reference:' + (Join-Path $framework 'WPF\UIAutomationClient.dll')),
    ('/reference:' + (Join-Path $framework 'WPF\UIAutomationTypes.dll')),
    (Join-Path $PSScriptRoot 'OrbitLayout.cs'),
    (Join-Path $PSScriptRoot 'DirectText.cs'),
    ('/win32icon:' + (Join-Path $PSScriptRoot 'OrbitLayout.ico')),
    (Join-Path $PSScriptRoot 'Recovery.cs'),
    (Join-Path $PSScriptRoot 'Updates.cs')
)
& $compiler @arguments
if ($LASTEXITCODE -ne 0) { throw 'Compilation failed.' }
Write-Output ('Built ' + (Join-Path $OutDir 'OrbitLayout.exe'))
