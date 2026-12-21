# Character engine

## 3D character and behavior separation

- `CharacterEngine` owns autonomous behavior and state transitions.
- `CharacterFrame` is an immutable animation snapshot.
- `DachshundVisual` is a WPF `Viewport3D` with procedural mesh geometry, materials and directional lighting.
- `MainWindow` owns desktop placement, input, and system-tray integration.

The body, muzzle and tail use smoothly interpolated loft meshes instead of a stack of visible ellipsoids. The torso has a long, low profile with a gradual shoulder transition. The muzzle narrows continuously toward a rounded nose tip. The tail is a single swept tube with a stronger upward hook and a tapered tip. Eyes, tan eyebrows, ears, legs and paws remain separate elements for animation.

The camera uses a wider field of view and a more distant viewpoint so the complete nose, tail and paws remain inside the small desktop viewport. This is a stylized procedural 3D model, not a photorealistic scanned or sculpted asset.

## Desktop footprint

The transparent window and viewport are now `300 x 175` device-independent units, exactly 25% larger in both dimensions than the previous `240 x 140` version. The camera framing is unchanged, so the dog itself and the transparent clearance around it both grow by 25%. Keeping the original aspect ratio preserves the composition and avoids clipping the muzzle or tail.

## Current behavior states

| State | Visual behavior |
|---|---|
| Standing | Subtle breathing, blinking, relaxed tail movement |
| Walking | Four diagonal footfall cycles, gentle body bob, head counter-motion and tail follow-through; the fallback gait ends on a neutral step |
| Sitting | Spine lifts from the pelvis, rump lowers, hind legs fold under the body |
| Sleeping | Slow breathing, closed eyes and gently tucked legs |
| Sniffing | Nose lifts into the air, one forepaw lifts briefly then settles, and the nose pulses subtly |
| Mouse reaction | Head tracks the pointer, with ear response and an irregular tail wag |
| Lick monitor | Lowers the muzzle toward the screen and flicks the tongue |

The autonomous scheduler chooses weighted idle behaviors. Walking is excluded when wandering is paused. Mouse entry and clicks temporarily override the current state. The tray menu's **Preview animation** submenu exposes every current state directly.

## Next visual milestone

The procedural mesh is a placeholder for a dedicated sculpted dachshund asset. The next art pass should use a smoothly sculpted body/head/muzzle, physically based coat and eye materials, and a skeleton/animation rig. The behavior engine should continue driving high-level states while the rig handles natural joint movement.

## Geometry and camera notes

The muzzle was previously cut off by a narrow camera field of view. The camera now has additional horizontal clearance. Torso, muzzle and tail section profiles are Catmull-Rom interpolated to remove the visibly stacked-sphere appearance.

No external 3D library, downloaded model, or runtime network access is required by the current procedural prototype.
