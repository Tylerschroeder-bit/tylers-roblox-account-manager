# Run from the extracted source folder with Windows PowerShell.
# Without -Test this only compiles the app. It never launches the manager.
[CmdletBinding()]
param([switch]$Test)
$ErrorActionPreference = 'Stop'
$lib = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$csc = Join-Path $lib 'csc.exe'
if (!(Test-Path -LiteralPath $csc)) { throw 'Microsoft .NET Framework compiler was not found.' }
$out = Join-Path $PSScriptRoot 'build'
[void][IO.Directory]::CreateDirectory($out)
$flags = @('/nologo','/noconfig','/nostdlib+','/optimize+','/platform:anycpu','/warn:4','/warnaserror+')
foreach ($file in @('mscorlib','System','System.Core','System.Windows.Forms','System.Drawing','System.Net.Http','System.Runtime.Serialization','System.Xml')) {
    $flags += "/reference:$lib\$file.dll"
}
$source = Join-Path $PSScriptRoot 'Manager.cs'
if ($Test) {
    $testApp = Join-Path $out 'Tests.exe'
    & $csc @flags '/target:exe' '/define:REVIEW_TESTS' "/out:$testApp" $source (Join-Path $PSScriptRoot 'Tests.cs')
    if ($LASTEXITCODE) { throw 'Test compilation failed.' }
    & $testApp --test
    if ($LASTEXITCODE) { throw 'Tests failed.' }
} else {
    $app = Join-Path $out "Tyler's Roblox Account Manager.exe"
    & $csc @flags '/target:winexe' "/out:$app" $source
    if ($LASTEXITCODE) { throw 'Compilation failed.' }
    Get-FileHash -LiteralPath $app -Algorithm SHA256 | Format-List
}
