# Use -Mode Image for just the screenshot. Effects requires ffmpeg on PATH.
param([ValidateSet('Both','Image','Effects')][string]$Mode='Both')
$ErrorActionPreference = 'Stop'
Push-Location -LiteralPath (Split-Path $PSScriptRoot -Parent)
$dir = Join-Path $env:TEMP ('TideMenuDemo-' + [guid]::NewGuid().ToString('N'))
try {
    $null = New-Item -ItemType Directory -Path $dir
    $null = New-Item -ItemType Directory -Path .\docs -Force
    $fx = Join-Path $env:SystemRoot 'Microsoft.NET\Framework64\v4.0.30319'
    $csc = Join-Path $fx 'csc.exe'
    $output = Join-Path $dir 'render.exe'
    $files = (Get-ChildItem -LiteralPath .\src -Filter '*.cs').FullName
    foreach ($name in @('MenuDemo','MenuEffectsDemo')) {
        $animated = $name -eq 'MenuEffectsDemo'
        if (($animated -and $Mode -eq 'Image') -or (!$animated -and $Mode -eq 'Effects')) { continue }
        & $csc /nologo /codepage:65001 /platform:x64 /langversion:5 /r:System.Xaml.dll "/r:$fx\WPF\PresentationCore.dll" "/r:$fx\WPF\PresentationFramework.dll" "/r:$fx\WPF\WindowsBase.dll" "/r:$fx\WPF\UIAutomationTypes.dll" "/r:$fx\WPF\UIAutomationClient.dll" /win32manifest:src\TideDock.manifest /resource:src\MenuBar.xaml,MenuBar.xaml /resource:src\Panel.xaml,Panel.xaml /resource:src\StartupPrompt.xaml,StartupPrompt.xaml "/main:TideDock.$name" "/out:$output" @files ".\tests\$name.cs"
        if ($LASTEXITCODE) { throw "$name compilation failed" }
        if (!$animated) {
            & $output (Join-Path $PWD "docs\MenuBar.png")
            if ($LASTEXITCODE) { throw "Menu demo failed" }
            continue
        }
        & $output $dir
        if ($LASTEXITCODE) { throw "Effects demo failed" }
        & ffmpeg -v error -y -framerate 30 -i "$dir\%03d.png" -filter_complex '[0:v]split[a][b];[a]palettegen=max_colors=256:stats_mode=full[p];[b][p]paletteuse=dither=bayer:bayer_scale=4:diff_mode=rectangle' -loop 0 .\docs\MenuEffects.gif
        if ($LASTEXITCODE) { throw "GIF encoding failed" }
    }
} finally {
    if (Test-Path -LiteralPath $dir) {
        Get-ChildItem -LiteralPath $dir -File | Where-Object { $_.Name -match '^(\d{3}\.png|render\.exe)$' } | Remove-Item
        if (!(Get-ChildItem -LiteralPath $dir -Force)) { Remove-Item -LiteralPath $dir }
    }
    Pop-Location
}
