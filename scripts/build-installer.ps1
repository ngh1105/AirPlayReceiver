param(
    [string]$WorkspaceRoot,
    [string]$Version = "1.0.1"
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

if ([string]::IsNullOrWhiteSpace($WorkspaceRoot)) {
    $WorkspaceRoot = (Resolve-Path (Join-Path $PSScriptRoot "..")).Path
}

$portableLayoutRoot = Join-Path $WorkspaceRoot "artifacts\installer-layout"
$publishScript = Join-Path $WorkspaceRoot "scripts\publish-portable-bundle.ps1"
$installerProject = Join-Path $WorkspaceRoot "installer\AirPlayReceiver.Installer\AirPlayReceiver.Installer.wixproj"
$bundleProject = Join-Path $WorkspaceRoot "installer\AirPlayReceiver.Bundle\AirPlayReceiver.Bundle.wixproj"
$bonjourInstallerPath = "C:\Program Files\Bonjour SDK\Installer\Bonjour64.msi"
$installerArtifacts = Join-Path $WorkspaceRoot "artifacts\installers"
$publishDir = Join-Path $portableLayoutRoot "app"

function Write-Step {
    param([string]$Message)
    Write-Host "==> $Message" -ForegroundColor Cyan
}

function Reset-Directory {
    param([string]$Path)

    if (Test-Path $Path) {
        Remove-Item $Path -Recurse -Force
    }

    New-Item -ItemType Directory -Path $Path | Out-Null
}

Write-Step "Stopping running AirPlayReceiver instances"
Get-Process AirPlayReceiver -ErrorAction SilentlyContinue | Stop-Process -Force

if (-not (Test-Path $bonjourInstallerPath)) {
    throw "Bonjour64.msi was not found at $bonjourInstallerPath"
}

Write-Step "Publishing portable app layout"
powershell -NoLogo -NoProfile -ExecutionPolicy Bypass -File $publishScript `
    -WorkspaceRoot $WorkspaceRoot `
    -OutputRoot $portableLayoutRoot `
    -SkipZip

if ($LASTEXITCODE -ne 0) {
    throw "Portable publish failed."
}

Write-Step "Preparing installer artifact directory"
Reset-Directory -Path $installerArtifacts

Write-Step "Building MSI package"
dotnet build $installerProject `
    -c Release `
    -p:InstallerVersion=$Version `
    -p:AppPublishDir=$publishDir `
    -o $installerArtifacts

if ($LASTEXITCODE -ne 0) {
    throw "MSI build failed."
}

$msiPath = Join-Path $installerArtifacts "AirPlayReceiver-x64.msi"
if (-not (Test-Path $msiPath)) {
    throw "Expected MSI output was not found: $msiPath"
}

Write-Step "Building bootstrapper setup"
dotnet build $bundleProject `
    -c Release `
    -p:InstallerVersion=$Version `
    -p:AppInstallerPath=$msiPath `
    -p:BonjourInstallerPath=$bonjourInstallerPath `
    -o $installerArtifacts

if ($LASTEXITCODE -ne 0) {
    throw "Setup bootstrapper build failed."
}

$bundlePath = Join-Path $installerArtifacts "AirPlayReceiver-Setup-x64.exe"
if (-not (Test-Path $bundlePath)) {
    throw "Expected setup output was not found: $bundlePath"
}

Write-Step "Generating checksums"
$hashTargets = @($msiPath, $bundlePath)
foreach ($target in $hashTargets) {
    $hash = (Get-FileHash $target -Algorithm SHA256).Hash.ToLower()
    Set-Content -Path ($target + ".sha256.txt") -Value ($hash + "  " + [System.IO.Path]::GetFileName($target)) -Encoding ASCII
}

Write-Step "Installer artifacts ready"
Get-ChildItem $installerArtifacts | Select-Object Name, Length, LastWriteTime
