# BitCraft Fishing & Treasure Overlay

![Application icon with a cyan fish above a gold treasure chest](docs/icon.png)

A Windows companion map for BitCraft Online. Pick a fish, Lost Shipment or Lost Treasure and follow the cyan route from your gold player marker to the nearest known node.

**[Download v2.7.0 for Windows x64](https://github.com/milkdudz-21/BitCraft-Fishing-Treasure-Overlay/releases/download/v2.7.0-icon.1/BitCraftFishingTreasure-v2.7.0-icon-win-x64.zip)** · [Release notes](https://github.com/milkdudz-21/BitCraft-Fishing-Treasure-Overlay/releases) · [Change history](CHANGELOG.md)

## Windows icon

The v2.7.0 icon update embeds ten icon sizes in the executable and uses the same design for the window. New shortcuts use the embedded icon. For an existing shortcut with a custom override, open Properties, select Change Icon and choose FishingTreasure.ico from the ZIP. The vector artwork and Windows icon are in assets.

## See it in action

| Lost Treasure with full controls | Minimal HUD after pressing F8 |
| --- | --- |
| ![Lost Treasure selected with a gold player marker and cyan route](docs/tracking.jpg) | ![Map-only view showing a gold player and the cyan path to treasure](docs/minimal-hud.jpg) |

The **gold dot** is your character. Follow the **cyan arrow** to the ring around the nearest treasure. The finer dashed line continues toward the next stop. Smart zoom keeps the first stop in view as you move.

## Get started

1. Download the Windows ZIP above, extract it, and run **BitCraftFishingTreasure.exe**. The unsigned app includes .NET and requires Windows x64, Microsoft Edge WebView2 Runtime and internet access.
2. Click **Add player**, search by character name or player ID, select the result and click **Track selected player**. Existing installations reuse the saved character.
3. Pick **Ocean**, **Lake**, **Baitfish**, **Other**, **Lost Shipment** or **Lost Treasure**. You can also search for a name or tier such as *T3 ocean*.
4. Follow the larger ring to the first stop. The overlay picks up to five nearby locations, fixes the closest as the first stop and compares the remaining orders for the shortest straight-line route. **Routes can cross land.** Check the coastline before sailing.

## New in v2.7.0

**Smart zoom** keeps the gold player marker centered and the next destination in view during live auto-centering. Zooming manually pauses automatic adjustment for six seconds. Right-click and toggle **Smart zoom** to keep manual zoom.

**Minimal HUD** hides the title bar, tabs and buttons. Press **F8** again to restore the controls before moving or resizing the overlay. Both preferences are saved.

## Hotkeys and controls

Focus the overlay first. These shortcuts are local to the app.

| Control | Action |
| --- | --- |
| **F8** | Toggle Minimal HUD |
| **F10** or **right-click** | Open the overlay menu |
| **Ctrl+F** | Find fish or treasure |
| **↑ / ↓** in resource search | Move through matches |
| **Enter** in resource search | Show the selected resource on the map |
| **Esc** in resource search | Close search |
| **Mouse wheel** | Zoom manually |
| **Drag the title bar** | Move the overlay in full controls mode |

If the embedded map handles a shortcut, right-click for the equivalent menu command. The menu also offers **Always on top**, **Auto-center on player**, **Compact / Expand**, **Fade / Solid**, catalog refresh and reload. Use borderless or windowed gameplay if exclusive fullscreen covers the map.

## Tracking and privacy

- **Gold** marks your character. **Cyan** indicates live tracking. **Amber** indicates a last-known position that may be stale.
- The resource filter follows the character across supported regions 7, 8, 9, 12, 13, 14, 17, 18 and 19. Turning off auto-centering lets you pan without disabling region tracking.
- Map, search, player and resource data come from [BitJita](https://bitjita.com/map). Searches and selected IDs are sent to BitJita. Node availability and location accuracy depend on its data. Changes to the embedded map may affect tracking.
- Preferences and WebView2 data are stored under `%LOCALAPPDATA%\BitCraftFishingTreasure`. This build has no preselected character. Use **Player → Stop tracking** to clear your selection.

## Build from source

Install the .NET 8 SDK on Windows and run `BUILD.cmd` in the project folder. The self-contained executable is written to `publish\BitCraftFishingTreasure.exe`. Restore requires access to NuGet.

This is an unofficial companion project. BitCraft and BitJita are independent of this overlay.


