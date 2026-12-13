# TABBalance — Stat Editor for They Are Billions

A lightweight, config-driven stat editor for **They Are Billions v1.0.14.29 (64-bit)**.

No file replacement, no save editing — values are rewritten in memory at startup,
and re-applied automatically after loading a save or starting a new game.

> **版本说明**：v2.0 是一次过渡发布的版本号，已废弃。从本版起统一使用 v1.x，
> 与"只做缺陷修复、参数补全"的定位保持一致。当前版本 **v1.2**，后续按 1.3、1.4 递增。

## What it does

- **594 tunable values** covering units, buildings, zombies, attack commands and research.
- Ships with **4 presets**: vanilla, small player buff, large player buff, small zombie buff.
- **Pure in-memory edits** — does not touch `ZXRules.dat`, the exe, or your saves.
- **Self-healing**: the game recalculates values when loading a save; the mod detects
  that and writes the configured values back within 0.5 s.
- **Co-op aware**: works alongside TABCoopMod; both players must use the same config
  (the log prints a `fingerprint` you can compare).
- Simple text config: one line per value, with Chinese comments.

## Install

1. Download from Releases: `TABBalance_v1.2_CH.zip` (Chinese) or `TABBalance_v1.2_EN.zip` (English).
2. Extract it anywhere, then run `install.cmd` (or `install.ps1`).
   The installer finds your Steam library automatically.
3. Launch the game from Steam.

If you prefer manual install:

- copy `TABBalanceMod.dll` and `TABBalance.cfg` next to `TheyAreBillions.exe`;
- edit `TheyAreBillions.exe.config`:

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

## Verify it is working

Open `TABBalance.log` in the game folder. You should see:

```
apply finished: 20 changed, 552 already at target value, 147/147 ids matched
```

After loading a save you will also see:

```
verify: restored 20 values that were reset by the game
```

## Presets

`presets/` contains four ready-to-use configs:

| File | Effect |
|---|---|
| TABBalance.cfg (vanilla) | vanilla values |
| TABBalance.cfg (small player buff) | player costs -10%, HP +10%, damage +10% |
| TABBalance.cfg (large player buff) | player costs -30%, HP +30%, damage +25% |
| TABBalance.cfg (zombie buff) | zombie HP +15%, armor +0.05, damage +10% |

Copy one over `TABBalance.cfg` in the game folder and restart.

## Compatibility

- They Are Billions **v1.0.14.29** only.
- Works with **TABCoopMod** (chained AppDomainManager). Same config required on both sides.
- Do **not** combine with mods that replace `ZXRules.dat` — values will conflict.

## Notes

- Units/buildings already on the map when you load a save keep their saved stats;
  only newly built ones use the new values.
- The mod writes `TABBalance.log` in the game folder.

## License

MIT.
