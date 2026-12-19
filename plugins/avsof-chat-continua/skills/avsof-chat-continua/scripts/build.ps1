$ErrorActionPreference = 'Stop'
$fx = Join-Path $env:WINDIR 'Microsoft.NET/Framework64/v4.0.30319'
$dest = Join-Path $PSScriptRoot 'AvsofChat.exe'
$wpf = Join-Path $fx 'WPF'
$refs = @('WindowsBase','PresentationCore','PresentationFramework','UIAutomationClient','UIAutomationTypes') | ForEach-Object { "/reference:$wpf\$_.dll" }
$source = Join-Path $PSScriptRoot 'Progress.cs'
& "$fx\csc.exe" /nologo /target:winexe /platform:x64 /optimize+ /codepage:65001 "/out:$dest" @refs /reference:System.Xaml.dll /reference:System.Web.Extensions.dll $source
if ($LASTEXITCODE -ne 0) { throw 'Build failed' }
Get-FileHash -LiteralPath $dest -Algorithm SHA256
