$localSdk = Join-Path $PSScriptRoot '..\.tools\dotnet'
if (Test-Path -LiteralPath (Join-Path $localSdk 'dotnet.exe')) {
    $env:DOTNET_ROOT = (Resolve-Path -LiteralPath $localSdk).Path
    $env:DOTNET_ROOT_X64 = $env:DOTNET_ROOT
    if (($env:Path -split ';')[0] -ne $env:DOTNET_ROOT) {
        $env:Path = "$env:DOTNET_ROOT;$env:Path"
    }
}
if (!(Get-Command dotnet -ErrorAction SilentlyContinue) -or
    !(dotnet --list-sdks | Select-String '^10\.0\.\d+ ')) {
    throw 'Install the .NET 10 x64 SDK or extract it into .tools\dotnet.'
}
