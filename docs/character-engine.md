# Character engine

## 3D character and behavior separation

- `CharacterEngine` owns autonomous state transitions, timers, movement intent, and mouse reactions.
- `CharacterFrame` is an immutable render snapshot.
- `DachshundVisual` is a WPF `Viewport3D` with a procedural mesh model, specular materials and directional lighting.
- `MainWindow` owns desktop placement, the native shaped window region, input, and system-tray integration.

The character is built from lit ellipsoid meshes for the elongated torso, shoulder, head, muzzle, ears, four short legs, paws, eyes and tail. The model's long axis is X. Rolling rotates around that same X axis, tilting the dachshund onto its side and back upright; it does not rotate end over end.

No external 3D library, downloaded model, or runtime network access is required.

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

## Desktop rendering

The transparent WPF window is 240 x 140 device-independent units, approximately half the previous 480 x 280 footprint. The perspective camera frames the low, elongated body and preserves room around the paws and ears.

A native polygonal window region approximates the visible dog silhouette and mirrors when the dachshund changes direction. During the side roll, a temporary ellipse gives the rotated 3D pose an appropriate hit-test region. If the character proportions or window size change, update `MainWindow.DogRegion` and the rolling ellipse alongside the model.

## Current visual scope

The 3D dog is procedural prototype artwork. It establishes real volume, lighting, coat highlights and the correct body-axis roll. The next art pass can refine anatomical proportions and add more expressive independent ear, jaw and shoulder movement without changing the state machine.
