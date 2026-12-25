$ErrorActionPreference = "Stop"
Push-Location -LiteralPath (Split-Path $PSScriptRoot -Parent)
try {
    $fx = Join-Path $env:SystemRoot 'Microsoft.NET\Framework64\v4.0.30319'
    $csc = Join-Path $fx 'csc.exe'
    $output = Join-Path $env:TEMP ("TideMenuDemo-" + [guid]::NewGuid().ToString("N") + ".exe")
    $files = (Get-ChildItem -LiteralPath .\src -Filter '*.cs').FullName
    & $csc /nologo /codepage:65001 /platform:x64 /langversion:5 /r:System.Xaml.dll "/r:$fx\WPF\PresentationCore.dll" "/r:$fx\WPF\PresentationFramework.dll" "/r:$fx\WPF\WindowsBase.dll" "/r:$fx\WPF\UIAutomationTypes.dll" "/r:$fx\WPF\UIAutomationClient.dll" /win32manifest:src\TideDock.manifest /resource:src\MenuBar.xaml,MenuBar.xaml /resource:src\Panel.xaml,Panel.xaml /resource:src\StartupPrompt.xaml,StartupPrompt.xaml /main:TideDock.MenuDemo "/out:$output" @files .\tests\MenuDemo.cs
    if ($LASTEXITCODE) { throw "Compile failed" }
    & $output (Join-Path $PWD "docs\MenuBar.png")
    if ($LASTEXITCODE) { throw "Menu demo failed" }
} finally {
    if (Test-Path -LiteralPath $output) { Remove-Item -LiteralPath $output }
    Pop-Location
}
