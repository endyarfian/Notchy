# Notchy Roadmap

## Version 1.0.0 — Product baseline
- [x] Product identity and Windows 11 target defined
- [x] Feature inventory documented from reference screenshots
- [x] Hardware Monitor added to widget system
- [x] Initial architecture and implementation roadmap documented
- [ ] Build-verified Windows application
- [ ] Tested installer and stable release

## Phase 1 — Notch Foundation
- [x] WinUI 3 solution and app lifecycle
- [x] Borderless, transparent, topmost notch window (initial implementation)
- [x] Top-center positioning on the primary display
- [x] Compact and expanded visual states
- [x] Hover to expand and delayed collapse
- [x] Click-to-pin expanded state and manual collapse
- [x] Live local clock and date in the notch
- [ ] Smoothly verified transitions on target Windows hardware
- [ ] DPI, multi-monitor and fullscreen handling

## Phase 2 — Dynamic UI Engine
- [x] Initial page registry for Overview, Music, Focus and System
- [x] Basic page navigation in the expanded panel
- [x] Persist the selected page in a local JSON settings file
- [ ] Enable/disable/reorder pages
- [ ] Widget contracts and compact/expanded presentation
- [ ] Settings shell and JSON preferences

## Phase 3 — Windows Integration
- [ ] Startup and fullscreen detection
- [ ] Media session integration
- [ ] Volume/brightness/Caps Lock/input-language HUD
- [ ] Battery, Wi-Fi and Bluetooth status
- [ ] Hardware Monitor: CPU/RAM, then GPU/disk/network where supported

## Phase 4 — Productivity and Media
- [ ] To-do/calendar
- [ ] Pomodoro and water reminders
- [ ] Media controls and lyrics
- [ ] Prayer times and notifications

## Phase 5 — Smart Features
- [ ] Shelf and clipboard history
- [ ] OCR shortcut
- [ ] Ask Notchy provider abstraction
- [ ] External API and local model options
- [ ] Additional widgets

## Phase 6 — Polish and Distribution
- [ ] Appearance and accessibility settings
- [ ] Performance and battery profiling
- [ ] Crash recovery and diagnostics
- [ ] Installer/update strategy and signed release
- [ ] Windows 11 compatibility testing

A phase is complete only after implementation, build verification and manual Windows testing. Documentation does not mean a feature is implemented.
