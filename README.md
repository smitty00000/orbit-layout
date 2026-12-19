# Orbit Layout · beta

[Русский](README.ru.md) · [Română](README.ro.md) · **English**

A small Windows tray utility that fixes text typed with the wrong keyboard layout. Press **Right Shift three times** to convert the continuously typed fragment and switch the input layout.

`ghbdtn vbh` → `привет мир`

## Download and use

Download the ZIP from this repository's **Releases**, extract it into a permanent folder, then run `OrbitLayout.exe`. The blue **Я** icon appears in the notification area; Windows may hide it under the arrow. The current interface is in Russian.

Type normally. If the layout is wrong, release the keys and tap **Right Shift three times**, with no more than about half a second between taps. Multiple words, spaces and punctuation are included. Repeating the gesture converts the tracked fragment again.

- Russian → English (US).
- English → Russian.
- Romanian → Russian. Russian always switches back to English, not Romanian.

Windows 10/11 and .NET Framework 4.8 are required. Layout correction works offline; optional update checks use GitHub. The beta executable is not digitally signed.

## Recovery and diagnostics

Orbit Layout now restarts after an unexpected exit. Task Manager shows two OrbitLayout.exe processes. The second monitors the first and does not handle keyboard input. Choose **Выход** (Exit) in the tray menu to stop both.

The EXE includes the “Я” icon. **Открыть журнал** (Open log) shows starts, exits and errors. Typed text, keystrokes and clipboard contents are excluded.

Recovery stops after two attempts. The counter resets after 10 minutes of continuous operation. No restart occurs while paused or after a normal exit. The local log is stored in **%LOCALAPPDATA%\Orbit Layout\OrbitLayout.log**.

## ЯR · 1.5.4 beta

Oleg designed the new “ЯR” icon. Orbit Layout periodically reconnects its input handlers during typing breaks. If tapping Right Shift three times has no effect, choose **Восстановить обработку клавиш** (Reconnect input) in the tray menu and retype the word.

Correction worked in Chrome over Radmin after launching directly as administrator. The cause of the issue observed with Task Scheduler is still unknown.

## Radmin

Tested with Radmin. You can now correct text in a remote session by pressing Right Shift three times.

In **Preferences / Настройки**, select **Разрешить программный ввод (Radmin и другие программы)** and click **Применить** (Apply). This option is off by default. Windows also marks keystrokes simulated by other programs this way, so enable it only when needed.

## Startup and administrator mode

Right-click the tray icon → **Preferences / Настройки…** → enable **Запускать вместе с Windows** (start with Windows). For elevated applications such as an administrator instance of FAR, also enable **С правами администратора (для FAR)**. Click **Применить** (Apply).

Windows may ask for administrator approval during setup. Elevated startup uses a scheduled task for the current user, starting about three seconds after sign-in. It does not store a password. Subsequent sign-ins do not require a manual restart or a new elevation prompt. This does not elevate an already running instance: use **Перезапустить от администратора…** once if needed for the current session.

Changing these preferences only manages this utility's `OrbitLayout-<user SID>` task and `OrbitLayout` value in the current user's Windows Run registry key. Disable startup and apply before deleting or moving the program; after moving it, apply the settings from the new location.

## What text is tracked?

The utility tracks a continuous fragment typed in the current field, up to 12,000 characters. Ordinary Backspace updates it. Clicking, scrolling, moving the caret, Delete, Enter, Tab, Escape, function keys, most Ctrl/Alt/Win shortcuts, and changes of field reset it. Text entered before launch or pasted from elsewhere is not tracked. Allow about half a second after focusing a new field before typing.

Before replacement, the nearby text is copied and checked against the tracked input. A mismatch cancels the operation. Do not type or move the mouse while replacement is happening, usually around a second. Formatting and undo behavior depend on the editor; undo does not switch the layout back.

