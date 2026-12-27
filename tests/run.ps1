$ErrorActionPreference = "Stop"
Push-Location -LiteralPath (Split-Path $PSScriptRoot -Parent)
try {
    $fx = Join-Path $env:SystemRoot 'Microsoft.NET\Framework64\v4.0.30319'
    $csc = Join-Path $fx 'csc.exe'
    $output = Join-Path $env:TEMP ("TideTest-" + [guid]::NewGuid().ToString("N") + ".exe")
    $files = (Get-ChildItem -LiteralPath .\src -Filter '*.cs').FullName
    & $csc /nologo /codepage:65001 /platform:x64 /langversion:5 /r:System.Xaml.dll "/r:$fx\WPF\PresentationCore.dll" "/r:$fx\WPF\PresentationFramework.dll" "/r:$fx\WPF\WindowsBase.dll" "/r:$fx\WPF\UIAutomationTypes.dll" "/r:$fx\WPF\UIAutomationClient.dll" /win32manifest:src\TideDock.manifest /resource:src\MenuBar.xaml,MenuBar.xaml /resource:src\Panel.xaml,Panel.xaml /resource:src\StartupPrompt.xaml,StartupPrompt.xaml /main:TideDock.DockWindow "/out:$output" @files .\tests\Interaction.cs .\tests\Fullscreen.cs .\tests\MenuVisibility.cs .\tests\WindowOrder.cs .\tests\WindowPeek.cs .\tests\SectionOrder.cs .\tests\Styles.cs .\tests\ActiveMarker.cs .\tests\Gallery.cs .\tests\MenuStatus.cs .\tests\SurfaceColors.cs .\tests\ColorPanel.cs .\tests\MenuBar.cs .\tests\Personalization.cs .\tests\SettingsEntry.cs .\tests\ThemeSwitch.cs .\tests\MenuSignalBounds.cs
    if ($LASTEXITCODE) { throw "Compile failed" }
    & $output
    if ($LASTEXITCODE) { throw "Interaction tests failed" }
} finally {
    if (Test-Path -LiteralPath $output) { Remove-Item -LiteralPath $output }
    Pop-Location
}
