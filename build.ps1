# Build SP2 Spotlight.
param(
    [string]$GameDir = 'D:\steam\steamapps\common\SimplePlanes 2',
    [switch]$Install
)

$ErrorActionPreference = 'Stop'

$csc = Join-Path $env:TEMP 'roslyn\roslyn\tasks\net472\csc.exe'
if (-not (Test-Path $csc)) { throw "csc not found: $csc" }

$managed = Join-Path $GameDir 'SimplePlanes 2_Data\Managed'
$outDir = Join-Path $PSScriptRoot 'dist'
$outDll = Join-Path $outDir 'SP2Spotlight.dll'
New-Item -ItemType Directory -Force -Path $outDir | Out-Null

$refs = @()
$exclude = @('System.Windows.Forms.dll', 'System.Drawing.dll', 'System.Deployment.dll', 'Accessibility.dll')
$refs += Get-ChildItem (Join-Path $managed '*.dll') | Where-Object { $exclude -notcontains $_.Name } | ForEach-Object { $_.FullName }
$refs += (Join-Path $GameDir 'BepInEx\core\BepInEx.dll')
$refs += (Join-Path $GameDir 'BepInEx\core\0Harmony.dll')

$sources = Get-ChildItem (Join-Path $PSScriptRoot 'src\*.cs') | ForEach-Object { $_.FullName }

$rsp = Join-Path $env:TEMP 'sp2spot.rsp'
$lines = @('/nologo', '/target:library', '/langversion:latest', '/optimize+', '/nostdlib+', '/unsafe-')
$lines += ('/out:"{0}"' -f $outDll)
foreach ($s in $sources) { $lines += ('"{0}"' -f $s) }
foreach ($r in $refs) { $lines += ('/r:"{0}"' -f $r) }
Set-Content -Path $rsp -Value $lines -Encoding ASCII

& $csc "@$rsp"
if ($LASTEXITCODE -ne 0) { throw "compile failed ($LASTEXITCODE)" }
Write-Host "built: $outDll ($((Get-Item $outDll).Length) bytes)"

if ($Install) {
    $pluginDir = Join-Path $GameDir 'BepInEx\plugins'
    if (-not (Test-Path $pluginDir)) { throw "plugin dir missing: $pluginDir" }
    $dest = Join-Path $pluginDir 'SP2Spotlight.dll'
    Copy-Item $outDll $dest -Force
    Write-Host "installed: $dest"
}
