TABBalance — Stat Editor for They Are Billions
================================================
Version 2.0 | Game version 1.0.14.29 (64-bit) | Windows / .NET Framework 4.6

> **版本说明**：v2.0 是一次过渡发布的版本号，已废弃。从本版起统一使用 v1.x，
> 与"只做缺陷修复、参数补全"的定位保持一致。当前版本 **v1.2**，后续按 1.3、1.4 递增。

1. What it does
------------------------------------------------
TABBalance edits unit, building, zombie, attack and research values
in memory while the game runs. Nothing on disk is modified: the exe,
the saves and ZXRules.dat stay untouched.

It ships with 594 tunable values and 4 presets. You can make the game
easier for new players, harder for veterans, or nerf the zombies -
your choice, one line per value.

2. Install
------------------------------------------------
Method A (recommended)
  1. Quit the game completely.
  2. Download TABBalance_v1.2_CH.zip and extract it anywhere.
  3. Run install.cmd from the extracted folder.
  4. Launch the game from Steam.

Method B (command line)
  powershell -ExecutionPolicy Bypass -File .\install.ps1
  If the game folder is not found automatically:
  ... -GameDir "D:\SteamLibrary\steamapps\common\They Are Billions"

Method C (manual)
  1. Copy TABBalanceMod.dll and TABBalance.cfg next to TheyAreBillions.exe.
  2. Edit TheyAreBillions.exe.config and add:

```xml
<?xml version="1.0" encoding="utf-8"?>
<configuration>
  <startup>
    <supportedRuntime version="v4.0" sku=".NETFramework,Version=v4.6" />
  </startup>
  <runtime>
    <appDomainManagerAssembly value="TABBalanceMod, Version=1.2.0.0, Culture=neutral, PublicKeyToken=null" />
    <appDomainManagerType value="TABBalance.ModAppDomainManager" />
  </runtime>
</configuration>
```

  3. Save and launch the game.

3. Verify it works
------------------------------------------------
Open TABBalance.log in the game folder. You should see:

  apply finished: 20 changed, 552 already at target value, 147/147 ids matched

After loading a save or starting a new game you will also see:

  verify: restored 20 values that were reset by the game

Both lines together mean the mod is active. If not, see section 8.

4. Changing values
------------------------------------------------
The config is TABBalance.cfg in the game folder, one rule per line
(you can also search for "TABBalance.cfg" in the Steam game files):

  Ranger.GoldCost = 90             # Ranger - cost (gold) | vanilla 120

- Change the number after the equals sign, then restart the game.
- To restore one value, set it back to the "vanilla" number in the comment.
- Everything after # is a comment; it does not affect parsing.
- Global multipliers (add your own, none by default):
      *.GoldCost *= 0.9          all costs -10%
      *.Life *= 1.1              all HP +10%

The file has 5 sections: Units / Buildings / Zombies / Attack commands /
Research. Entries are grouped by build order; related items (wood wall,
stone wall) sit next to each other. A star (★) marks the 20 values that
are enabled by default.

To dump all current values: create an empty file TABBalance.dump in the
game folder, launch the game, and read TABBalance_dump.tsv.

5. Presets
------------------------------------------------
The presets folder contains four ready-to-use configs:

| File | Effect |
|---|---|
| TABBalance.cfg (vanilla)        | original values |
| TABBalance.cfg (small player buff) | player costs -10%, HP +10%, damage +10% |
| TABBalance.cfg (large player buff) | player costs -30%, HP +30%, damage +25% |
| TABBalance.cfg (zombie buff)    | zombie HP +15%, armor +0.05, damage +10% |

Copy one over TABBalance.cfg in the game folder and restart.

6. Compatibility
------------------------------------------------
- Works with TABCoopMod (chained AppDomainManager, all its Harmony
  patches still apply). Both players must use the same TABBalance.cfg:
  compare the "fingerprint" line in each player's log.
- Do not combine with mods that replace ZXRules.dat - values conflict.
- Steam "Verify integrity of game files" restores TheyAreBillions.exe.config;
  re-run install.ps1 afterwards.

7. Uninstall
------------------------------------------------
Run uninstall.cmd, or:
  powershell -ExecutionPolicy Bypass -File .\uninstall.ps1
It removes the mod files and restores the original TheyAreBillions.exe.config.

8. Troubleshooting
------------------------------------------------
1. Black screen / crash on start
   Check the end of TABBalance.log. Delete TABBalanceMod.dll and restore
   TheyAreBillions.exe.config to revert.
2. Log says "type ZX.ZXDefaultParams not found"
   Wrong game version - this build targets 1.0.14.29.
3. Values do not change
   - make sure the line is not commented out with #;
   - make sure there is no TABBalance.off file in the game folder;
   - after loading a save wait a second and check for "verify: restored".
4. Co-op desync
   Compare the "fingerprint" line in both logs - they must be identical.
5. Antivirus warning
   The mod is a plain .NET DLL loaded through the game's own config.
   Whitelist the game folder if needed.

9. How it works
------------------------------------------------
TheyAreBillions.exe.config supports appDomainManagerAssembly, which lets
the CLR load a custom AppDomainManager at startup. TABBalance uses that
hook to wait for ZXDefaultParams (the game's stat table, about 626 entries)
to finish loading, then rewrites the configured properties by reflection.

A watchdog re-checks every 0.5 s: when the game recalculates values after
a save load or a new game, the mod writes them back. Values equal to the
vanilla number are skipped, so an unmodified config changes nothing.

The whole thing is a single DLL plus a text config. No Harmony, no file
patching, no save editing.

10. Files
------------------------------------------------
  TABBalanceMod.dll    the mod (about 19 KB)
  TABBalance.cfg       594 values with comments
  TABBalance.cfg (presets)  four ready-to-use configs
  install.ps1 / uninstall.ps1 / *.cmd
  USAGE.md             this document
  README.md            short overview

License: MIT.
