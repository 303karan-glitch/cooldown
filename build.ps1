# Builds Cooldown.exe with the C# compiler that ships with Windows (.NET Framework 4).
# Nothing is downloaded. Output: .\Release\Cooldown.exe and preview pictures in .\docs
#   powershell -ExecutionPolicy Bypass -File build.ps1

$ErrorActionPreference = 'Stop'
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
$csc  = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$src  = Join-Path $here 'src\Cooldown.cs'
$out  = Join-Path $here 'Release'
New-Item -ItemType Directory -Force $out | Out-Null

$refs  = '/r:System.dll', '/r:System.Drawing.dll', '/r:System.Windows.Forms.dll'
$fonts = Get-ChildItem (Join-Path $here 'src\Fonts') -Filter *.ttf | ForEach-Object { "/resource:$($_.FullName),$($_.Name)" }
$common = @('/nologo', '/target:winexe', '/optimize+', '/platform:anycpu') + $refs + $fonts

# 1) a first build, only to draw the icon
$tmp = Join-Path $env:TEMP 'Cooldown-icon.exe'
& $csc @common "/out:$tmp" $src
if ($LASTEXITCODE) { throw 'build failed' }
$ico = Join-Path $here 'src\Cooldown.ico'
& $tmp --make-icon $ico | Out-Null
Start-Sleep -Milliseconds 300
Remove-Item $tmp -ErrorAction SilentlyContinue

# 2) the real build, with the icon
& $csc @common "/win32icon:$ico" "/out:$(Join-Path $out 'Cooldown.exe')" $src
if ($LASTEXITCODE) { throw 'build failed' }

# 3) pictures for the README
& (Join-Path $out 'Cooldown.exe') --preview (Join-Path $here 'docs') | Out-Null
Start-Sleep -Milliseconds 300

Copy-Item (Join-Path $here 'LICENSE.txt') $out -Force -ErrorAction SilentlyContinue
"Built: $(Join-Path $out 'Cooldown.exe')  ($([math]::Round((Get-Item (Join-Path $out 'Cooldown.exe')).Length / 1KB)) KB)"
