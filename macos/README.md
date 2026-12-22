# Taskquarium for macOS (first version)

Menu-bar pixel pet with live CPU and RAM readouts. Click it to open a mini window with the aquarium / Jurassic scene and a pet picker.

- Requires macOS 13 or later. The downloadable bundle includes Apple silicon and Intel executables.
- Download [Taskquarium-mac.zip](https://github.com/nanack12/taskquarium/releases/latest/download/Taskquarium-mac.zip), unzip it, and open `Taskquarium.app`. Click the pet in the menu bar to open the mini window.
- To run from source with Xcode or Swift 5.7 or later, run `swift run -c release` from this directory.
- Pixel art in `Sources/Taskquarium/Resources/Art` is exported from the Windows renderer; regenerate on Windows with `tools/export-art.ps1`.
- The menu bar shows the pet plus CPU, RAM and network down/up. CPU drives pet size and speed, system RAM drives Jurassic pack size, and network activity drives bubbles and volcano smoke. Habitat and pet choice persist in UserDefaults.
- The aquarium shows up to five fish for the apps using the most memory. In Jurassic, the first five raptors can represent apps. Hover to see the app name and memory, click to pin its card, or hold to pick up and enlarge the creature. The displayed app memory sums resident sizes and can count shared pages more than once.
- Memory cleaning and automatic updates are currently available in the Windows app.

## Build a double-clickable app

Run `bash ./tools/make-app.sh` on a Mac to create `dist/Taskquarium.app`. GitHub Actions builds the universal app and publishes its ZIP after both platform builds pass.

The preview uses ad-hoc signing. Distribution with a Developer ID certificate and Apple notarization requires an Apple Developer account.
