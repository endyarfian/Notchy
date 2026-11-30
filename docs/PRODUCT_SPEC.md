# Notchy — Product Specification

**Version:** 1.0.0  
**Target:** Windows 11 desktop/laptop

## Product definition
Notchy is a lightweight desktop companion built around a persistent compact top-center notch. It provides glanceable system information and quick access to media, productivity tools and configurable widgets. The Nusa screenshots in this repository are feature references only; Notchy will have its own visual identity, interaction design and implementation.

## Core interaction
- **Compact:** small pill/notch at the top edge showing selected information.
- **Expanded:** larger surface opened by hover or click, controlled by settings.
- **Pages:** enabled pages can be reordered and navigated.
- **Dismissal:** return to compact state when interaction ends, subject to interaction mode.
- **Display:** select target monitor; initial validation focuses on one display.
- **Fullscreen:** optional auto-hide when a full-screen app is detected.

## Settings
### General
Start with Windows; scale Auto/100/115/130/150%; minimal mode; mascot; date/time; reminder sounds; hide in fullscreen.

### Display
Optional ring beside clock; Auto/Water/To-do/Off ring modes; monitor selection.

### Pages and appearance
Enable/disable and reorder pages; Classic (attached) and Floating styles; glass effect/tint; hover/click activation; page icons; animation speed and motion settings.

## Planned modules
- **Media:** media session information and controls; optional LRCLIB lyrics and configurable early display offset.
- **Widgets:** weekly calendar, next prayer, water progress, focus today, world clock, battery, moon phase, countdown; choose left/right glance widgets.
- **Hardware Monitor:** CPU and RAM first-class; GPU, disk, network, frequency and temperature only where hardware/driver exposes reliable readings. Missing metrics display unavailable, never fabricated.
- **Ask Notchy:** configurable global shortcut; external provider abstraction and future local-model provider. Store credentials securely and disclose external data flow.
- **To-do/calendar:** reminders, snooze, week start, default view, optional user-provided ICS URL. OAuth integrations need separate consent/security design.
- **Pomodoro:** configurable focus/short/long break durations and persistent session state.
- **Water:** daily goal, bottle size, active hours, progress and reset.
- **Prayer:** location, Indonesian Kemenag calculation default, prayer alerts, optional pre-alert/sound/media pause, per-prayer adjustments.
- **Shelf:** clipboard history/retention and optional OCR shortcut with user consent.
- **HUD/popups:** volume, brightness, Caps Lock, input language, battery, Wi-Fi and Bluetooth headset.

## Privacy and reliability
Personal data stays local by default. Network integrations are opt-in. API keys/tokens are never committed or stored in plaintext. Background tasks recover after sleep/resume and restart. The notch should not steal focus during ordinary glance interactions. Users can disable startup and exit cleanly.

## Stable release gates
A public stable release requires a Windows build, startup/shutdown checks, display/DPI and fullscreen tests, accessibility review, and installer/update validation. The 1.0.0 repository baseline documents product direction; it does not claim these gates have passed.
