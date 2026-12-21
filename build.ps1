param([string]$Cache = (Join-Path $PSScriptRoot '.deps'))
$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    New-Item -ItemType Directory -Force -Path $Cache, 'app', 'dist' | Out-Null
    function Get-VerifiedDependency($Name, $Url, $Expected) {
        $path = Join-Path $Cache $Name
        if (!(Test-Path -LiteralPath $path)) {
            Invoke-WebRequest -UseBasicParsing -Uri $Url -OutFile $path
        }
        if ((Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash -ne $Expected) {
            throw "SHA256 mismatch for $Name"
        }
    }
    Get-VerifiedDependency 'w.zip' 'https://api.nuget.org/v3-flatcontainer/microsoft.web.webview2/1.0.2903.40/microsoft.web.webview2.1.0.2903.40.nupkg' 'EF128016DD1E51C59178C827ED5B8AA3322C57AFA8675D930F8109505542AD74'
    Get-VerifiedDependency 'runtime.cab' 'https://msedge.sf.dl.delivery.mp.microsoft.com/filestreamingservice/files/3fb7ef11-40f5-4dbd-b8c9-59180e05f5e4/Microsoft.WebView2.FixedVersionRuntime.159.0.4402.70.x64.cab' '59237E92E5E739212EE8C319D4FE6EF589BE83EBF6B488DBAAD7F0C9D58140EB'
    Expand-Archive -LiteralPath "$Cache\w.zip" -DestinationPath 'app\sdk' -Force
    Copy-Item app/sdk/lib/net462/*Core.dll,app/sdk/lib/net462/*Wpf.dll,app/sdk/build/native/x64/WebView2Loader.dll,app/sdk/LICENSE.txt,app/sdk/NOTICE.txt app -Force
    & "$PSScriptRoot\compile.ps1"
    if ($LASTEXITCODE -ne 0) { throw 'Application build failed' }
    $f="$env:windir\Microsoft.NET\Framework64\v4.0.30319"
& "$f\csc.exe" /nologo /target:winexe /win32icon:src\mark.ico /platform:x64 /codepage:65001 '/out:dist\Арбитраж.exe' '/resource:app\Дело.exe,Арбитраж.exe' "/resource:$Cache\runtime.cab,runtime.cab" /resource:app\Microsoft.Web.WebView2.Core.dll /resource:app\Microsoft.Web.WebView2.Wpf.dll /resource:app\WebView2Loader.dll /resource:app\LICENSE.txt /resource:app\NOTICE.txt Portable.cs
    if ($LASTEXITCODE -ne 0) { throw 'Portable build failed' }
    Get-Item 'dist\Арбитраж.exe'
} finally { Pop-Location }
