# Build and test the distribution without reading a Codex profile.
param([string]$Python = 'python', [string]$Tag = '')
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$plugin = Join-Path $root 'plugins\codex-pulse'
$version = (Get-Content -Raw -Encoding UTF8 "$plugin\plugin.json" | ConvertFrom-Json).version
if ($Tag -and $Tag -ne "v$version") { throw "Tag must match v$version" }
if ((Get-Content -Raw -Encoding UTF8 "$plugin\.codex-plugin\plugin.json" | ConvertFrom-Json).version -ne $version) {
    throw 'Plugin manifests have different versions'
}
$dist = Join-Path $root 'dist'
New-Item -ItemType Directory -Path $dist -Force | Out-Null
foreach ($suite in @('PreviewTests','LocaleTests','UpdateTests')) {
    $output = "$dist\$suite.exe"
    & "$plugin\Build.ps1" -Output $output -TestMain "CodexFloat.$suite" -TestSource "$plugin\tests\$suite.cs"
    & $output
    if ($LASTEXITCODE -ne 0) { throw "$suite failed" }
}
& $Python "$plugin\tests\run_feed_tests.py"
if ($LASTEXITCODE -ne 0) { throw 'Feed tests failed' }
& "$plugin\Build.ps1" -Output "$dist\CodexPulse.exe"
if ([Diagnostics.FileVersionInfo]::GetVersionInfo("$dist\CodexPulse.exe").FileVersion -ne "$version.0") {
    throw 'Executable version does not match the release'
}
& $Python "$PSScriptRoot\package.py"
if ($LASTEXITCODE -ne 0) { throw 'ZIP verification failed' }
