# Notchy

Notchy is a Windows 11 desktop companion inspired by Dynamic Island: a compact interactive notch at the top of the screen that expands into pages, live activities and widgets.

> **Version 1.0.0 — product baseline.** This repository now contains the product specification, architecture, roadmap and an initial WinUI 3 app scaffold. It is not yet a feature-complete or build-verified release; no installer is published.

## Principles
- Windows 11 first; laptop and single-display use is the initial target.
- Compact when idle; expands on hover or click.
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

## Technology direction
C# + WinUI 3 + Windows App SDK; Win32 APIs for window management; Windows Composition for animation; SQLite for structured data and JSON for preferences. Secrets must use secure Windows storage, never plaintext config.

## Repository
- `src/Notchy.App` — initial Windows application scaffold.
- `docs/PRODUCT_SPEC.md` — feature and behavior specification.
- `docs/ARCHITECTURE.md` — proposed technical architecture.
- `docs/ROADMAP.md` — staged implementation plan.
- Existing screenshots — product references, not assets to copy as UI.

## Build prerequisites
Windows 11 and Visual Studio 2022 with .NET desktop and WinUI/Windows App SDK components. The scaffold has not yet been compiled or runtime-tested on Windows. Build and validate before publishing binaries.

See [Product Spec](docs/PRODUCT_SPEC.md), [Architecture](docs/ARCHITECTURE.md) and [Roadmap](docs/ROADMAP.md).
