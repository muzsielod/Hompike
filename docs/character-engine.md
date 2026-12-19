# Character engine

## 3D character and behavior separation

- `CharacterEngine` owns autonomous state transitions, timers, movement intent, and mouse reactions.
- `CharacterFrame` is an immutable render snapshot.
- `DachshundVisual` is a WPF `Viewport3D` with a procedural mesh model, specular materials and directional lighting.
- `MainWindow` owns desktop placement, input, and system-tray integration.

The character is built from lit ellipsoid meshes for the elongated torso, shoulder, head, muzzle, ears, four short legs, paws, eyes and tail. The model's long axis is X. Rolling rotates around that same X axis, tilting the dachshund onto its side and back upright; it does not rotate end over end.

No external 3D library, downloaded model, or runtime network access is required.

## Why the native window shape was removed

The earlier native `SetWindowRgn` polygon was inherited from the flat illustration. It clipped the 3D projection to the old 2D silhouette, hiding the torso, head and tail. The native region has been removed. The transparent window now renders the complete viewport, and WPF 3D hit-testing handles interaction with the visible model.

## Proportions and camera

The torso is now longer and narrower, with reduced vertical and lateral radii. The skull and ears are smaller relative to the muzzle, and four short legs have separately modeled upper limbs and tan paws. A shallow three-quarter camera angle preserves depth while revealing the far-side legs.

## States

| State | Visual behavior |
|---|---|
| Standing | Subtle breathing, blinking, relaxed tail movement |
| Walking | Alternating leg swing, body bounce, horizontal movement |
| Sitting | Compressed posture and tucked hind legs |
| Sleeping | Slow breathing, closed eyes and gently tucked legs |
| Sniffing | Repeated head/nose movement |
| Rolling | 3D axial side roll, folding legs and moving tail |
| Mouse reaction | Alert head movement, bouncing posture, faster tail wag |

The autonomous scheduler chooses weighted idle behaviors. Walking is excluded when wandering is paused. Mouse entry and clicks temporarily override the current state. The tray menu's **Preview animation** submenu exposes every state directly.

## Current visual scope

The 3D dog remains procedural prototype artwork. This pass corrects the clipped viewport and overly bulky body proportions. Further refinement can adjust anatomy and expressive ear, jaw and shoulder movement without changing the state machine.
