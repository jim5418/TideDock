param([string]$Output="TideDock.exe")
$ErrorActionPreference = "Stop"
Push-Location -LiteralPath $PSScriptRoot
try {
    $fx = Join-Path $env:SystemRoot 'Microsoft.NET\Framework64\v4.0.30319'
    $csc = Join-Path $fx 'csc.exe'
    $refs = @('/nologo','/optimize+','/platform:x64','/codepage:65001','/langversion:5',"/r:$fx\WPF\PresentationCore.dll","/r:$fx\WPF\PresentationFramework.dll","/r:$fx\WPF\WindowsBase.dll","/r:$fx\WPF\UIAutomationTypes.dll","/r:$fx\WPF\UIAutomationClient.dll",'/r:System.Xaml.dll')
    $builder = Join-Path $env:TEMP ("TideLogo-"+[Guid]::NewGuid().ToString('N')+".exe")
    & $csc @refs "/out:$builder" .\src\Logo.cs /define:LOGO
    if ($LASTEXITCODE) { throw "Logo compilation failed." }
    try {
        & $builder
        if ($LASTEXITCODE) { throw "Icon build failed." }
    } finally { Remove-Item -LiteralPath $builder -ErrorAction SilentlyContinue }
    $files = (Get-ChildItem -LiteralPath .\src -Filter '*.cs').FullName
    & $csc @refs /target:winexe /win32icon:src\TideDock.ico /win32manifest:src\TideDock.manifest /resource:src\MenuBar.xaml,MenuBar.xaml /resource:src\Panel.xaml,Panel.xaml /resource:src\StartupPrompt.xaml,StartupPrompt.xaml "/out:$Output" @files
    if ($LASTEXITCODE) { throw "Build failed." }
    Get-Item -LiteralPath $Output | Select-Object FullName,Length,LastWriteTime
} finally { Pop-Location }
