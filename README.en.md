# Extended Hotbar

[Deutsch](README.md) | **English**

Ten active skill slots, a separate basic attack and three item slots for Dungeon Settlers.

**Version 1.0.6 for BepInEx, for game version DS_B.0.4.42.**

## Downloads

| Loader | Mod package |
| --- | --- |
| BepInEx | [Extended-Hotbar-BepInEx-1.0.6.zip](https://github.com/Fre-yin/DNST-Extended-Hotbar/releases/download/v1.0.6/Extended-Hotbar-BepInEx-1.0.6.zip) |

The link goes directly to the mod ZIP. Automatically generated source-code archives are not installation packages.

From 1.0.3 on there is only the BepInEx build. For MelonLoader, [Extended-Hotbar-1.0.2.zip](https://github.com/Fre-yin/DNST-Extended-Hotbar/releases/download/v1.0.2/Extended-Hotbar-1.0.2.zip) remains the last version. It runs only on DS_B.0.4.29 and is no longer maintained.

## Requirements and installation

- Windows x64 and Dungeon Settlers **Steam build 27594528 (DS_B.0.4.42)**. For DS_B.0.4.41, use [1.0.4](https://github.com/Fre-yin/DNST-Extended-Hotbar/releases/tag/v1.0.4); for DS_B.0.4.29, use [1.0.3](https://github.com/Fre-yin/DNST-Extended-Hotbar/releases/tag/v1.0.3); for DS_B.0.4.23, use 1.0.1. On a newer game build the Hotbar checks itself at the start and loads when everything still fits. Otherwise it disables itself with a warning.
- Separately installed **BepInEx 6 Unity IL2CPP x64**, tested with **6.0.0-be.788+5b766a3**. BepInEx 5 and Mono are unsupported.
- Use one loader per game folder. The package includes neither the game nor a loader.

1. Back up saves and close all game instances. Separate game copies may share saves and settings.
2. Extract the mod ZIP.
3. Merge the included **BepInEx** folder into your game folder.
4. Keep the supplied folder structure: the mod DLL and artwork folder belong together. Before updating, back up the previous Hotbar files outside the mod folder.
5. Start the game, check the mod in a test campaign first, and assign your preferred keys in the game options.

## Choose your own keys

Native defaults and saved bindings are preserved. Additional skill and item actions without a saved binding start unbound in both columns.

Choose your own bindings in the game options. There is no required key profile. Existing binding conflicts are not automatically cleared; adjust the affected actions individually if needed.

## Validation and limitations

1.0.6 checks itself at the start after a game update and loads when everything still fits. On a new game version a note appears once, and each save is copied before it is overwritten for the first time. This also works without Delvers Core.

The 1.0.6 build completed without warnings or errors, and the 48 offline checks passed. Tested in game with BepInEx on Steam build 27594528, together with Delvers Core 0.5.7.

1.0.5 runs on game version DS_B.0.4.42 (Steam build 27594528). Nothing else has changed since 1.0.4.

The 1.0.5 build completed without warnings or errors, and the 41 offline checks passed. Tested in game with BepInEx on Steam build 27594528, together with Delvers Core 0.5.6.

The changes in 1.0.4, released together with Delvers Core 0.5.4 for DS_B.0.4.41:
- Fingerprint and patch targets match game update 4.
- When a mod loader routes a save to another folder, the extra item slots are kept and the save succeeds.

The changes in 1.0.3, released together with Delvers Core 0.5.1 for DS_B.0.4.29:
- A read-only interface for other mods: they can read the items on the two additional item slots of a unit without referencing the Hotbar. Type `DungeonSettlers10Slots.ExtendedHotbarApi`, method `ExtraItemKeys(string unitGuid)`.
- All patches bind the game's arguments by name. A future game update with changed parameters is caught while patching.
- Only the BepInEx build is provided.

The 1.0.3 build completed without warnings or errors, and the 36 offline checks passed. The connection to the game, meaning the fingerprint, patch targets and save path, is unchanged from 1.0.2. Tested in game with BepInEx on Steam build 25846389, together with Delvers Core 0.5.1.

The changes in 1.0.2:
- Supports Steam build 25846389 (DS_B.0.4.29).
- Key names on the Hotbar follow the keyboard layout chosen in the game options (QWERTY, QWERTZ, AZERTY or JIS), like the game's own slots.
- The DLLs no longer contain a local build path.
- Author and license notes are unified.
- The discontinued Extended Hotbar Helper is no longer part of the repository.

The changes in 1.0.1:
- On an unknown game build, BepInEx now disables itself with a warning, as MelonLoader already did.
- The BepInEx log no longer contains your local game folder.
- Save-path matching is more robust, and an unconfirmed save is reported in the log.
- The item-input queue is cleaned up more reliably.
- An incorrect frame check in the UI audit mode is fixed.

Details are in the [changelog](DungeonSettlers10Slots/CHANGELOG.md), which is written in German.

Both 1.0.2 builds completed without warnings or errors. Package tests passed 33/33 for MelonLoader and 32/32 for BepInEx. On Steam build 25846389 the native checks passed under both loaders: ten slots, saving and loading, the keyboard matrix, item slots, ten languages, the frame and the loader lifecycle. Under BepInEx a campaign was also loaded and the Hotbar was checked with its key names. Under both loaders, campaigns were also loaded alongside Dungeon Settlers Delvers: Core 0.4.1 and Frieren 0.4.1; Core recognized the Hotbar 1.0.2 load patches as compatible, and Frieren reports the Hotbar as compatible.

Version 1.0 marks the completed feature set. These checks do not fully establish visible combat, long sessions, campaign switching, every resolution or arbitrary third-party-mod combinations. The test runs changed no real campaign, personal bindings or Steam files. Different game-code or metadata fingerprints remain blocked.

The tested BepInEx loader reports `Class::Init signatures have been exhausted, using a substitute!`; the documented tests pass despite this message.

Removing the mod does not automatically convert modded saves to vanilla saves. Keep your backups.

## Project focus

Future work focuses on the two standalone Hotbar mods. Follow this page for installation and key bindings.

[Building](BUILDING.en.md)

Unofficial community project, not an official CanOpener or publisher product. Original code and instructions: MIT; game artwork, demo saves and game content are excluded. See [LICENSE](LICENSE), [LICENSING.txt](LICENSING.txt), [THIRD_PARTY_NOTICES.txt](THIRD_PARTY_NOTICES.txt) and [artwork notice](Assets/NOTICE.txt).
