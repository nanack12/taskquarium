# Taskquarium 0.4.5

Pixel-art aquarium and Jurassic habitat with live system stats for Windows and macOS.

**macOS 13 or later:** Download [Taskquarium-mac.zip](https://github.com/nanack12/taskquarium/releases/latest/download/Taskquarium-mac.zip), unzip it, and open `Taskquarium.app` to find the pet in the menu bar. The Mac build is an ad-hoc signed preview. See the [macOS build and distribution notes](macos/README.md).

## Run on Windows

Double-click `Taskquarium.exe`. No installer, admin rights, web server or extra packages are required. Windows 10/11 with .NET Framework 4.8 is supported by the current implementation. The executable is self-built and unsigned; Windows may show a publisher warning.

- Drag the title bar to move the tank.
- The tank opens in **Mini mode** (384×276). Double-click the title bar or use **Mini mode** in the `...` menu to switch sizes.
- Choose **Habitat → Jurassic** to switch to a prehistoric valley and pick Stegosaurus, Brachiosaurus, Allosaurus or Pachycephalosaurus. CPU changes the dinosaur's pace and size, RAM controls the size of a roaming raptor pack, and network activity drives the volcano's smoke. Stegosaurus and Brachiosaurus nibble leaves, Allosaurus stalks and lunges, and Pachycephalosaurus charges a tree stump. The selected habitat and each habitat's pet are saved.
- Opening another copy while Taskquarium is running leaves the existing instance active.
- The footer always shows CPU and RAM percentages and combined network throughput, with send/receive details. Click the footer to open the detailed monitor.
- Click a creature to show live CPU, RAM, network and process statistics; click empty water or the popup close glyph to dismiss.
- The selected pet grows and moves faster with CPU usage, and bubbles respond to aggregate network throughput. The background jellyfish opens the monitor; clicking the crab opens aquarium cleaning.
- In the Windows aquarium, up to five small fish represent the visible apps with the largest combined working sets. Jurassic raptors use the same app assignments when available. Hover to see the app name and memory usage, or click to keep the card open. Processes using the same executable are combined, so shared memory can be counted in more than one process.
- Hold a fish or small raptor with the left mouse button to pick it up and enlarge it. An app fish carries its name and live memory reading while held. Release it to drop it back into the habitat.
- Use **Choose pet** in the menu to select Puffer, Clownfish, Axolotl, Octopus, Jellyfish, Shrimp or Ocean Sunfish. Your choice is saved locally.
- Use **Clean aquarium...** to inspect and optionally trim a selected user application's working set after confirmation. It does not terminate apps, request administrator access, clear system caches, or guarantee lasting memory savings.
- Use `...` or right-click the tank to toggle always-on-top, pause animation, show stats, or quit.
- On Windows 11, the animated pet and live CPU and RAM percentages appear together in a panel beside the system tray when there is room. Click to reopen the tank, or right-click for options. When the panel cannot be placed, the notification icon shows the same readings.
- Stats are sampled approximately once per second; animation targets roughly 60 FPS (actual rate depends on Windows timer scheduling and load). The first network and CPU readings require a baseline sample.

## Downloads & updates

Download the latest [Taskquarium.exe](https://github.com/nanack12/taskquarium/releases/latest/download/Taskquarium.exe) once and keep it in a writable folder. The application checks GitHub Releases on startup and every six hours, verifies downloaded executables against the release manifest, and shows a gold dot when an update is ready. Select **Install v... and restart** from the menu to apply it. No forced restart. System metrics remain local; the update check sends no metrics or credentials.

To publish a new release, increment the version in `src/AssemblyInfo.cs` and commit to `main`. GitHub Actions builds both platforms before publishing the Mac ZIP and the Windows executable with its SHA-256 manifest. Existing release tags are not overwritten.

## Design / implementation

Native Windows Forms, C# 5 / .NET Framework. No package dependencies; update checks use GitHub Releases. CPU uses Windows `GetSystemTimes`, RAM uses `GlobalMemoryStatusEx`, network throughput aggregates active non-loopback/non-tunnel interface counters (VPN or virtual adapters can affect totals). Process count is taken from the accessible Windows process list. Pixel artwork is rendered programmatically via GDI+ in a 256×160 backing bitmap with nearest-neighbor scaling. All current metrics stay local and there is no telemetry, credential access, or startup registration.

Source files:
- `src/Program.cs`: native shell, animation loop, interactions, monitor popup, self-test
- `src/Pets.cs`: selectable pixel-art pet designs and local selection persistence
- `src/MemoryCleaner.cs`: guarded Windows working-set trimming and cleaning dialog
- `src/Puffer.cs`: cached new puffer pixel sprite, tail poses and continuous phase/size smoothing
- `src/AquariumArt.cs`: pixel-art scene, sprites, motion, hit areas
- `src/SystemSampler.cs`: local system counters and sample calculations

Build from PowerShell: `powershell -ExecutionPolicy Bypass -File .\build.ps1` (only applies to the invoked PowerShell process). The script calls the existing Windows Framework compiler; no SDK install needed.

Self-test: `Taskquarium.exe --self-test test-output` (provides normal, details, mini PNGs and a pass/fail report; may run in background). The isolated memory API test can be run with `Taskquarium.exe --memory-test memory-result.txt`. Real Win32 metrics, native rendering, fish-click detail mapping, popup dismissal and motion continuity across abrupt CPU-load changes were checked during development.

## MVP limitations

This is a functional first prototype, rather than a pixel-perfect recreation of the concept image. It is a rectangular, opaque floating window; neither arbitrary resizing nor desktop-background embedding is implemented. The background jellyfish does not have dedicated service monitoring. Temperature, per-process fish, tank decoration, additional persistent settings, installer, auto-start, accessibility refinements and additional OS support are future work. The executable is unsigned.


