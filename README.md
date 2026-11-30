# CGNiksCustomResources for Quest

CGNik's CGNiksCustomResources v2, built for the Quest client: Annealed Glass in eleven kinds and the Glass Sheet.

Original: https://github.com/CG-Nik/CGNiksCustomResources

## Install

Headset: put these in the headset's Mods folder, or take them from the Download board:

- `CGNiksCustomResources.dll` (this build)
- `SyncLib.dll`, the Quest build of MrDuckTheFifth's SyncLib
- `MateriaLib-Quest.dll`, Circl's own Quest build of MateriaLib, from the v1.4.1 release of https://github.com/Circl-NoE/ATTMateriaLib
- `CustomRecipesAPI.dll`, the Quest build of CGNik's CustomRecipesAPI, 1.1.0 or newer

```
/sdcard/Android/data/com.Alta.ATownshipTale/files/MelonLoader/com.Alta.ATownshipTale/Mods/
```

Server: CGNik's own PC `CGNiksCustomResources.dll` v2 with `SyncLib.dll`, `MateriaLib.dll`, `CustomDistributionAPI.dll` v4 and `CustomRecipesAPI.dll` v13, as always. A Quest is never a server, so this build is the player side only. CustomDistributionAPI is not needed on a headset.

## What the player's side does

The server smelts the glass, breaks it and decides where it turns up. The headset needs to know the twelve items, their glass looks, the sheet's glyph, the Glass Sheet Mould and the smelter's sandstone slot, so it can draw and hold them.

One Sandstone smelts into one Annealed Glass. Three Sandstone and one ingot smelt into three of that ingot's glass.

| Glass | Ingot | Material |
|---|---|---|
| Annealed Glass | none | 61460 |
| Copper Annealed Glass | Copper | 61461 |
| Iron Annealed Glass | Iron | 61462 |
| Gold Annealed Glass | Gold | 61463 |
| Silver Annealed Glass | Silver | 61464 |
| Mythril Annealed Glass | Mythril | 61465 |
| Red Iron Annealed Glass | Red Iron | 61466 |
| White Gold Annealed Glass | White Gold | 61467 |
| Carsi Annealed Glass | Carsi | 61468 |
| Orchi Annealed Glass | Orchi | 61469 |
| Evinon Steel Annealed Glass | Evinon Steel | 61470 |

Pressing the Glass Sheet Mould (62301) makes the Glass Sheet. Other mods can add glass with `AddGlass` and the three `SetUpGlassRecipes` events, the same as on PC.

## Differences from the PC DLL

| PC v2 | Quest build |
|---|---|
| Builds the glass break sound into each item as a UnityEvent, by reflection | IL2CPP has no such reflection: when the server says one of these items broke, the build plays Glass Break at it, the same call |
| Loads its asset bundles from the DLL for Windows | The same bundles marked for Android, the glyph picture unpacked so the headset can read it; loaded through SyncLib, which reads the bundle's Workshop settings |
| Adds the glass to distributions and a loot table with CustomDistributionAPI | Left out: only a server rolls them |
| Sets up its components each time it runs | SyncLib for Quest runs it again on every server join, so components are added once per item and the recipes once per session |
| | The game's Glass look may load after MateriaLib sets the materials up: the looks wait for the first server, and a log line says so |

## Building

`build.ps1` turns CGNik's bundles in `res\pc\` into the Android ones in `res\android\` with `tools\questbundle`, then builds the Quest DLL into `build\`.

Put LemonLoader's `net8` folder and its generated `Il2CppAssemblies` in `lemon\`, `AssetsTools.NET.dll` from the PC game's `MelonLoader\net35` folder in `lemon\net35\`, and the Quest builds of `SyncLib.dll`, `MateriaLib-Quest.dll` and `CustomRecipesAPI.dll` in `lib\`.

## Credits

CGNiksCustomResources and its asset bundles are by CGNik, under the MIT licence. SyncLib is by MrDuckTheFifth, MateriaLib by Circl, AssetsTools.NET by nesrak1 (MIT). Quest port by Shadow.

This is an unofficial, fan made mod for A Township Tale. It is not affiliated with or endorsed by the owners or developers of A Township Tale.
