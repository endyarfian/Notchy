# Proposed Architecture

## Technology baseline
- C# and WinUI 3 on Windows App SDK.
- Win32 interop/AppWindow for placement, z-order, hit testing and monitor awareness.
- Windows Composition for animation.
- SQLite for structured records; JSON for non-sensitive preferences.
- Windows Credential Manager or DPAPI-backed storage for secrets.
- Structured local logs with rotation and privacy-conscious defaults.

## Suggested solution boundaries
```text
Notchy/
├── src/Notchy.App/
│   ├── App.xaml
│   ├── App.xaml.cs
│   ├── MainWindow.xaml
│   └── MainWindow.xaml.cs
├── docs/
├── reference/
└── README.md
```

Current Phase 2 implementation adds a lightweight page registry for Overview, Music, Focus and System. The selected page is persisted as JSON under the user's LocalAppData\\Notchy folder. This is an initial navigation foundation; configurable page ordering, enable/disable controls, and widget contracts are still pending.\n\nAs the codebase grows, split into:
- **Notchy.Core:** domain models, settings contracts and page/widget abstractions.
- **Notchy.Platform.Windows:** Win32, monitor, media session, power and system integrations.
- **Notchy.Features:** media, productivity, prayer, shelf and hardware-monitor modules.
- **Notchy.Storage:** SQLite repositories, migrations and preference persistence.
- **Notchy.App:** WinUI composition root, notch surface, settings and navigation.

## Runtime model
1. A lightweight shell owns the compact/expanded notch window.
2. A page registry exposes enabled modules and navigation metadata.
3. Widgets publish view models; the shell chooses compact glance content.
4. Background services publish updates through observable state and cancellation-aware loops.
5. Modules depend on interfaces, not directly on the window or UI framework.
6. Settings/data are persisted behind repository abstractions.

## Window requirements
- The Phase 1 shell uses a borderless Win32 popup window with a transparent DWM client frame.
- The classic notch is flush with the top edge, centered on the primary display and kept topmost.
- Compact mode uses a 460 x 54 surface; expanded mode uses a 580 x 246 surface.
- The initial implementation hides the taskbar/Alt+Tab entry using the tool-window extended style.
- Hover expands the panel; leaving the window starts a short delayed collapse. Clicking the header toggles a pinned expanded state; the panel also exposes Keep open/Unpin and Collapse actions.
- The clock and date are local system time. They are presentation only; no external data is fabricated.
- Primary-display placement is an initial milestone only. DPI-aware sizing, monitor selection, display changes, fullscreen behavior, focus policy and interactive hit-test regions remain follow-up work.
- Avoid permanently stealing keyboard focus; topmost must not mean modal.

## Hardware monitoring
Prefer documented Windows counters/APIs. Do not assume every laptop exposes CPU/GPU temperature. Optional vendor-specific providers require separate evaluation. Poll slowly, cache readings and release native resources deterministically.

## Engineering rules
Keep UI-thread work short. Use cancellation tokens for long-running services. Avoid over-polling. Keep modules testable. Add tests for calculations, scheduling and persistence. Never commit credentials, private calendar URLs or personal location data.
