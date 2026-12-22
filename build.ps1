# Build WINTER Mouse setup from source + bundled cursor files.
# Output: dist\WINTER-Mouse-Setup.exe (+ .sha256.txt). Needs only the .NET Framework 4.x compiler.
$ErrorActionPreference = "Stop"
$root = $PSScriptRoot
$cscCandidates = @(
  (Join-Path $env:WINDIR "Microsoft.NET\Framework64\v4.0.30319\csc.exe"),
  (Join-Path $env:WINDIR "Microsoft.NET\Framework\v4.0.30319\csc.exe")
)
$csc = $cscCandidates | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
if (-not $csc) { throw "csc.exe from .NET Framework 4.x not found." }

$srcFile = Join-Path $root "src\MouseSetup.cs"
$icon = Join-Path $root "assets\mouse.ico"
$cursorDir = Join-Path $root "cursors"
$dist = Join-Path $root "dist"
New-Item -ItemType Directory -Path $dist -Force | Out-Null
$out = Join-Path $dist "WINTER-Mouse-Setup.exe"

function Get-ResourceName([string]$name) {
  $sb = New-Object System.Text.StringBuilder
  [void]$sb.Append("cursor_")
  foreach ($ch in $name.ToCharArray()) {
    if ([char]::IsLetterOrDigit($ch)) { [void]$sb.Append([char]::ToLowerInvariant($ch)) }
    elseif ($ch -eq '.') { [void]$sb.Append('.') }
    else { [void]$sb.Append('_') }
  }
  return $sb.ToString()
}

$cscArgs = @(
  "/nologo",
  "/target:winexe",
  "/optimize+",
  "/warn:4",
  "/codepage:65001",
  "/platform:anycpu",
  "/out:$out",
  "/win32icon:$icon",
  "/r:System.dll",
  "/r:System.Drawing.dll",
  "/r:System.Windows.Forms.dll"
)

$files = Get-ChildItem -LiteralPath $cursorDir -Filter "*.ani" -File | Sort-Object Name
if ($files.Count -ne 6) { throw ("expected 6 cursor files, found " + $files.Count) }
foreach ($f in $files) {
  $cscArgs += ("/resource:{0},{1}" -f $f.FullName, (Get-ResourceName $f.Name))
}
$cscArgs += $srcFile

& $csc @cscArgs
if ($LASTEXITCODE -ne 0) { throw "csc failed with exit code $LASTEXITCODE" }

$hash = (Get-FileHash -LiteralPath $out -Algorithm SHA256).Hash.ToLowerInvariant()
$sumFile = Join-Path $dist "WINTER-Mouse-Setup.exe.sha256.txt"
Set-Content -LiteralPath $sumFile -Value ($hash + "  WINTER-Mouse-Setup.exe") -Encoding ASCII
$sizeMb = [math]::Round((Get-Item -LiteralPath $out).Length / 1MB, 2)
Write-Host ("built {0} ({1} MB)" -f $out, $sizeMb)
Write-Host ("sha256 {0}" -f $hash)
