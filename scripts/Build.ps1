$ErrorActionPreference = 'Stop'
. "$PSScriptRoot\Use-DotNet.ps1"
Push-Location (Split-Path $PSScriptRoot)
try {
    dotnet run --project tests -c Release
    if ($LASTEXITCODE) { throw 'Checks failed' }
    dotnet publish src/DesktopParallax.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=false -p:DebugType=None -o artifacts/release
    if ($LASTEXITCODE) { throw 'Publish failed' }
    Get-FileHash artifacts/release/DesktopParallax.exe
}
finally { Pop-Location }
