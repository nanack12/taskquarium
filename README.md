# Taskquarium 0.3.0

Windows desktop pixel-art aquarium and lightweight system monitor.

## Run

Unzip this folder and double-click `Taskquarium.exe`. No installer, admin rights, web server or extra packages are required. Windows 10/11 with .NET Framework 4.8 is supported by the current implementation. The executable is self-built and unsigned; Windows may show a publisher warning.

- Drag the title bar to move the tank.
- Double-click the title bar or choose **Mini mode** in the `...` menu to switch between 512×356 and 384×276.
- The footer always shows CPU and RAM percentages and combined network throughput, with send/receive details. Click the footer to open the detailed monitor.
- Click a creature to show live CPU, RAM, network and process statistics; click empty water or the popup close glyph to dismiss.
- The pufferfish grows and moves faster with CPU usage, the school population follows RAM usage (one fish per 10%, capped at ten), and bubbles respond to aggregate network throughput. The jellyfish and crab provide quick access to the monitoring popup; the crab does not yet represent disk I/O.
- Use `...` or right-click to toggle always-on-top, pause animation, show stats, or quit. Minimizing uses the taskbar.
- Stats are sampled approximately once per second; animation targets roughly 60 FPS (actual rate depends on Windows timer scheduling and load). The first network and CPU readings require a baseline sample.

## Downloads & updates

Download the latest [Taskquarium.exe](https://github.com/nanack12/taskquarium/releases/latest/download/Taskquarium.exe) once and keep it in a writable folder. The application checks GitHub Releases on startup and every six hours, verifies downloaded executables against the release manifest, and shows a gold dot when an update is ready. Select **Install v... and restart** from the menu to apply it. No forced restart. System metrics remain local; the update check sends no metrics or credentials.

To publish a new release, increment the version in `src/AssemblyInfo.cs` and commit to `main`. GitHub Actions builds the executable and publishes it with a SHA-256 manifest. Existing release tags are not overwritten.

## Design / implementation

Native Windows Forms, C# 5 / .NET Framework. No package dependencies; update checks use GitHub Releases. CPU uses Windows `GetSystemTimes`, RAM uses `GlobalMemoryStatusEx`, network throughput aggregates active non-loopback/non-tunnel interface counters (VPN or virtual adapters can affect totals). Process count is taken from the accessible Windows process list. Pixel artwork is rendered programmatically via GDI+ in a 256×160 backing bitmap with nearest-neighbor scaling. All current metrics stay local and there is no telemetry, credential access, or startup registration.

Source files:
- `src/Program.cs`: native shell, animation loop, interactions, monitor popup, self-test
- `src/Puffer.cs`: cached new puffer pixel sprite, tail poses and continuous phase/size smoothing
- `src/AquariumArt.cs`: pixel-art scene, sprites, motion, hit areas
- `src/SystemSampler.cs`: local system counters and sample calculations

Build from PowerShell: `powershell -ExecutionPolicy Bypass -File .\build.ps1` (only applies to the invoked PowerShell process). The script calls the existing Windows Framework compiler; no SDK install needed.

Self-test: `Taskquarium.exe --self-test test-output` (provides normal, details, mini PNGs and a pass/fail report; may run in background). Real Win32 metrics, native rendering, fish-click detail mapping, popup dismissal and motion continuity across abrupt CPU-load changes were checked during development.

## MVP limitations

This is a functional first prototype, rather than a pixel-perfect recreation of the concept image. It is a rectangular, opaque floating window; neither arbitrary resizing nor desktop-background embedding is implemented. The jellyfish and crab do not yet have dedicated service or disk monitoring. Temperature, per-process fish, tank decoration, settings persistence, installer, auto-start, accessibility refinements and additional OS support are future work. The executable is unsigned.


