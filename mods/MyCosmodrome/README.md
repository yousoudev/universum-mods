# MyCosmodrome

Open the cosmodrome and look below the resource bar. The faded stamp shows **MADE IN** followed by your city's name in uppercase. If you rename the city, the stamp updates automatically.

The mod reads the settlement on the cosmodrome's planet. It uses the game's own font and preserves the transparent background. Long names shrink to fit on one line, with an ellipsis if they still overflow. The original stamp stays visible when the city has no name.

## Install

1. Close The Universim. In Steam, select **Manage → Browse local files**.
2. If needed, install [BepInEx 5 for Windows x64](https://github.com/BepInEx/BepInEx/releases/tag/v5.4.23.5) in the folder containing `The Universim.exe`.
3. Extract the mod ZIP's `BepInEx` folder into the same game folder. You should have one copy of `BepInEx/plugins/MyCosmodrome/MyCosmodrome.dll`.
4. Start the game and open a cosmodrome in an existing or new save.

To uninstall, close the game and remove `BepInEx/plugins/MyCosmodrome`. The mod changes only the live interface. It writes no game assets or save data.

## Build from source

With the .NET 8 SDK or newer installed, run this command in PowerShell from the mod directory. Adjust the path for your installation.

```powershell
./build.ps1 -GameDir 'D:/SteamLibrary/steamapps/common/The Universim'
```

Copy `bin/MyCosmodrome.dll` to `BepInEx/plugins/MyCosmodrome/`. The build also accepts `-BepInExDir` and `-OutputDir`.

## Compatibility and testing

Tested with **The Universim 1.1.16.49201** on Windows x64 (Steam), Unity **2019.4.41f1** and **BepInEx 5.4.23.5**. Testing covered an existing city, a name change while the panel was open, a blank name, a long name and reopening the panel.

The lettering is part of the `Cos_Resource_Holder` sprite. The mod changes how the UI samples that small region and draws a text label in its place. If an update changes the sprite name or dimensions, the mod skips the replacement and logs a warning.
