# KeyClick

A menu bar app that plays a mechanical-keyboard sound while you type anywhere on the Mac. A Windows port lives in [`windows/`](windows/README.md).

- **Menu bar**: keyboard icon (filled = sounds on, outline = off, `!` = needs keyboard access)
- **Key sounds** toggle (⌘K in the menu), five synthesized sounds (⌘1–⌘5): Clicky, Thock, Typewriter, Soft, Bubble
- Every key clicks, including held-down repeats and modifiers (⇧ ⌘ ⌥ ⌃ fn); Space / Return / Delete / Tab get a deeper "big key" sound
- **Mouse & trackpad clicks** toggle (⌘M) for click sounds
- Lock icon when macOS Secure Input (a password field) hides keystrokes from all apps; the menu names the app holding it
- Volume slider, **Open at login** (on by default after the first launch)

## Requirements
macOS 26+, Swift 6.2+. Needs **Accessibility** access (System Settings → Privacy & Security → Accessibility) to hear keys typed in other apps.

## Build and run
```bash
scripts/build-app.sh --open      # build build/KeyClick.app and launch it
scripts/build-app.sh --install   # copy to /Applications and launch
```
Builds are signed with the Apple Development identity (falls back to ad-hoc), so the Accessibility permission survives rebuilds.
