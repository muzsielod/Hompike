# Hompike

Hompike is a lightweight Windows 11 desktop companion featuring an original smooth-coated black-and-tan dachshund.

## Current milestone

The desktop shell remains a transparent, always-on-top 300 x 175 WPF window. Its behavior engine still provides six states: Standing, Walking, Sitting, Sleeping, Sniffing, and reacting to the mouse.

The rigged GLB asset contains a smooth, long-and-low dachshund with black coat, warm tan points, floppy ears, brown eyes, curled tail and the tiny low-contrast crown fleck. The torso and all four legs are generated as one connected smooth-union surface, with skin weights blending across shoulders, hips, elbows, hocks and paws. It uses a 23-joint skin and twelve animation clips. The runtime renderer uses Helix Toolkit WPF/DirectX with Assimp import, PBR materials and skeletal animation. The WPF mesh renderer is retained as a simpler fallback.

This is an original procedural smooth-mesh model and a foundation for the next sculpting pass; it is not being presented as a finished photorealistic sculpt yet. The next refinement is to improve the anatomical transitions and face/ear forms using the first Windows runtime screenshots.

## Technology

- .NET 10 / WPF / C#
- Helix Toolkit WPF.SharpDX and Assimp importer, version 3.1.2
- DirectX 11 rendering with a transparent D3DImage viewport
- glTF 2.0 / GLB model, 23-joint skin and six skeletal clips
- Python 3.12, NumPy, Pillow, SciPy and scikit-image are build-time model-generation tools only
- Published application is self-contained and does not require Python or separate model files
- Local settings only; no account, analytics, network calls, or cloud dependency at runtime

## Features

- Transparent 300 x 175 desktop window with the approved framing and margins
- Always-on-top animated character
- Autonomous idle behavior and randomized state transitions
- Walking movement constrained to the primary monitor's work area
- Mouse tracking, greeting reaction and petting reaction
- System-tray menu to pause wandering, preview each current animation, hide temporarily, enable startup, show or exit
- Optional Windows startup registration (off by default)
- Settings persisted under %LOCALAPPDATA%\Hompike

## Model generation

The deterministic model source is stored in compressed form in tools/model. GitHub Actions restores it, applies the anatomy/animation refinements, installs the build-only requirements, generates the GLB, checks that the torso/leg volume is connected, and embeds a compressed copy into the executable.

For a development checkout, decompress and run the source with Python 3.12:

    python -c "import gzip,pathlib; p=pathlib.Path('tools/model'); (p/'generate_hompike_glb.py').write_bytes(gzip.decompress((p/'generate_hompike_glb.py.gz').read_bytes()))"
    python -m pip install -r tools/model/requirements.txt
    python tools/model/patch_hompike_glb.py
    python tools/model/generate_hompike_glb.py

## Build on Windows

Install the .NET 10 SDK. For a local build with the rigged model, run the model-generation commands above first, then:

    dotnet restore src/Hompike.App/Hompike.App.csproj
    dotnet build src/Hompike.App/Hompike.App.csproj -c Release

To publish a self-contained x64 build:

    dotnet publish src/Hompike.App/Hompike.App.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true

GitHub Actions also builds and publishes the Windows x64 application on pushes and pull requests. The resulting ZIP is uploaded as a workflow artifact.

## Repository layout

    src/Hompike.App/
      Domain/       Character state and animation frame model
      Services/     State engine and local settings persistence
      Views/        Desktop window, fallback model and rigged renderer
    tools/model/    Deterministic GLB model generator source (compressed)
    docs/           Design and behavior notes
    .github/workflows/

## License

GPL-2.0-or-later. See [LICENSE](LICENSE) for the full text and [DISCLAIMER.md](DISCLAIMER.md) for project-specific limitations.


## Behavior and animation

Hompike includes a low, ground-covering Dachshund gait, with forepaw recovery and hind-leg drive. The walking clip is synchronized to four complete strides per roaming cycle and keeps the paw pads level through the swing.

Autonomous and tray-preview behaviors include standing, walking, sitting, sleeping, air sniffing, mouse reaction, grooming/licking, scent tracking, digging, play-bow stretching, a shake-off, and ear scratching. Non-locomotion actions ease into and out of a neutral pose, so the character does not stop mid-gesture when changing behaviors.

The movement references used for the gait are the Dachshund Club of America's official standard and the smooth-haired Dachshund standard published by Dogs New Zealand. The standard emphasizes a fluid, smooth gait with forward reach, limited foreleg lift, and hindquarter drive.
