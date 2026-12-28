# Changelog

## 1.5.6-beta.1

Orbit Layout now corrects text without using the clipboard. If it cannot verify the text before the cursor, it cancels the replacement. It no longer polls the active field while idle.

Tested in a standard Windows text box, Chrome and the FAR command line. In the classic FAR console, the entire fragment must be visible on one line.

Includes the local 1.5.5 idle CPU improvements. The recovery process now waits for an exit signal.

## 1.5.4-beta.1 — input recovery and new icon

- Renew keyboard and mouse hooks during typing breaks and after interface stalls. Add a manual reconnect command to the tray menu.
- Include Oleg’s mirrored ЯR icon at eight sizes. The built-in updater replaces only the EXE. Shortcuts pointing to a separate ICO may still show the old icon.
- The issue observed after a scheduled launch remains under investigation.

## 1.5.3-beta.1 — recovery and diagnostics

- Add a second process to restart the tray utility after unexpected exits, with a two-retry limit. Pause, normal exit and planned updates suppress recovery.
- Add a local diagnostic log with one rotated backup at 256 KiB. Open it from the tray menu.
- Embed the tray icon in the executable at eight sizes and include the ICO in the Windows ZIP.

## 1.5.2-beta.1 — input field checks

- Recheck the current field on triple Right Shift and retry temporary Windows accessibility failures. Ignore outdated results after focus changes.
- Distinguish password fields from unknown fields. Both block conversion.
- Fix polling across Windows tick counter rollover. Include a local Chrome test page in the ZIP.

## 1.5.1-beta.3 — Radmin

- Add an opt-in Preferences setting for simulated keystrokes, including Radmin. It is off by default.
- Continue to ignore Orbit Layout’s own input and events marked as injected from a lower integrity process.
- Verified triple Right Shift in a live Radmin session.

## 1.5.1-beta.2 — wait for firewall approval

- Retry transient connection failures within a shared 30-second deadline for each network stage, including immediate firewall denials.
- Show the installer countdown and Cancel button while waiting for GitHub access.
- Do not retry HTTP rejections, certificate failures or invalid packages. Firewall rules remain under user control.
- Tested transient denial followed by success, cancellation, a measured 30000 ms persistent-denial limit, actual GitHub downloads, checksum validation and rollback.
- Same fix as locally installed 1.5.1-beta.1; beta.2 allows testing delivery from GitHub.


## 1.5.0-beta.2 — update delivery test

- Small visible change: About now says 'Made together to make typing easier' in Russian.
- First public release containing the optional GitHub update checker and About from locally tested 1.5.0-beta.1.
- Checks are disabled by default. When enabled, check at startup and daily; installation requires clicking Update.
- Verify ZIP checksums and executable version, retain the previous executable, and roll back if the new runtime does not acknowledge launch.
- Network/checksum validation and isolated install, startup and rollback regression checks passed locally. Delivery through a real published release is being tested with this beta.



## 1.4.1-beta.1 — Explorer folder name input

- Determine password state synchronously for standard Win32 Edit controls, including Explorer folder rename fields, so early characters are not dropped while waiting for asynchronous UI Automation.
- Keep standard password Edit controls excluded through ES_PASSWORD; other controls retain the existing asynchronous check.
- Checked Explorer new-folder naming, F2 rename, and continued typing. Focus-switch regression covers immediate typing in both directions and exclusion of password input.
- Keystrokes sent before the rename field itself appears remain unsupported; mismatched text cancels replacement.


## 1.4.0-beta.1 — focused input layout fix

- Request input-language changes through the focused field, with a top-level fallback and verification of the actual input-thread layout.
- Keep the tracked fragment across modifier release events during conversion, so continued typing and repeated correction work.
- Show a notice if an application does not accept the layout change.
- Preserve the separate FAR conversion and layout-switch path.
- Verified both directions and continued physical-key typing in a Windows TextBox. Chrome interactive validation was not completed; FAR was not retested for this update.


## 1.3.1-beta.1 — first public beta

- Portable source and PowerShell build, test and packaging scripts.
- Documentation in English, Russian and Romanian; the application UI remains Russian.
- Removed private-machine installation helpers, paths, crash reports and interactive FAR test fixtures from the public source.
- Mapping self-test does not install input hooks or send keystrokes.
- Includes the native clipboard restoration introduced in private version 1.3, replacing the failing `OleFlushClipboard` restoration path.
- Retains FAR-specific replacement without the panel-swapping Ctrl+U shortcut.
- Optional normal or elevated per-user startup, configured explicitly in Preferences.

Long-term stability is still being evaluated. Existing validation is limited to the documented environments; no universal editor or password-field compatibility is claimed.
