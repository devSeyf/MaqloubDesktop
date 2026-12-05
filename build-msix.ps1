<#
.SYNOPSIS
  Builds an MSIX package of Maqloub for the Microsoft Store or for local testing.

.DESCRIPTION
  1. Publishes Maqloub (self-contained) into artifacts\msix\<arch>\layout
  2. Adds AppxManifest.xml (from packaging\Package.appxmanifest) and the Store images
  3. Generates resources.pri (makepri) and packs the .msix (makeappx)
  4. Optionally signs it (signtool) - only needed for sideloading.
     Packages uploaded to the Microsoft Store must NOT be signed; the Store signs them.

.EXAMPLE
  # Store upload. The defaults are Maqloub's identity from Partner Center > Product identity
  # (Store ID 9N9MTCRVM8W6), so no parameters are needed:
  .\build-msix.ps1
  .\build-msix.ps1 -Architecture arm64

.EXAMPLE
  # Local sideload test with your own test certificate (Publisher must equal the cert subject):
  .\build-msix.ps1 -Publisher "CN=Daif" -CertificatePath .\MaqloubTest.pfx -CertificatePassword "..."
#>
[CmdletBinding()]
param(
    [string]$Version,
    # Partner Center > Maqloub > Product identity
    [string]$IdentityName = "daif.Maqloub",
    [string]$Publisher = "CN=E0306C0B-7694-4D1E-B07C-4C30D2D5BE75",
    [string]$PublisherDisplayName = "daif",
    [ValidateSet("x64", "arm64")]
    [string]$Architecture = "x64",
    [string]$CertificatePath,
    [string]$CertificatePassword
)

$ErrorActionPreference = "Stop"
$root = $PSScriptRoot
$project = Join-Path $root "Maqloub.csproj"

function Find-SdkTool([string]$name) {
    $kits = Join-Path ${env:ProgramFiles(x86)} "Windows Kits\10\bin"
    $tool = Get-ChildItem $kits -Directory -Filter "10.*" -ErrorAction SilentlyContinue |
        Sort-Object { [version]$_.Name } -Descending |
        ForEach-Object { Join-Path $_.FullName "x64\$name" } |
        Where-Object { Test-Path $_ } |
        Select-Object -First 1
    if (-not $tool) { throw "$name not found. Install the Windows 10/11 SDK." }
    return $tool
}

function Invoke-Tool([string]$exe, [string[]]$arguments) {
    & $exe @arguments
    if ($LASTEXITCODE -ne 0) { throw "$(Split-Path $exe -Leaf) failed with exit code $LASTEXITCODE" }
}

# Package version must have 4 parts; the Store requires the last part to be 0.
if (-not $Version) {
    $csprojVersion = ([xml](Get-Content $project)).Project.PropertyGroup.Version | Where-Object { $_ } | Select-Object -First 1
    if (-not $csprojVersion) { $csprojVersion = "1.0.0" }
    $Version = "$csprojVersion.0"
}
if ($Version -notmatch '^\d+\.\d+\.\d+\.0$') { throw "Version must look like 1.2.3.0 (last part 0). Got '$Version'." }

$makeAppx = Find-SdkTool "makeappx.exe"
$makePri  = Find-SdkTool "makepri.exe"

$outDir  = Join-Path $root "artifacts\msix\$Architecture"
$layout  = Join-Path $outDir "layout"
$package = Join-Path $root "artifacts\msix\Maqloub_${Version}_$Architecture.msix"

Write-Host "==> Maqloub $Version ($Architecture) as '$IdentityName' / '$Publisher'" -ForegroundColor Cyan

if (Test-Path $outDir) { Remove-Item $outDir -Recurse -Force }
New-Item $layout -ItemType Directory -Force | Out-Null

Write-Host "==> Publishing" -ForegroundColor Cyan
Invoke-Tool "dotnet" @(
    "publish", $project,
    "-c", "Release",
    "-r", "win-$Architecture",
    "--self-contained", "true",
    "-p:PublishSingleFile=false",
    "-p:DebugType=none",
    # Partial trimming removes unused code from framework/library assemblies that support it
    # (the big win is the Windows SDK projection). The app's own code is kept as-is.
    "-p:PublishTrimmed=true",
    "-p:TrimMode=partial",
    "-p:Version=$($Version.Substring(0, $Version.LastIndexOf('.')))",
    "-o", $layout
)

# NuGet packages (SkiaSharp, HarfBuzzSharp) ship native debug symbols (~100 MB); users don't need them.
Get-ChildItem $layout -Filter *.pdb -Recurse | Remove-Item -Force

Write-Host "==> Adding manifest and images" -ForegroundColor Cyan
Copy-Item (Join-Path $root "packaging\Images") (Join-Path $layout "Images") -Recurse

$manifest = Get-Content (Join-Path $root "packaging\Package.appxmanifest") -Raw
$manifest = $manifest.Replace('$IdentityName$', $IdentityName).
                      Replace('$Publisher$', [Security.SecurityElement]::Escape($Publisher)).
                      Replace('$PublisherDisplayName$', [Security.SecurityElement]::Escape($PublisherDisplayName)).
                      Replace('$Version$', $Version).
                      Replace('$Architecture$', $Architecture)
[IO.File]::WriteAllText((Join-Path $layout "AppxManifest.xml"), $manifest, (New-Object Text.UTF8Encoding $false))

Write-Host "==> Generating resources.pri" -ForegroundColor Cyan
$priConfig = Join-Path $outDir "priconfig.xml"
Invoke-Tool $makePri @("createconfig", "/cf", $priConfig, "/dq", "en-US", "/pv", "10.0.0", "/o")
# This is a single package, not a bundle: keep every scale in one resources.pri
# instead of splitting out resources.scale-200.pri.
[xml]$priXml = Get-Content $priConfig
$packagingNode = $priXml.resources.packaging
if ($packagingNode) { [void]$priXml.resources.RemoveChild($packagingNode) }
$priXml.Save($priConfig)
Invoke-Tool $makePri @("new", "/pr", $layout, "/cf", $priConfig, "/mn", (Join-Path $layout "AppxManifest.xml"), "/of", (Join-Path $layout "resources.pri"), "/o")

Write-Host "==> Packing" -ForegroundColor Cyan
Invoke-Tool $makeAppx @("pack", "/d", $layout, "/p", $package, "/o")

if ($CertificatePath) {
    Write-Host "==> Signing (sideload build - do not upload this one to the Store)" -ForegroundColor Cyan
    $signTool = Find-SdkTool "signtool.exe"
    $signArgs = @("sign", "/fd", "SHA256", "/f", $CertificatePath)
    if ($CertificatePassword) { $signArgs += @("/p", $CertificatePassword) }
    Invoke-Tool $signTool ($signArgs + $package)
}

$sizeMb = [math]::Round((Get-Item $package).Length / 1MB, 1)
Write-Host "==> Done: $package ($sizeMb MB)" -ForegroundColor Green
