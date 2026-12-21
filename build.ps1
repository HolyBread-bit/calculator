$ErrorActionPreference = 'Stop'
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (!(Test-Path -LiteralPath $compiler)) {
    $compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe'
}
$output = Join-Path $PSScriptRoot 'Calculator.exe'
$source = Join-Path $PSScriptRoot 'Calculator.cs'
& $compiler /nologo /target:winexe /optimize+ /codepage:65001 "/out:$output" /reference:System.Drawing.dll /reference:System.Windows.Forms.dll "$source"
if ($LASTEXITCODE -ne 0) { throw "Compilation failed ($LASTEXITCODE)." }
