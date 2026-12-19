# Character engine

## 3D character and behavior separation

- `CharacterEngine` owns autonomous state transitions, timers, movement intent, and mouse reactions.
- `CharacterFrame` is an immutable render snapshot.
- `DachshundVisual` is a WPF `Viewport3D` with a procedural mesh model, specular materials and directional lighting.
- `MainWindow` owns desktop placement, input, and system-tray integration.

The character is built from lit ellipsoid meshes for the elongated torso, shoulder, head, tapering muzzle, ears, four short legs, paws, eyes and a longer segmented tail. The model's long axis is X. There is no rolling state in the current behavior set.

No external 3D library, downloaded model, or runtime network access is required.

## Why the native window shape was removed

The earlier native `SetWindowRgn` polygon was inherited from the flat illustration. It clipped the 3D projection to the old 2D silhouette, hiding the torso, head and tail. The native region has been removed. The transparent window now renders the complete viewport, and WPF 3D hit-testing handles interaction with the visible model.

## Proportions and camera

The torso is long and narrow, with a slim shoulder transition. The skull is compact, the muzzle projects forward with a rounded nose tip, and the long ears hang below the jaw line. Four short legs have separately modeled upper limbs and tan paws. A shallow three-quarter camera angle preserves depth while revealing the far-side legs. The camera has a wider framing margin to keep the full muzzle and tail within the viewport.

## States

| State | Visual behavior |
|---|---|
| Standing | Subtle breathing, blinking, relaxed tail movement |
| Walking | Diagonal footfall pairs, gentle body bob, head counter-motion and tail follow-through |
| Sitting | Compressed posture and tucked hind legs |
| Sleeping | Slow breathing, closed eyes and gently tucked legs |
| Sniffing | Head lowers toward the floor with a subtle nose pulse |
| Mouse reaction | Curious head movement, ear response and an irregular tail wag |

The autonomous scheduler chooses weighted idle behaviors. Walking is excluded when wandering is paused. Mouse entry and clicks temporarily override the current state. The tray menu's **Preview animation** submenu exposes every current state directly.

## Current visual scope

The 3D dog remains procedural prototype artwork. This pass removes rolling, gives the muzzle more clearance, extends the tail, and replaces the same-angle leg oscillation with a diagonal gait and softer secondary movement.
