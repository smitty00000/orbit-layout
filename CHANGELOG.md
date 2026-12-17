# Changelog

## 1.3.1-beta.1 — first public beta

- Portable source and PowerShell build, test and packaging scripts.
- Documentation in English, Russian and Romanian; the application UI remains Russian.
- Removed private-machine installation helpers, paths, crash reports and interactive FAR test fixtures from the public source.
- Mapping self-test does not install input hooks or send keystrokes.
- Includes the native clipboard restoration introduced in private version 1.3, replacing the failing `OleFlushClipboard` restoration path.
- Retains FAR-specific replacement without the panel-swapping Ctrl+U shortcut.
- Optional normal or elevated per-user startup, configured explicitly in Preferences.

Long-term stability is still being evaluated. Existing validation is limited to the documented environments; no universal editor or password-field compatibility is claimed.
