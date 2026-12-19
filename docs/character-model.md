# Rigged dachshund model

## First integrated asset

The initial character asset is a glTF 2.0 binary (GLB) generated deterministically by generate_hompike_glb.py. It includes:

- One skinned dog mesh split into material primitives.
- A 23-joint armature for spine, chest, neck, head, ears, legs, paws and tail.
- PBR materials for the black coat, tan points, eyes, nose, ears and small crown fleck.
- Embedded coat base-colour, tangent normal and metallic/roughness textures.
- Six clips named Standing, Walking, Sitting, Sleeping, Sniffing and MouseReaction.

The model is deliberately procedural at this stage. Its geometry and silhouette are an original smooth-mesh foundation, not a claim of final photorealism.

## Runtime pipeline

GitHub Actions restores the compressed Python model-generator source, installs its build-only requirements, generates the GLB and writes a compressed copy to the WPF Assets directory. The project embeds that copy as an assembly resource.

At runtime, RiggedDachshundRenderer decompresses the stream in memory, imports GLB through Helix Toolkit Assimp, attaches the imported scene to the DirectX viewport and advances the selected skeletal clip on WPF's rendering event.

The existing WPF Viewport3D model remains visible if the embedded asset is absent or import fails. This provides a graceful fallback during development and on unsupported graphics configurations.

## Regenerating

From the repository root, first decompress the generator source:

    python -c "import gzip,pathlib; p=pathlib.Path('tools/model'); (p/'generate_hompike_glb.py').write_bytes(gzip.decompress((p/'generate_hompike_glb.py.gz').read_bytes()))"

Then run:

    python -m pip install -r tools/model/requirements.txt
    python tools/model/generate_hompike_glb.py
