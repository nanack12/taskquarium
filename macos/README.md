# Taskquarium for macOS (first version)

Menu-bar pixel pet with live CPU and RAM readouts. Click it to open a mini window with the aquarium / Jurassic scene and a pet picker.

- Requires macOS 13 or later. The downloadable bundle includes Apple silicon and Intel executables.
- Download [Taskquarium-mac.zip](https://github.com/nanack12/taskquarium/releases/latest/download/Taskquarium-mac.zip), unzip it, and open `Taskquarium.app`. Click the pet in the menu bar to open the mini window.
- To run from source with Xcode or Swift 5.7 or later, run `swift run -c release` from this directory.
- Pixel art in `Sources/Taskquarium/Resources/Art` is exported from the Windows renderer; regenerate on Windows with `tools/export-art.ps1`.
- Menu bar shows the pet plus CPU, RAM and network down/up. CPU drives pet size/speed, RAM drives the fish school (one per 10%, aquarium) or raptor pack size (Jurassic), and network drives bubbles / volcano smoke. Jellyfish and crab live in the aquarium. Habitat and pet choice persist in UserDefaults.
- In Jurassic, hover over or pick up a raptor to inspect memory, or click to keep its card open. The first five raptors can represent running apps. The displayed app memory sums resident sizes and can count shared pages more than once.
- Click-to-inspect aquarium creatures, memory cleaning, and automatic updates are currently available in the Windows app.

## Build a double-clickable app

Run `bash ./tools/make-app.sh` on a Mac to create `dist/Taskquarium.app`. GitHub Actions builds the universal app and publishes its ZIP after both platform builds pass.

The preview uses ad-hoc signing. Distribution with a Developer ID certificate and Apple notarization requires an Apple Developer account.
