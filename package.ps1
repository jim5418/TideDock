# Build a portable archive in dist without replacing a running TideDock.exe.
$ErrorActionPreference = 'Stop'
$dist = Join-Path $PSScriptRoot 'dist'
$work = Join-Path $dist ('package-' + [Guid]::NewGuid().ToString('N'))
$null = New-Item -ItemType Directory -Path $work -Force
$exe = Join-Path $work 'TideDock.exe'
$files = @('TideDock.exe','Restore-Taskbar.cmd','使用说明.md','User-Guide.md')
try {
    & (Join-Path $PSScriptRoot 'build.ps1') -Output $exe | Out-Null
    $ver = (Get-Item -LiteralPath $exe).VersionInfo
    $label = '{0}.{1}' -f $ver.FileMajorPart, $ver.FileMinorPart
    if ($ver.FileBuildPart -gt 0) { $label += '.' + $ver.FileBuildPart }
    $zip = Join-Path $dist ("TideDock-$label-Windows-x64.zip")
    foreach ($file in ($files | Select-Object -Skip 1)) {
        Copy-Item -LiteralPath (Join-Path $PSScriptRoot $file) -Destination $work
    }
    $paths = $files | ForEach-Object { Join-Path $work $_ }
    Compress-Archive -LiteralPath $paths -DestinationPath $zip -CompressionLevel Optimal -Force
    $sha = (Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash.ToLowerInvariant()
    $sha + '  ' + [IO.Path]::GetFileName($zip) | Set-Content -LiteralPath ($zip + '.sha256') -Encoding ascii
    Get-Item -LiteralPath $zip,($zip + '.sha256')
} finally {
    foreach ($file in $files) {
        $path = Join-Path $work $file
        if (Test-Path -LiteralPath $path -PathType Leaf) { Remove-Item -LiteralPath $path }
    }
    if (!(Get-ChildItem -LiteralPath $work -Force)) { Remove-Item -LiteralPath $work }
}
