# Building Upgrade Manager

Building Upgrade Manager puts a counter beside Discovery Points whenever the current settlement has a manually upgradeable building. Open it to see the buildings, their next upgrade costs and the materials required for the entire list.

## Playing

- Select a building's name, thumbnail or row to fly to it. The window stays open. Select **Upgrade** to request its next stage.
- **Upgrade All** takes a snapshot of the list. Requests are processed in groups of up to eight per frame. Each building must still be on the same planet, in the settlement and eligible for the same stage.
- The counter stays visible during **Construction completed** notifications. If a building's data is temporarily unavailable, the manager keeps its last known entry and skips that building in any upgrade request until it can verify eligibility again.
- Orange material quantities indicate a shortage in the current settlement. Hover over a material icon for its name, stock and required quantity. The game can schedule deliveries while materials are scarce.
- If taking a building offline could cause a water or electricity shortage, select **Continue** to accept the warning for the remaining requests in that batch. **Cancel** or closing the window stops the outstanding requests. The game retains any requests it already accepted.
- The counter moves out of the way of open building and construction menus. It returns beside Discovery Points when space becomes available. At zero it disappears. An open window shows **All buildings are up to date!**.

## Install

Tested with **The Universim 1.1.16.49201** on Windows x64 (Steam), Unity **2019.4.41f1**, Mono and **BepInEx 5.4.23.5**.

1. Close the game. In Steam, open The Universim's **Manage → Browse local files**.
2. Install the Windows x64 edition of BepInEx 5 into the folder containing `The Universim.exe`, if needed. [BepInEx 5.4.23.5 download](https://github.com/BepInEx/BepInEx/releases/tag/v5.4.23.5)
3. Extract the release ZIP's `BepInEx` folder into that same game folder. The installed file should be `BepInEx/plugins/BuildingUpgradeManager/BuildingUpgradeManager.dll`. Keep a single copy of the plugin.
4. Start the game and load a planet. You can confirm that the plugin loaded in `BepInEx/LogOutput.log`, including when the current planet has zero eligible buildings.

## Uninstall

Close the game and delete `BepInEx/plugins/BuildingUpgradeManager`. If installed directly under `plugins`, delete `BuildingUpgradeManager.dll` there. Existing upgrade orders belong to the game's normal simulation and continue after uninstalling. The plugin adds no saved fields.

## Build

Install the .NET 8 SDK or newer, BepInEx 5 and the game. Run this command in PowerShell from this mod's source directory, substituting your game path.

```powershell
./build.ps1 -GameDir 'D:/SteamLibrary/steamapps/common/The Universim'
```

The script compiles against the installed game's Mono and Unity assemblies and writes `bin/BuildingUpgradeManager.dll`. Use `-BepInExDir` to point at a separate loader installation or `-OutputDir` to change the output folder. All sprites, fonts and icons come from the running game.

## Game integration and limits

The manager reads the active planet's settlement registry. It uses the game's manual upgrade eligibility check and calls the building actor's virtual upgrade command. Research and building events update the index. A two-second reconciliation also catches cancellations and registry changes. Only visible rows and one extra row are instantiated. Stock changes refresh the open window independently of the building index.

The game controls ordinary house upgrades and the Evolution Tower's progression. They have no manual upgrade button in the native building panel. Multipart buildings use their length-dependent cost sheet. The manager follows the active settlement HUD and suspends during full-screen or alien-planet interfaces. The player-facing commands are in English. Building and resource names use the game's assets and localization.

## Verification

In version 1.0.1, the counter stayed at 24 throughout a **Construction completed** notification in a test copy of an existing save. A manual upgrade requested just after clicking **Upgrade All** was skipped by the batch. The game accepted the 23 remaining requests.

An existing save with 242 registered buildings produced 24 eligible buildings. The HUD count matched the native eligibility check and every material total matched the native upgrade-cost calculation. Testing covered pointer targets, scrolling, camera travel to the selected building, individual requests, repeated **Upgrade All** clicks, the empty state, and the counter's return after cancelling a queued upgrade in the game. The counter moved when covered by the native building list or construction menu and returned when the building list closed.

The placement calculation was also exercised with stacked and full-screen obstacles at 1280×720, 3440×1440 and 800×600. Large-city frame times, a live transfer between planets, and compatibility with third-party HUD replacements have not been benchmarked or tested.
