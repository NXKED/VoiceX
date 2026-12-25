<p align="center"><img src="docs/icon.png" width="112" alt="VoiceX icon"></p>

# VoiceX

A volume popup with style for Windows 10 and 11. It works with **Voicemeeter**, whose volume the normal Windows popup does not show, and with the **normal Windows volume**.

<p align="center"><img src="docs/notch-2.gif" width="500" alt="Notch 2 pops up, follows the volume and shrinks away again"></p>

| | |
|---|---|
| ![Cyberpunk + pixel art](docs/cyberpunk-city.gif) | ![Farm seasons](docs/farm-seasons.gif) |
| ![Neon highway](docs/neon-highway.gif) | ![Neon](docs/neon.gif) |

## Features

- 12 designs, from a plain Windows 11 look to pixel art, cyberpunk, notch and farm
- **Simplistic** mode: every design as one slim bar
- Volume as decibels, percent or steps, or [no number at all](#just-the-bar)
- Live taskbar icon in four styles
- Colors, size, position, opacity and duration can be changed, with a live preview
- One small file, nothing to install

## Just the bar

Want it even cleaner? In the settings, turn on **Simplistic** and set **Show volume as** to **No number, bar only**. The name, the number and the decoration disappear, and only the icon and the bar stay:

![Slim bars without numbers](docs/no-numbers.png)

## All designs

Normal on the left, Simplistic on the right:

![All designs, normal and simplistic](docs/designs.png)

## Taskbar icon

The icon next to the clock always shows the current volume. Pick a style in the settings under **Taskbar icon**:

![Taskbar icon styles](docs/taskbar-icons.png)

## Install

1. Download `VoiceX.exe` from the **Releases** section of this page and put it in a folder where it can stay.
2. Start it. Windows may show "Windows protected your PC", because the file is not signed. Click **More info**, then **Run anyway**. If you prefer, [build it yourself](#build-it-yourself).
3. Windows 11 hides new taskbar icons behind the **^** arrow. Drag the VoiceX icon out to keep it visible.

Click the icon to show the popup, double-click it for the settings, right-click it for the menu.

## With or without Voicemeeter

| | With Voicemeeter | Without Voicemeeter |
|---|---|---|
| Shows | the fader you choose (A1 by default) | the volume of the default playback device |
| Volume keys | turn on *Hook Volume Keys* in the Voicemeeter menu | handled by VoiceX, so the Windows popup stays away |

VoiceX picks the right one by itself. You can change it in the settings under **Volume of**.

If you turn off **Replace the Windows volume popup**, Windows handles the keys as usual and you see both popups.

## Good to know

- VoiceX has no network code: no updates, no tracking.
- It only reads from Voicemeeter and never changes your mixer.
- Without Voicemeeter, it changes the Windows volume only when you press the volume keys.
- Games in exclusive fullscreen can cover the popup. Borderless or windowed mode avoids that.
- Settings are stored in `%APPDATA%\VoiceX\settings.ini`.

**Remove it:** turn off "Start with Windows" in the settings, choose Exit in the menu, then delete `VoiceX.exe` and `%APPDATA%\VoiceX`.

## Build it yourself

Download the source and double-click `build.cmd`. It uses the C# compiler that is part of Windows, so you don't need Visual Studio or any packages.

| File | Content |
|---|---|
| `Program.cs`, `TrayArt.cs` | start, taskbar icon, menu |
| `Voicemeeter.cs`, `WindowsVolume.cs` | where the volume comes from |
| `Popup.cs` | the popup window and its animation |
| `Designs*.cs`, `Pixels.cs` | the designs |
| `SettingsForm.cs`, `Config.cs` | settings |

---

VoiceX is an independent project. It is not affiliated with or endorsed by VB-Audio (Voicemeeter) or Microsoft.
