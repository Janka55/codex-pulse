param([string]$Output = (Join-Path $PSScriptRoot 'CodexLyrics.exe'), [string]$TestMain, [string]$TestSource)
$ErrorActionPreference = 'Stop'
$fx = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$refs = @('System.dll','System.Core.dll','System.Drawing.dll','System.Web.Extensions.dll','System.Xaml.dll','System.Windows.Forms.dll',
          'WPF\PresentationCore.dll','WPF\PresentationFramework.dll','WPF\WindowsBase.dll')
$params = @('/nologo','/codepage:65001','/platform:x64','/optimize+','/langversion:5',"/out:$Output",
            "/win32icon:$PSScriptRoot\assets\Lyric.ico")
if ($TestMain) { $params+=@('/target:exe',"/main:$TestMain",$TestSource) }
else { $params += '/target:winexe' }
foreach ($ref in $refs) { $params+="/reference:$(Join-Path $fx $ref)" }
$params += (Get-ChildItem -LiteralPath (Join-Path $PSScriptRoot 'src') -Filter '*.cs').FullName
& (Join-Path $fx 'csc.exe') $params
if ($LASTEXITCODE -ne 0) { throw "Compilation failed" }
