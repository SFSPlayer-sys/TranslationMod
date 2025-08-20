# Translation Mod

A lightweight translation helper for Spaceflight Simulator on PC. It removes online language fetching, preserves locally installed custom translations, and applies your saved language automatically after the UI is ready.

## Features
- Disable online language link initialization and downloads
- Keep only "English" and locally installed custom languages in the language list
- Apply the saved language automatically one frame after the UI is ready and soft-refresh the Home screen

## Requirements
- Spaceflight Simulator PC, tested for 1.5.10.1+ (minimum: 1.5.10.2)

## Installation (prebuilt DLL)
1. Build or obtain `Translation.dll`.
2. Place it into the game `Mods` directory . If you only have a `Mods` folder, it will be picked up automatically.
3. Launch the game. The mod will be listed in the Mods menu. The icon is loaded via a remote URL (IconLink) and may appear after a short delay.

## Usage: set a custom language manually
This build removes the in-game Ctrl+T menu. To use a custom local translation:

1. Run the game once with the mod installed so the settings file is created.
2. Close the game.
3. Locate the `LanguageSettings_2` settings file in the game settings directory. If unsure, search your user folders for "LanguageSettings_2".
4. Edit the file content (JSON) to reference your custom language. Example:

```
{
  "name": "YourCustomLanguageName",
  "custom": true
}
```

5. Start the game. The mod will apply the saved language after the UI is ready and refresh the Home screen texts.

## Translation files
- Some community translation files can be obtained from the following repository: [SFS_PC_Translation](https://github.com/SFSPlayer-sys/SFS_PC_Translation).
- Note: Official online languages for version 1.5.3 are not compatible with this mod. This mod targets the PC builds around 1.5.10.2+.