param(
    [string]$WorkspaceRoot,
    [string]$CloneDirectory
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

if ([string]::IsNullOrWhiteSpace($WorkspaceRoot)) {
    $WorkspaceRoot = (Resolve-Path (Join-Path $PSScriptRoot "..")).Path
}

function Write-Step {
    param([string]$Message)
    Write-Host "==> $Message" -ForegroundColor Cyan
}

function Invoke-MsysCommand {
    param(
        [string]$BashPath,
        [string]$CommandText
    )

    & $BashPath -lc $CommandText
    if ($LASTEXITCODE -ne 0) {
        throw "MSYS2 command failed: $CommandText"
    }
}

$msysRoot = "C:\msys64"
$bashPath = Join-Path $msysRoot "usr\bin\bash.exe"
$bonjourSdkPath = "C:\Program Files\Bonjour SDK"
$cloneDirectory = if ([string]::IsNullOrWhiteSpace($CloneDirectory)) {
    Join-Path $WorkspaceRoot "third_party\UxPlay"
} else {
    $CloneDirectory
}

Write-Step "Workspace: $WorkspaceRoot"

if (-not (Get-Command winget -ErrorAction SilentlyContinue)) {
    throw "winget is required to install MSYS2 and Bonjour."
}

if (-not (Test-Path $bashPath)) {
    Write-Step "Installing MSYS2"
    winget install --id MSYS2.MSYS2 --accept-package-agreements --accept-source-agreements --silent
}

if (-not (Test-Path $bashPath)) {
    throw "MSYS2 installation did not create $bashPath"
}

Write-Step "Ensuring Bonjour runtime is installed"
winget install --id Apple.Bonjour --accept-package-agreements --accept-source-agreements --silent | Out-Null

if (-not (Test-Path $bonjourSdkPath)) {
    Write-Warning "Bonjour SDK is missing."
    Write-Host "Install the Bonjour SDK, then rerun this script:" -ForegroundColor Yellow
    Write-Host "https://developer.apple.com/download/all/?q=Bonjour%20SDK%20for%20Windows"
    exit 1
}

Write-Step "Updating MSYS2 packages"
Invoke-MsysCommand -BashPath $bashPath -CommandText "pacman -Syu --noconfirm"

Write-Step "Installing UxPlay build dependencies"
Invoke-MsysCommand -BashPath $bashPath -CommandText @"
pacman -S --needed --noconfirm \
git \
mingw-w64-ucrt-x86_64-cmake \
mingw-w64-ucrt-x86_64-gcc \
mingw-w64-ucrt-x86_64-ninja \
mingw-w64-ucrt-x86_64-gstreamer \
mingw-w64-ucrt-x86_64-gst-libav \
mingw-w64-ucrt-x86_64-gst-plugins-base \
mingw-w64-ucrt-x86_64-gst-plugins-good \
mingw-w64-ucrt-x86_64-gst-plugins-bad \
mingw-w64-ucrt-x86_64-libplist
"@

$cloneParent = Split-Path -Parent $cloneDirectory
if (-not (Test-Path $cloneParent)) {
    New-Item -ItemType Directory -Path $cloneParent | Out-Null
}

$msysCloneDirectory = ($cloneDirectory -replace "\\", "/")
$msysBonjourPath = ($bonjourSdkPath -replace "\\", "/")

if (-not (Test-Path $cloneDirectory)) {
    Write-Step "Cloning UxPlay"
    Invoke-MsysCommand -BashPath $bashPath -CommandText "git clone https://github.com/FDH2/UxPlay '$msysCloneDirectory'"
} else {
    Write-Step "Updating existing UxPlay checkout"
    Invoke-MsysCommand -BashPath $bashPath -CommandText "cd '$msysCloneDirectory' && git pull --ff-only"
}

Write-Step "Building UxPlay"
Invoke-MsysCommand -BashPath $bashPath -CommandText @"
set -e
export PATH="/ucrt64/bin:`$PATH"
cd '$msysCloneDirectory'
rm -rf build
mkdir -p build
cd build
export BONJOUR_SDK_HOME='$msysBonjourPath'
cmake ..
ninja
cmake --install . --prefix \$HOME/../../ucrt64
"@

Write-Step "UxPlay is ready"
Write-Host "Backend path: C:\msys64\ucrt64\bin\uxplay.exe" -ForegroundColor Green
Write-Host "Open AirPlayReceiver and confirm the backend path points to that executable."
