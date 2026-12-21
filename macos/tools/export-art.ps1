$ErrorActionPreference = 'Stop'
$mac = Split-Path -Parent $PSScriptRoot
$repo = Split-Path -Parent $mac
$framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$compiler = Join-Path $framework 'csc.exe'
$scratch = Join-Path ([IO.Path]::GetTempPath()) ('taskquarium-art-' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $scratch | Out-Null
$exe = Join-Path $scratch 'ExportArt.exe'
$sources = @((Get-ChildItem -LiteralPath (Join-Path $repo 'src') -Filter '*.cs').FullName)
& $compiler /nologo /main:ExportArt /out:"$exe" /reference:System.Drawing.dll /reference:System.Windows.Forms.dll /reference:System.Web.Extensions.dll /reference:"$framework\WPF\UIAutomationClient.dll" /reference:"$framework\WPF\UIAutomationTypes.dll" /reference:"$framework\WPF\WindowsBase.dll" $sources (Join-Path $PSScriptRoot 'ExportArt.cs')
if ($LASTEXITCODE -ne 0) { throw 'Art exporter compilation failed.' }
& $exe (Join-Path $mac 'Sources\Taskquarium\Resources\Art')
if ($LASTEXITCODE -ne 0) { throw 'Art export failed.' }
