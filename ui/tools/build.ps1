$ErrorActionPreference = 'Stop'
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
$root = Split-Path -Parent $here
$csc = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path -LiteralPath $csc)) { throw 'csc.exe not found' }
$out = Join-Path $root 'build\TabBalanceUI.exe'
New-Item -ItemType Directory -Force -Path (Join-Path $root 'build') | Out-Null

$src = @(Get-ChildItem -LiteralPath (Join-Path $root 'src') -Filter *.cs | ForEach-Object { $_.FullName })
$modDir = 'F:\dpsk\projects\tab-balance-mod'
$dll = Join-Path $modDir 'build\TABBalanceMod.dll'
$cfg = Join-Path $modDir 'build\TABBalance.cfg'
foreach ($f in @($dll, $cfg)) { if (-not (Test-Path -LiteralPath $f)) { throw ('missing ' + $f) } }

# Official presets: embed whatever the mod package currently ships, so the UI
# never invents its own numbers. Re-run the build after the mod regenerates.
$presetFiles = @(Get-ChildItem -LiteralPath (Join-Path $modDir 'dist') -Recurse -File |
    Where-Object { $_.Name -like 'TABBalance.cfg*' -and $_.Name -ne 'TABBalance.cfg' } | Sort-Object Name)
if ($presetFiles.Count -lt 1) { throw 'no preset files found under dist' }
$presetArgs = @()
for ($i = 0; $i -lt $presetFiles.Count; $i++) {
    $presetArgs += ('/resource:' + $presetFiles[$i].FullName + ',preset' + ($i + 1) + '.cfg')
    Write-Host ('preset: ' + $presetFiles[$i].Name + '  -> preset' + ($i + 1) + '.cfg')
}

$cscArgs = @(
  '/nologo','/target:winexe','/optimize+','/platform:anycpu','/codepage:65001',
  ('/out:' + $out),
  ('/win32icon:' + (Join-Path $root 'assets\app.ico')),
  '/r:System.dll','/r:System.Core.dll','/r:System.Drawing.dll','/r:System.Windows.Forms.dll',
  ('/resource:' + $dll + ',TABBalanceMod.dll'),
  ('/resource:' + $cfg + ',TABBalance.cfg')
) + $presetArgs + $src

& $csc $cscArgs
if ($LASTEXITCODE -ne 0) { throw ('build failed ' + $LASTEXITCODE) }
Get-Item -LiteralPath $out | Select-Object Name,Length,LastWriteTime | Format-List
