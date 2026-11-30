# Changelog

## 1.0.1 - 2026-11-30

- Refresh the global input hooks during the first minute after login to recover
  when mouse software starts later and intercepts the button.
- Reinstall the hooks whenever settings are saved and applied.
- Extend the input self-test to verify remapping after a hook refresh.

## 1.0.0 - 2026-07-23

- Capture Mouse Back/Mouse 4 globally on Windows.
- Suppress the original Browser Back action.
- Emit Left Shift + F13 with matching press-and-release timing.
- Support Mouse Forward and software-generated Browser Back/Forward sources.
- Provide block-only mode and configurable shortcuts.
- Add notification-area controls and launch-at-login support.
- Add a branded per-user Windows installer and MSI package.
- Add an automated end-to-end input self-test.