FAR Manager 3 has a separate replacement path for its command line, editor and input dialogs. The utility does not send Ctrl+U, which would swap panels. Fast find started with Alt+letter is handled separately. If FAR rejected characters because no filename matched, conversion may be cancelled. Plugins and custom macros can change compatibility.

## Privacy and limitations

The program uses global keyboard and mouse hooks while running. Tracked input is kept in memory, not written to a text log or sent over a network. **It temporarily uses the clipboard** for verification and, in FAR, insertion, then attempts to restore its contents. Clipboard history and third-party clipboard managers may retain these intermediate copies. Newer clipboard contents are not deliberately overwritten during restoration. Unsupported formats or a busy clipboard can cancel an operation. OLE bookkeeping formats are not restored as user data.

Password fields are skipped when Windows/UI Automation identifies them. Detection is **not guaranteed in every application**, particularly console or custom controls. Pause or exit the utility before sensitive input when in doubt. The tray menu has **Приостановить** (Pause) and **Выход** (Exit); Exit removes the hooks.

IME, Alt codes, AltGr, dead keys, remote desktops, other terminals, autocomplete and custom input controls are not fully supported. An ordinary process cannot send input to a higher-privilege application. Use elevated mode only when you need it.

## Beta status and validation

This is an early public beta, derived from a privately tested Windows utility. Long-term stability and compatibility across machines remain under evaluation. The latest clipboard change removes `OleFlushClipboard` from restoration after a native crash was observed in the earlier implementation. It is not a guarantee that all possible crashes have been eliminated.

The private baseline was checked in standard Windows TextBox controls and FAR Manager 3.0.6542 x64. Clipboard regression checks cover repeated text/multi-format/image restoration and preservation of newer clipboard contents. Tests are not a certification of every editor or clipboard format. See [CHANGELOG.md](CHANGELOG.md).

## Build and tests

Run in PowerShell from the source folder:

```powershell
.\build.ps1
.\test.ps1
```

The scripts use the .NET Framework compiler supplied with Windows; output goes to `dist/`. No NuGet packages are required. The default test only checks layout mapping and fragment tracking; it does not install startup entries or send text to other applications.

`test.ps1 -Clipboard` additionally runs clipboard stress tests. Run this **only in a disposable Windows test session**: it writes many clipboard entries, may affect clipboard history, and only attempts to restore the original contents. It does not automate your editor.

Run `package.ps1` to create the release ZIP and SHA-256 checksum in `dist/`.

## Reports and contributions

Open an issue with the Windows version, application and version, source/target layouts, elevation mode, and reproduction steps. Use sample text; do not include passwords, private clipboard content or unredacted crash dumps. If the program closes, the Application log in Windows Event Viewer may identify the faulting module.

Developed with AI assistance. Contributions are welcome. Licensed under [MIT](LICENSE).

## Optional GitHub updates (1.5 beta)

In Preferences, enable **Разрешить проверку обновлений на GitHub** and click **Применить**. Checks are off by default. When enabled, the utility checks this repository at startup and daily, including published beta releases. Open **Обновления…** from the tray menu to check manually or install an offered version with **Обновить**. Installation never starts just because a check found an update.

The update replaces only OrbitLayout.exe, retaining the install path and startup preferences. ZIP SHA-256, an API digest when supplied, and executable product/version are checked. The previous executable remains as OrbitLayout.exe.previous.exe; if the new runtime does not acknowledge startup, the helper restores and launches the previous version. Startup confirmation is not a long-term stability test. Close the app before manually restoring that backup over OrbitLayout.exe. Protected install folders may require restarting the app as administrator first.

With permission enabled, the app sends ordinary HTTPS requests to GitHub (including IP address and a User-Agent containing the app version). Typed text and clipboard data are not included. The checksum is an integrity check, not an independent publisher signature: updates trust this GitHub account and its releases. Disabling the checkbox and applying stops background checks. Layout correction itself works offline.

Preferences also includes About: idea and testing by Oleg; programming by Orbit (ChatGPT, OpenAI).