param(
    [Parameter(Mandatory=$true)][string]$PawnIO,
    [switch]$Offline
)
$ErrorActionPreference = 'Stop'
$driver = (Resolve-Path -LiteralPath $PawnIO).Path
$expected = '1F519A22E47187F70A1379A48CA604981C4FCF694F4E65B734AAA74A9FBA3032'
if ((Get-FileHash -LiteralPath $driver -Algorithm SHA256).Hash -ne $expected) { throw 'Expected the official PawnIO Setup 2.2.0.' }
function Run-Dotnet {
    & dotnet @args
    if ($LASTEXITCODE -ne 0) { throw "dotnet failed: $args" }
}
Push-Location $PSScriptRoot
try {
    $version = ([xml](Get-Content -Raw src/MI50FanControl/MI50FanControl.csproj)).Project.PropertyGroup.Version
    $payload = Join-Path $PSScriptRoot "Releases/v$version-PawnIO"
    $output = Join-Path $PSScriptRoot 'artifacts'
    New-Item -ItemType Directory -Force $payload,$output | Out-Null
    $restore = @('-p:NuGetAudit=false')
    if ($Offline) {
        $empty = Join-Path $output 'empty-feed'
        New-Item -ItemType Directory -Force $empty | Out-Null
        $restore += "-p:RestoreSources=$empty"
    }
    $flags = @('-c','Release','-r','win-x64','--self-contained','true','-p:PublishSingleFile=true','-p:EnableCompressionInSingleFile=true','-p:IncludeNativeLibrariesForSelfExtract=true','-p:DebugType=None')
    Run-Dotnet run --project tests/FanIsolation -c Release @restore
    Run-Dotnet publish src/MI50FanControl @flags @restore -o $payload
    Copy-Item -LiteralPath $driver -Destination "$payload/PawnIO_setup.exe" -Force
    Copy-Item docs/TEST-VI.txt $payload -Force
    & tar.exe -a -cf "$payload/LHM-Source.zip" --exclude=bin --exclude=obj -C src/Vendor/LHM096 .
    if ($LASTEXITCODE -ne 0) { throw 'Could not archive LHM source.' }
    $app = Join-Path $payload 'MI50FanControl.exe'
    Run-Dotnet run --project tests/SetupChecks -c Release @restore -- $app
    Run-Dotnet publish src/MI50FanControl.Installer @flags @restore -o $output
    $installer = Join-Path $output "MI50FanControl_Setup_v$version.exe"
    if ((Get-Item $installer).VersionInfo.FileVersion -ne "$version.0") { throw 'Setup version mismatch' }
    Copy-Item $installer "$output/MI50FanControl_Setup.exe" -Force
    Get-FileHash "$output/MI50FanControl_Setup.exe" -Algorithm SHA256
} finally { Pop-Location }
