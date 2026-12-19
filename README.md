# Hompike

A small, private-by-design Windows desktop companion featuring an original black-and-tan smooth-coated dachshund.

## First milestone: Character Engine

The first milestone is the character and its autonomous behavior:

- Standing
- Walking
- Sitting
- Sleeping
- Sniffing
- Rolling
- Reacting to the mouse

The character is based on the supplied dachshund reference: elongated low body, short legs, smooth glossy black coat, tan eyebrows and muzzle/leg markings, floppy ears, and brown eyes. A tiny, barely visible pale fleck belongs on the crown between the ears. It must not become a prominent blaze or patch.

## Technology

- .NET 10
- WPF
- C#
- Windows 11 desktop overlay
- No account, telemetry, network calls, or cloud dependency at runtime

## Design principles

- Keep the character engine independent from the WPF window and rendering layer.
- Use explicit states and predictable transitions, with randomized idle behavior constrained by the state machine.
- Keep the first release lightweight and responsive.
- Respect the desktop: transparent areas should not obstruct normal mouse interaction wherever Windows layered-window hit-testing permits.
- Keep character artwork replaceable so vector prototypes can later be replaced by authored sprite sheets or layered artwork.

## Repository layout

```text
src/
  Hompike.App/
    Domain/
    Services/
    Views/
docs/
```

## Build

Open `src/Hompike.App/Hompike.App.csproj` on Windows with the .NET 10 SDK, then build or run the WPF project.

## License

GPL-2.0-or-later.
