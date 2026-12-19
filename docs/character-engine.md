# Character engine

## Separation of concerns

- `CharacterEngine` owns autonomous state transitions, timers, movement intent, and mouse reactions.
- `CharacterFrame` is an immutable render snapshot.
- `DachshundVisual` draws the character and maps frame values to independent body, head, tail, ear, and leg movement.
- `MainWindow` owns desktop placement, the native shaped window region, input, and system-tray integration.

The engine has no dependency on WPF rendering controls. It emits one frame snapshot on each timer tick (nominally 30 Hz).

## States

| State | Visual behavior |
|---|---|
| Standing | Subtle breathing, blinking, relaxed tail movement |
| Walking | Alternating leg swing, body bounce, horizontal movement |
| Sitting | Lower/compressed posture, raised head |
| Sleeping | Slow breathing, closed eyes, occasional Z marks |
| Sniffing | Repeated head/nose movement |
| Rolling | Body rotation with animated limbs and tail |
| Mouse reaction | Alert head movement, bouncing posture, faster tail wag |

The autonomous scheduler chooses weighted idle behaviors. Walking is excluded when wandering is paused. Mouse entry and clicks temporarily override the current state. The tray menu's **Preview animation** submenu exposes every state, making each animation directly testable without waiting for the autonomous scheduler.

## Interaction

The transparent WPF window is assigned a native polygonal window region that approximates the visible dachshund silhouette. This keeps empty corners outside the window's input region so normal desktop clicks are less likely to be intercepted.

The region is built for the 480 x 280 character layout and mirrors when the dachshund turns around. During a roll, a temporary centered ellipse keeps the rotating pose inside the input/visible region. If character proportions or rendering dimensions change, update `MainWindow.DogRegion` and the rolling ellipse alongside the artwork.

## Planned next character-art pass

The initial vector illustration makes the state machine testable without binary artwork. Before calling the character production-ready, replace or refine the vector paths and add authored animation frames for the poses that cannot be represented convincingly by transforms alone, especially a fully seated pose and a curled sleeping pose.
