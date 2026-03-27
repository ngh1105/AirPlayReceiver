# AirPlay Receiver

WinUI 3 desktop app for Windows that wraps `UxPlay` so an iPhone or iPad can mirror its screen to this PC over AirPlay.

## What the app does

- configure the advertised AirPlay room name
- point the app at `uxplay.exe`
- start and stop the receiver process
- show local IP addresses and live backend logs
- run or reveal the bundled backend setup script

## Current backend requirement

This app does not implement the AirPlay protocol itself. It uses `UxPlay` as the receiver engine.

Windows backend setup currently needs:

1. Bonjour SDK for Windows
2. MSYS2 UCRT64 toolchain
3. UxPlay built and installed to `C:\msys64\ucrt64\bin\uxplay.exe`

## Quick start

1. Install Bonjour SDK for Windows from Apple:
   [Bonjour SDK for Windows](https://developer.apple.com/download/all/?q=Bonjour%20SDK%20for%20Windows)
2. Run:

```powershell
powershell -NoLogo -NoProfile -ExecutionPolicy Bypass -File .\scripts\setup-uxplay.ps1
```

3. Build and launch the unpackaged app:

```powershell
dotnet build .\AirPlayReceiver\AirPlayReceiver.csproj -c Release -p:Platform=x64
.\AirPlayReceiver\bin\x64\Release\net10.0-windows10.0.19041.0\win-x64\AirPlayReceiver.exe
```

4. In the app, confirm the backend path is `C:\msys64\ucrt64\bin\uxplay.exe`.
5. Press `Start receiver`.
6. On iPhone, open `Control Center > Screen Mirroring` and choose the advertised room name.

## Portable release for end users

Create a self-contained bundle that users can download and run directly:

```powershell
powershell -NoLogo -NoProfile -ExecutionPolicy Bypass -File .\scripts\publish-portable-bundle.ps1
```

That script publishes the WinUI app, bundles the local `UxPlay` runtime under `tools\ucrt64`, and creates a zip in `artifacts\`.

## MSI and Setup installer

Build Windows installer artifacts:

```powershell
powershell -NoLogo -NoProfile -ExecutionPolicy Bypass -File .\scripts\build-installer.ps1
```

That produces:

- `artifacts\installers\AirPlayReceiver-x64.msi`
- `artifacts\installers\AirPlayReceiver-Setup-x64.exe`

Use the `Setup` EXE for end users because it can install both the app and the Bonjour runtime in one flow. The plain MSI is better suited to managed deployment scenarios. The installer is machine-wide, so Windows will prompt for administrator permission during setup.

## Source notes

- UxPlay README and Windows build instructions:
  [FDH2/UxPlay](https://github.com/FDH2/UxPlay)
- Latest UxPlay release used for current integration assumptions:
  [UxPlay v1.73.5](https://github.com/FDH2/UxPlay/releases/tag/v1.73.5)

## Repository notes

- The app is currently built and run as an unpackaged WinUI 3 desktop app.
- `third_party/UxPlay` is treated as a local build checkout and is intended to be recreated via `scripts/setup-uxplay.ps1`.
- GitHub Actions builds `AirPlayReceiver` in `Release|x64` and publishes the unpackaged output as a workflow artifact.
