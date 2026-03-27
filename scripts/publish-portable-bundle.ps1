param(
    [string]$WorkspaceRoot,
    [string]$Configuration = "Release",
    [string]$Platform = "x64",
    [string]$RuntimeIdentifier = "win-x64",
    [string]$OutputRoot,
    [switch]$SkipZip
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

if ([string]::IsNullOrWhiteSpace($WorkspaceRoot)) {
    $WorkspaceRoot = (Resolve-Path (Join-Path $PSScriptRoot "..")).Path
}

if ([string]::IsNullOrWhiteSpace($OutputRoot)) {
    $OutputRoot = Join-Path $WorkspaceRoot "artifacts\AirPlayReceiver-portable-$RuntimeIdentifier"
}

$projectPath = Join-Path $WorkspaceRoot "AirPlayReceiver\AirPlayReceiver.csproj"
$publishDir = Join-Path $OutputRoot "app"
$bundleZip = "$OutputRoot.zip"
$msysRoot = "C:\msys64\ucrt64"
$uxplayPath = Join-Path $msysRoot "bin\uxplay.exe"
$dnssdPath = Join-Path $env:WINDIR "System32\dnssd.dll"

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

function Copy-DirectoryIfPresent {
    param(
        [string]$Source,
        [string]$Destination
    )

    if (Test-Path $Source) {
        New-Item -ItemType Directory -Path (Split-Path -Parent $Destination) -Force | Out-Null
        Copy-Item $Source $Destination -Recurse -Force
    }
}

function Copy-FilesByPattern {
    param(
        [string]$SourceDirectory,
        [string]$DestinationDirectory,
        [string[]]$Patterns
    )

    New-Item -ItemType Directory -Path $DestinationDirectory -Force | Out-Null

    foreach ($pattern in $Patterns) {
        Get-ChildItem -Path $SourceDirectory -Filter $pattern -File | ForEach-Object {
            Copy-Item $_.FullName $DestinationDirectory -Force
        }
    }
}

if (-not (Test-Path $projectPath)) {
    throw "Project file not found: $projectPath"
}

if (-not (Test-Path $uxplayPath)) {
    throw "Bundled backend is missing: $uxplayPath. Run scripts\\setup-uxplay.ps1 first."
}

Write-Step "Preparing output folder"
Reset-Directory -Path $OutputRoot

Write-Step "Publishing AirPlayReceiver"
dotnet publish $projectPath `
    -c $Configuration `
    -p:Platform=$Platform `
    -r $RuntimeIdentifier `
    -p:SelfContained=true `
    -p:WindowsAppSDKSelfContained=true `
    -p:PublishSingleFile=false `
    -p:PublishReadyToRun=true `
    -p:PublishTrimmed=false `
    -o $publishDir

if ($LASTEXITCODE -ne 0) {
    throw "dotnet publish failed."
}

$portableBackendRoot = Join-Path $publishDir "tools\ucrt64"
$portableBin = Join-Path $portableBackendRoot "bin"

Write-Step "Bundling portable UxPlay runtime"
Copy-FilesByPattern -SourceDirectory (Join-Path $msysRoot "bin") -DestinationDirectory $portableBin -Patterns @("uxplay.exe", "*.dll")
Copy-DirectoryIfPresent -Source (Join-Path $msysRoot "lib\gstreamer-1.0") -Destination (Join-Path $portableBackendRoot "lib\gstreamer-1.0")
Copy-DirectoryIfPresent -Source (Join-Path $msysRoot "lib\gio\modules") -Destination (Join-Path $portableBackendRoot "lib\gio\modules")
Copy-DirectoryIfPresent -Source (Join-Path $msysRoot "libexec\gstreamer-1.0") -Destination (Join-Path $portableBackendRoot "libexec\gstreamer-1.0")
Copy-DirectoryIfPresent -Source (Join-Path $msysRoot "share\glib-2.0\schemas") -Destination (Join-Path $portableBackendRoot "share\glib-2.0\schemas")

if (Test-Path $dnssdPath) {
    Copy-Item $dnssdPath (Join-Path $portableBin "dnssd.dll") -Force
}

$readmePath = Join-Path $publishDir "README-PORTABLE.txt"
@"
AirPlayReceiver portable bundle
===============================

1. Extract the zip to any folder.
2. Keep the included "tools" folder next to AirPlayReceiver.exe.
3. Run AirPlayReceiver.exe.
4. If SmartScreen appears, choose More info > Run anyway.
5. Put the iPhone/iPad and this PC on the same Wi-Fi, then use Screen Mirroring.

Notes
- This bundle targets $RuntimeIdentifier.
- The bundled backend is prepacked under tools\ucrt64.
- Do not move uxplay.exe out of the tools folder; the app expects the portable layout.
"@ | Set-Content -Path $readmePath -Encoding ASCII

if (-not $SkipZip) {
    Write-Step "Creating zip archive"
    if (Test-Path $bundleZip) {
        Remove-Item $bundleZip -Force
    }

    Compress-Archive -Path (Join-Path $publishDir "*") -DestinationPath $bundleZip
}

Write-Step "Portable bundle ready"
Write-Host "Folder: $publishDir" -ForegroundColor Green
if (-not $SkipZip) {
    Write-Host "Zip:    $bundleZip" -ForegroundColor Green
}
