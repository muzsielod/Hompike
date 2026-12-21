# Rigged dachshund model

## Connected lower-body asset

The glTF 2.0 GLB is generated deterministically by `generate_hompike_glb.py`. The torso and all four legs are now generated as one implicit smooth-union surface and checked to contain exactly one connected volume before meshing. This replaces independent torso/leg shells that could open at the shoulders or hips during skeletal animation.

The surface is skinned to the existing 23-joint armature. Skin influences blend from the torso bones into each upper leg, then through the elbow/hock and paw bones. The tan lower-leg and paw regions are material assignments on the same surface, not separately positioned limb objects.

The asset also includes:
- PBR materials for the black coat, tan points, eyes, nose, ears and small crown fleck.
- Embedded coat base-colour, tangent normal and metallic/roughness textures.
- Fifteen named clips: Standing, Walking, Sitting, Sleeping, Sniffing, MouseReaction, Grooming, LickingMonitor, Tracking, Digging, Stretching, ShakeOff, EarScratch, Pee and Poop.
- A low, ground-covering four-cycle gait and neutral-pose envelopes for action clips; the sniff clip includes a brief forepaw lift that settles into a planted stance.

The model remains a deterministic procedural smooth-mesh foundation, not a claim of final photorealism.

## Runtime pipeline

GitHub Actions restores the compressed Python model-generator source, installs its build-only requirements, generates and validates the GLB, and writes a compressed copy to the WPF Assets directory. The project embeds that copy as an assembly resource.

At runtime, `RiggedDachshundRenderer` decompresses the stream in memory, imports GLB through Helix Toolkit Assimp, attaches the imported scene to the DirectX viewport and advances the selected skeletal clip on WPF's rendering event. Re-selecting the same tray preview restarts that clip using a state sequence number.

The tray tooltip reports whether the rigged 3D model loaded or the procedural WPF fallback is active. The fallback includes simpler action poses and broader shoulder/hip overlaps.

## Regenerating

From the repository root, first decompress the generator source:

    python -c "import gzip,pathlib; p=pathlib.Path('tools/model'); (p/'generate_hompike_glb.py').write_bytes(gzip.decompress((p/'generate_hompike_glb.py.gz').read_bytes()))"

Then run:

    python -m pip install -r tools/model/requirements.txt
    python tools/model/patch_hompike_glb.py
    python tools/model/generate_hompike_glb.py
