<p align="center">
  <img src="docs/images/logo-128.png" alt="Maqloub logo: a spatula with a cheeky face" width="110">
</p>

<h1 align="center">Maqloub · مقلوب</h1>

<p align="center">
  <b>Typed on the wrong keyboard layout? Select the text, press one shortcut, and it's fixed.</b><br>
  كتبت على لغة الكيبورد الغلط؟ حدد النص واضغط اختصاراً واحداً ويتصلّح فوراً.
</p>

<p align="center">
  <img src="docs/store/images/store-2-en.png" alt="lvpfh fhguhgl becomes مرحبا بالعالم, and اثممخ صخقمي becomes hello world" width="760">
</p>

Maqloub is a small Windows tray app. When you type a sentence and then notice the keyboard was on the wrong language, press the shortcut (**Ctrl + Shift + Space** by default) and Maqloub replaces the text with what you meant to type, then switches your keyboard to the right language so you can keep going.

It is keyboard-layout correction, not translation: `lvpfh` (typed on an English keyboard) becomes **مرحبا**, because those are the same keys on the Arabic keyboard.

## Features

- **Any two keyboard layouts installed in Windows:** Arabic, English, Turkish, French, Russian, Hebrew, Persian, German and more. An optional third layout is supported too: press the shortcut again to try the next one.
- **No selection needed:** with nothing selected, Maqloub fixes the wrongly typed words at the end of the current line.
- **Undo:** a small notification with an Undo button after each flip, or press the shortcut again to get the exact original text back.
- **Switches the keyboard layout for you** after flipping (optional).
- **Caps Lock mistakes:** `hELLO wORLD` becomes `Hello World`, and Caps Lock is turned off.
- **Excluded apps:** the shortcut turns off inside games or apps that need the same keys.
- **Tells you when it can't help:** Windows doesn't let normal apps change text inside apps running as administrator; Maqloub shows a message instead of failing silently.
- **Pause from the tray**, English and Arabic interface (RTL), starts with Windows.
- **Private:** works fully offline, no account, no analytics. See the [privacy policy](docs/store/privacy-policy.md).

## Screenshots

| English | العربية |
| --- | --- |
| <img src="docs/images/settings-en.png" alt="Maqloub settings window in English" width="360"> | <img src="docs/images/settings-ar.png" alt="Maqloub settings window in Arabic" width="360"> |

After every flip:

<img src="docs/images/undo-toast.png" alt="Notification: Flipped to Arabic (101), with an Undo button" width="360">

## Install

- **Website:** [devseyf.github.io/MaqloubDesktop](https://devseyf.github.io/MaqloubDesktop/) (try it in the browser).
- **Microsoft Store:** [Get Maqloub](https://apps.microsoft.com/detail/9N9MTCRVM8W6) (free).
- **From source:** see [Build](#build) below.

Maqloub needs Windows 10 (1809) or later and at least two keyboard layouts (Settings → Time & language → Language & region).

## How to use

1. Open Maqloub, check the two keyboard layouts and the shortcut, and press **Save**. It moves to the tray, next to the clock.
2. In any app, select the text you typed on the wrong layout (or select nothing to fix the end of the line).
3. Press the shortcut. Done.

Click the tray icon to open the settings again. Right-click it to pause Maqloub or exit.

## Build

Requirements: Windows, the [.NET 10 SDK](https://dotnet.microsoft.com/download).

```powershell
git clone https://github.com/devSeyf/MaqloubDesktop.git
cd MaqloubDesktop
dotnet run --project Maqloub.csproj
dotnet test Maqloub.Tests
```

| Script / tool | What it does |
| --- | --- |
| `build-msix.ps1` | Builds the trimmed MSIX package for the Microsoft Store (`-Architecture x64` or `arm64`). |
| `tools/Maqloub.Snapshots` | Renders the windows, icon and Store images to PNG without showing anything on screen (`-- ui`, `-- icon`, `-- store`). |
| `tools/generate-icons.ps1` | Regenerates the app icon, the `.ico` and every MSIX logo from the artwork. |

Settings are stored in `%APPDATA%\Maqloub`, logs in `%LOCALAPPDATA%\Maqloub\logs` (the log never contains your text).

## Project structure

```text
Models/                 Settings and usage counters
Services/               Hotkey, clipboard, keyboard input, startup, settings, logging
Services/Layouts/       Reads Windows keyboard layouts and converts text between them
Services/Localization/  English and Arabic texts
Views/                  Settings window and notifications
Maqloub.Tests/          Unit tests
packaging/              MSIX manifest and logos
docs/store/             Store listing, privacy policy, Store images
tools/                  Snapshot renderer and icon generator
```

## Feedback

Found a problem or have an idea? Open an [issue](https://github.com/devSeyf/MaqloubDesktop/issues).
