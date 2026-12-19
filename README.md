<p align="center"><img src="docs/icon.png" width="112" alt="Cooldown icon"></p>

<h1 align="center">Cooldown</h1>

<p align="center"><b>Keeps your Windows laptop from overheating.</b><br>
Free, by Karan Solanki — from the maker of <a href="https://github.com/303karan-glitch/spotless">Spotless</a>.</p>

<p align="center"><a href="https://github.com/303karan-glitch/cooldown/releases/latest"><b>⬇ Download Cooldown for Windows</b></a> · free · 1.4 MB · Windows 10 and 11</p>

<p align="center"><img src="docs/desktop.png" alt="The Cooldown card on the desktop"></p>

Laptops can get so hot under heavy work or games that everything stops responding, and the only way out is a restart (and whatever you hadn't saved is gone). Cooldown puts the temperature by the clock and gives you one bar to keep it down.

<p>
  <img src="docs/card.png" alt="Cooldown card" width="49%">
  <img src="docs/card-warning.png" alt="Cooldown warning" width="49%">
</p>

## How it works

- **The tray icon shows the temperature.** Black when all is well, white when it's getting close to your warning level, red when it's over.
- **Click it for the bar.** Four stops set the highest your CPU may run, and it never goes above that:

  | Stop | CPU limit | What it means |
  |---|---|---|
  | **Off** | 100% | Full speed with turbo boost. Runs hottest. |
  | **Normal** | 99% | Turbo off. Nearly full speed, much cooler. |
  | **Cool** | 80% | Cooler and quieter. |
  | **Max cool** | 60% | Coolest, slowest. |

- **It warns you, it doesn't decide for you.** If the laptop stays at or above your warning level (88 °C unless you change it) for 30 seconds, the card pops up with a red note and a sound, without taking the keyboard from what you're doing. Slide right to cool down, or ignore it and carry on. It won't nag more than once every 10 minutes unless it gets 4 °C hotter. If it's already on Max cool it tells you to save your work.
- **The menu** — right-click the icon, or click **•••** on the card (or right-click the card) — changes the warning level (80–92 °C), turns "Start with Windows" on or off, opens the log, or exits. Exiting puts the CPU back to full speed.
- **Drag the card** anywhere on the screen; it opens there next time.
- **Open Cooldown again** (Start menu, a dock, or double-click the .exe) and the card comes up.
- Your choice sticks: if Windows or a driver resets the CPU limit, Cooldown puts your level back within a few seconds.

**Using [Spotless](https://github.com/303karan-glitch/spotless)?** Its dock replaces the taskbar, so there's no tray icon to click. Drag `Cooldown.exe` onto the dock: clicking it there opens the card.

## Install

1. Download `Cooldown.exe` from [Releases](../../releases).
2. Put it in a folder of its own (for example `Documents\Cooldown`) and double-click it.

That's all — no installer, no admin rights, nothing else to download (it uses .NET Framework 4, which is part of Windows 10 and 11). It starts with Windows from then on. Its settings (`settings.txt`) and a one-line-a-minute temperature log (`thermal-log.csv`) sit next to the .exe.

**To remove it:** right-click the icon › Exit, then delete the folder. (Untick "Start with Windows" first if you want the start-up entry gone too.)

## Good to know

- The temperature is the hottest of the laptop's ACPI thermal zones, as Windows reports it. On some laptops that's the CPU, on others a sensor near it; either way it rises and falls with the heat.
- The CPU limit is Windows' own "Maximum processor state" power setting (in the plan you're using, plugged in and on battery). Anything below 100% turns turbo boost off, which is where most of the heat comes from.
- Windows 10 or 11.

## Build it yourself

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1
```

Uses the C# compiler that ships with Windows; the result is `Release\Cooldown.exe` (about 1.4 MB, the Fira Sans font is inside it). The source is one file: `src\Cooldown.cs`.

## Say thanks

Cooldown is free. If it saved your work from a frozen laptop, you can [buy me a coffee](https://buymeacoffee.com/allthingssola) ☕ (it's in the app's menu too).

## Licence

Free to use and to share unchanged; not for sale. See [LICENSE.txt](LICENSE.txt). Fira Sans is under the SIL Open Font Licence (`Licences\`).
