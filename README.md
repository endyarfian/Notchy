# Notchy

Notchy is a Windows 11 desktop companion inspired by Dynamic Island: a compact interactive notch at the top of the screen that expands into pages, live activities and widgets.

> **Version 1.0.0 — product baseline.** The repository contains the product specification, architecture, roadmap and a WinUI 3 application scaffold. The current Phase 1 implementation adds a classic top-center notch with hover expansion, click-to-pin and a live local clock/date. This implementation still requires a local Windows build and visual/interaction testing. No installer or stable release is published.

## Principles
- Windows 11 first; laptop and single-display use is the initial target.
- Classic notch attached to the top edge, centered on the primary display for the first milestone.
- Compact when idle; expands on hover or click, with an optional pinned expanded state.
- Original visual identity, smooth transitions and modular pages.
- Pages and widgets can be enabled, disabled and reordered.
- No Free/Pro feature split: planned features are available to all users.
- Local-first storage for personal data and preferences.

## Planned capabilities
| Area | Features |
|---|---|
| Dynamic Notch | Classic/Floating, auto sizing, hover/click, navigation, monitor selection |
| Appearance | Glass/tint, icons, animation speed and motion |
| Media | Media controls, track info and LRCLIB lyrics |
| Productivity | To-do, calendar/ICS, Pomodoro and water reminders |
| Prayer | Location, Kemenag RI calculation, alerts and optional media pause |
| Widgets | Calendar, prayer, water, focus, world clock, battery, moon phase, countdown |
| Hardware Monitor | CPU/RAM first; GPU, disk, network and supported sensor data |
| Windows integration | Startup, fullscreen behavior, HUD and system popups |
| Shelf | Clipboard history and OCR |
| Ask Notchy | Optional external AI and future local-model provider |

## Technology
C# + WinUI 3 + Windows App SDK; Win32 APIs for window management; Windows Composition for animation; SQLite for structured data and JSON for preferences. Secrets must use secure Windows storage, never plaintext config.

## Repository
- `src/Notchy.App` — WinUI 3 application and interactive classic notch shell.
- `docs/PRODUCT_SPEC.md` — feature and behavior specification.
- `docs/ARCHITECTURE.md` — technical architecture and window behavior.
- `docs/ROADMAP.md` — staged implementation plan.
- Existing screenshots — product references, not assets to copy as UI.

## Build
Use Windows 11 and Visual Studio with the .NET desktop and WinUI/Windows App SDK components. Restore NuGet packages, then build `src/Notchy.App/Notchy.App.csproj` for x64. The latest Phase 1 code has not yet been built or visually tested on Windows; validate it locally before treating the interaction shell as complete.

See [Product Spec](docs/PRODUCT_SPEC.md), [Architecture](docs/ARCHITECTURE.md) and [Roadmap](docs/ROADMAP.md).
