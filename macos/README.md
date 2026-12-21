# Taskquarium for macOS (first version)

Menu-bar pixel pet with live CPU and RAM readouts. Click it to open a mini window with the aquarium / Jurassic scene and a pet picker.

- Requires macOS 13+ and Swift 5.7+ (Xcode or Command Line Tools).
- Run: `cd macos && swift run -c release`
- Build only: `swift build -c release` (binary in `.build/release/Taskquarium`).
- Pixel art in `Sources/Taskquarium/Resources/Art` is exported from the Windows renderer; regenerate on Windows with `tools/export-art.ps1`.
- Menu bar shows the pet plus CPU, RAM and network down/up. CPU drives pet size/speed, RAM drives the fish school (one per 10%, aquarium) or raptor pack size (Jurassic), and network drives bubbles / volcano smoke. Jellyfish and crab live in the aquarium. Habitat and pet choice persist in UserDefaults.
- Not yet included: click-to-inspect creatures, memory cleaning, auto-update, a signed `.app` bundle.

**Status:** written on Windows and not yet compiled or run on a Mac. Expect small build fixes on first `swift build`.

## Build a double-clickable app
`./tools/make-app.sh` (on a Mac) creates `dist/Taskquarium.app`. It is only ad-hoc signed: first launch via right-click → Open. The `Build Taskquarium for macOS` GitHub Action also produces a `Taskquarium-mac` zip artifact.
