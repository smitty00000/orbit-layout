param([switch]$Clipboard)
$ErrorActionPreference = 'Stop'
& (Join-Path $PSScriptRoot 'build.ps1')
$out = Join-Path $PSScriptRoot 'dist'
$process = Start-Process -FilePath (Join-Path $out 'OrbitLayout.exe') -ArgumentList '--self-test' -WindowStyle Hidden -Wait -PassThru
if ($process.ExitCode -ne 0) { throw 'Layout self-test failed.' }
Get-Content -LiteralPath (Join-Path $out 'self-test.txt')
if ($Clipboard) {
    Write-Warning 'Clipboard stress test: use only in a disposable test session. Clipboard history may be affected.'
    $framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
    if (-not (Test-Path -LiteralPath (Join-Path $framework 'csc.exe'))) { $framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319' }
    & (Join-Path $framework 'csc.exe') /nologo /target:winexe /main:ClipboardRegression ('/out:' + (Join-Path $out 'ClipboardRegression.exe')) /reference:System.Windows.Forms.dll /reference:System.Drawing.dll /reference:Microsoft.CSharp.dll /reference:System.Web.Extensions.dll /reference:System.IO.Compression.dll ('/reference:' + (Join-Path $framework 'WPF\UIAutomationClient.dll')) ('/reference:' + (Join-Path $framework 'WPF\UIAutomationTypes.dll')) (Join-Path $PSScriptRoot 'OrbitLayout.cs') (Join-Path $PSScriptRoot 'NativeClipboard.cs') (Join-Path $PSScriptRoot 'Updates.cs') (Join-Path $PSScriptRoot 'Recovery.cs') (Join-Path $PSScriptRoot 'ClipboardRegression.cs')
    if ($LASTEXITCODE -ne 0) { throw 'Clipboard test compilation failed.' }
    $process = Start-Process -FilePath (Join-Path $out 'ClipboardRegression.exe') -WindowStyle Hidden -Wait -PassThru
    Get-Content -LiteralPath (Join-Path $out 'clipboard-regression.txt')
    if ($process.ExitCode -ne 0) { throw 'Clipboard regression test failed.' }
}
