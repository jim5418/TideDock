# Optional documentation preview. Requires a local ffmpeg on PATH.
$ErrorActionPreference = 'Stop'
Push-Location -LiteralPath (Split-Path $PSScriptRoot -Parent)
$dir = Join-Path $env:TEMP ('TideDock-Demo-' + [guid]::NewGuid().ToString('N'))
$null = New-Item -ItemType Directory -Path $dir
try {
    $fx = Join-Path $env:SystemRoot 'Microsoft.NET\Framework64\v4.0.30319'
    $csc = Join-Path $fx 'csc.exe'
    $out = Join-Path $dir 'render.exe'
    $files = (Get-ChildItem -LiteralPath .\src -Filter '*.cs').FullName
    & $csc /nologo /codepage:65001 /platform:x64 /langversion:5 /r:System.Xaml.dll "/r:$fx\WPF\PresentationCore.dll" "/r:$fx\WPF\PresentationFramework.dll" "/r:$fx\WPF\WindowsBase.dll" "/r:$fx\WPF\UIAutomationClient.dll" "/r:$fx\WPF\UIAutomationTypes.dll" /win32manifest:src\TideDock.manifest /resource:src\MenuBar.xaml,MenuBar.xaml /resource:src\Panel.xaml,Panel.xaml /resource:src\StartupPrompt.xaml,StartupPrompt.xaml /main:TideDock.Demo "/out:$out" @files .\tests\Demo.cs
    if ($LASTEXITCODE) { throw 'Demo compilation failed.' }
    & $out $dir
    if ($LASTEXITCODE) { throw 'Demo rendering failed.' }
    $null = New-Item -ItemType Directory -Path .\docs -Force
    Copy-Item -LiteralPath (Join-Path $dir '069.png') -Destination .\docs\Dock.png -Force
    & ffmpeg -v error -y -framerate 30 -i "$dir\%03d.png" -filter_complex '[0:v]split[a][b];[a]palettegen=max_colors=256:stats_mode=diff[p];[b][p]paletteuse=dither=bayer:bayer_scale=4:diff_mode=rectangle' -loop 0 .\docs\TideDock.gif
    if ($LASTEXITCODE) { throw 'GIF encoding failed.' }
} finally {
    Get-ChildItem -LiteralPath $dir -File | Where-Object { $_.Name -match '^(\d{3}\.png|render\.exe)$' } | Remove-Item
    if (!(Get-ChildItem -LiteralPath $dir -Force)) { Remove-Item -LiteralPath $dir }
    Pop-Location
}
