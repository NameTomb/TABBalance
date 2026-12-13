# TABBalance Editor

A visual editor for [TABBalance](https://github.com/NameTomb/TABBalance), the in-memory stat
mod for **They Are Billions**. One small exe: browse 594 rules, drag sliders, swap presets,
import/export configs, install or uninstall the mod.

![Main window](docs/screens_en/01-all.png)

## Why

Editing TABBalance.cfg by hand means scrolling 590+ lines of rule definitions and guessing
at safe values. This editor parses the file into category → entity → stat, gives every stat
a slider with a step, and writes the file back **line by line**: no reformatting, no lost
comments (re-rendering an untouched file is byte-identical).

## Install

1. Download the latest release zip and unpack it anywhere — **not** into the game folder.
   The game folder should only contain TABBalanceMod.dll and TABBalance.cfg.
2. Run TabBalanceUI.exe. **First run: right-click → Run as administrator.** Installing the
   mod writes TABBalanceMod.dll, TABBalance.cfg and TheyAreBillions.exe.config into the game
   folder, which needs elevation if the game lives under Program Files.
   See first-run-as-administrator.txt in the package.
3. The editor auto-detects the game folder (Steam registry, library folders, running game).
   If it cannot, open Settings and browse to the They Are Billions folder under steamapps.
4. Edit values, click **Save to game**, restart the game.

No installer, no registry writes, nothing to install beyond the .NET Framework 4.x that
ships with Windows.

## Editing values

| Action | Result |
|---|---|
| Drag the slider | Steps through quantised values (life by 10, costs by 5, and so on) |
| **Mouse wheel on the slider track** | Nudge one step; Shift = 10 steps |
| Ctrl + wheel (anywhere on the row) | Nudge one step |
| **Click the number** | Type an exact value, e.g. 777 |
| Up / Down while hovering | Nudge one step, Shift = 10 |
| The undo arrow on the row | Revert that stat to vanilla |

Gold numbers differ from vanilla. The card header shows how many stats in it differ.
The tick marks under each slider are just a ruler.

## Confirming changes

There is no auto-save. As soon as you change anything, a **gold bar appears along the bottom
of the window**:

> ● 12 changes not saved to the game yet — click here to save (or Ctrl+S)

Clicking anywhere on that bar saves. The bottom-right button turns gold and gains a ●, and
the window title shows "● unsaved". After saving the bar disappears and the bottom line
reads "Different from vanilla: N / 594 rules (matches file)".

Reload discards your edits and re-reads the file. Reset all is different: it sets **every**
stat to its vanilla value, which is itself an edit if the file on disk had buffs.

## Presets

Presets are plain cfg files, not recomputed multipliers.

- **Built-in**: the four official presets are embedded at build time.
- **Your own**: cfg files in the preset folder next to the game (or next to the exe) appear
  in the list, tagged custom. Create one with Presets → Save as preset; delete it with
  Delete (built-ins are protected).

## Import / export

- **Export** writes the current config with a three-line comment header (exported-at, by,
  rule count). It is a valid TABBalance.cfg; drop it in the game folder and it works.
- **Import** compares before applying: rules in the file, how many matched, what the file has
  that this build does not (ignored), and what this build has that the file lacks (reset to
  vanilla). Importing an export from an older version tells you exactly what will be lost.
- You can also **drag a .cfg file onto the window**.

## Keyboard

Ctrl+O import, Ctrl+E export, Ctrl+S save to game, Ctrl+P presets.

## Language

The UI follows the system language: Chinese systems get Chinese, everything else gets
English. Force either in Settings → Auto / 中文 / EN; the window restarts to apply.

Entity names and section comments inside the cfg stay as the file has them (the mod's
official cfg is annotated in Chinese), but every entity also shows its game ID such as
Ranger, and stat names plus categories are localised.

## English config file

The package ships TABBalance.en.cfg: English comments, the same 594 rules as the Chinese
cfg, including all 45 zombie-attack rules that the older English package was missing.
Copy it over TABBalance.cfg in the game folder if you want an all-English file — the mod
ignores comments, so this only changes readability.

## Building

    powershell -ExecutionPolicy Bypass -File tools/build.ps1
    python tools/package.py

build.ps1 embeds TABBalanceMod.dll, the default TABBalance.cfg and the four official presets
from the mod project. Re-run it after the mod package changes.

## Tests

| Command | What it checks |
|---|---|
| --selftest | parse, render and preset consistency, counts taken from the file itself |
| --ietest DIR | export to import round trip, plus a diff against an old 592-rule cfg |
| --installtest DIR | install, verify the config injection, uninstall |
| --checkload | which config it resolved, and from where |
| --scenes DIR [--lang en] | offscreen screenshots of every UI state |
| tools/check_portable.py | portable mode and custom-preset discovery |

--scenes drives the UI programmatically (collapse, switch category, apply preset, filter,
search, double-click edit) and writes 01..17 screenshots for regression.

## About code signing

The exe carries author and copyright metadata, but that does not remove the Windows warning.
SmartScreen judges Authenticode signatures and reputation, not the strings inside the file.
Unsigned downloads show "Windows protected your PC" once: click More info, then Run anyway.
A self-signed certificate does not help. Real options are an OV/EV code-signing certificate,
or a free open-source signing service such as SignPath or Certum's open-source certificate.

## Limitations

- Edits numbers only; no gameplay semantics validation (the game clamps what it must).
- No undo stack; use Reload to return to the file state.
- Refuses to write while the game is running (the mod reads the cfg at startup).
- Verified against They Are Billions v1.0.14.29 (64-bit) only.

## License

MIT, see LICENSE. Chinese README: README.zh.md.
