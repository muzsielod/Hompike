# Hompike

Hompike is a lightweight Windows 11 desktop companion featuring an original black-and-tan smooth-coated dachshund.

## Current milestone

The application uses a transparent, always-on-top WPF 3D companion window with an autonomous character engine and six states:

- Standing
- Walking
- Sitting
- Sleeping
- Sniffing
- Reacting to the mouse

The character is a procedural 3D model with an elongated, low and narrow body, short legs, smooth black coat, tan eyebrows and muzzle/leg markings, floppy ears, brown eyes, and a tiny, barely visible pale fleck on the crown between the ears.

The 3D model is built from WPF mesh geometry and lit materials. The current animation work focuses on a calmer, more natural gait, subtle ear and head follow-through, and a longer tapered tail. Rolling is intentionally removed for now.

## Technology

- .NET 10
- WPF / C#
- WPF Viewport3D (no external 3D package)
- Windows 11
- No external NuGet dependencies
- Local settings only; no account, analytics, network calls, or cloud dependency at runtime

## Features in this stage

- Borderless transparent 300 x 175 desktop window (25% larger than the previous 240 x 140 version)
- The dog and its transparent surroundings both scale up by 25%, preserving the existing camera framing and margins
- Always-on-top 3D character
- Complete 3D viewport with no stale native window-region clipping
- Autonomous idle behavior and randomized state transitions
- Walking movement constrained to the primary monitor's work area
- Mouse tracking, greeting reaction, and petting reaction
- System-tray menu to pause wandering, preview each current animation, hide temporarily, enable startup, show, or exit
- Optional Windows startup registration (off by default)
- Settings persisted under `%LOCALAPPDATA%\Hompike`

## Next visual milestone

Replace the procedural prototype with a properly sculpted smooth-coated dachshund model, using a rigged mesh and physically based materials. The intended result is a recognizably realistic little dog, while retaining the lightweight desktop-companion behavior engine.

## Build on Windows

Install the .NET 10 SDK and open `src/Hompike.App/Hompike.App.csproj` in Visual Studio 2026 or build it from a Developer PowerShell:

```powershell
dotnet restore src/Hompike.App/Hompike.App.csproj
dotnet build src/Hompike.App/Hompike.App.csproj -c Release
```

To publish a self-contained x64 build:

```powershell
dotnet publish src/Hompike.App/Hompike.App.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true
```

A GitHub Actions workflow builds and publishes the Windows x64 application on pushes and pull requests. The resulting ZIP is uploaded as a workflow artifact.

## Repository layout

```text
src/Hompike.App/
  Domain/       Character state and animation frame model
  Services/     State engine and local settings persistence
  Views/        Desktop window and procedural 3D dachshund
.github/workflows/
docs/
```

## License

GPL-2.0-or-later.
