# BitCraft Fishing & Treasure Overlay

[![Watch Infiniteplays in compact mode](docs/trailer.png)](docs/trailer.mp4)

**[Watch the 18-second trailer with music](docs/trailer.mp4)** · Follow Infiniteplays on a T5 Rocky Aulono route with automatic wind, Compact mode and the F8 Minimal HUD.

![Application icon with a cyan fish above a gold treasure chest](docs/icon.png)

A Windows companion map for BitCraft Online. Pick a fish, Lost Shipment or Lost Treasure and follow the cyan route from your gold player marker to the estimated quickest node.

**[Download v2.8.0 for Windows x64](https://github.com/milkdudz-21/BitCraft-Fishing-Treasure-Overlay/releases/download/v2.8.0/BitCraftFishingTreasure-v2.8.0-win-x64.zip)** · [Release notes](https://github.com/milkdudz-21/BitCraft-Fishing-Treasure-Overlay/releases) · [Change history](CHANGELOG.md)

## Wind routing in v2.8.0

Automatic routing reads the Bitjita map wind grid at your position and along each straight leg. The top badge shows the local downwind bearing and configured full-tailwind gain. Wind can change between stops. The tracker uses distance until the grid is ready and whenever it is unavailable.

Press **F9** or right-click and choose **Wind routing**. Automatic is the startup default. For manual wind, choose the direction the wind blows toward, then click Manual. Distance only restores the old ranking. Mode and gain reset on restart.

The default 40% gain is an adjustable estimate. The model uses base speed upwind, half the bonus across the wind and the full bonus downwind. It samples up to 16 points per leg. Actual sailing speed depends on boat and skill. No obstacle avoidance is included.

![Wind routing dialog with compass, gain and mode controls](docs/wind.png)

The compass sets manual wind. The gain applies to both manual and automatic routes.

![Automatic mode with local eastward wind and estimated bonus](docs/auto.png)

Automatic routing demo with simulated targets on a blank map background. The lower-left badge shows the sampled wind at the start point.

## Windows icon

The v2.7.0 icon update embeds ten icon sizes in the executable and uses the same design for the window. New shortcuts use the embedded icon. For an existing shortcut with a custom override, open Properties, select Change Icon and choose FishingTreasure.ico from the ZIP. The vector artwork and Windows icon are in assets.

## Earlier tracking examples (v2.7.0)

| Lost Treasure with full controls | Minimal HUD after pressing F8 |
| --- | --- |
| ![Lost Treasure selected with a gold player marker and cyan route](docs/tracking.jpg) | ![Map-only view showing a gold player and the cyan path to treasure](docs/minimal-hud.jpg) |

The **gold dot** is your character. Follow the **cyan arrow** to the ring around the first treasure. The finer dashed line continues toward the next stop. Smart zoom keeps the first stop in view as you move.

## Get started

1. Download the Windows ZIP above, extract it, and run **BitCraftFishingTreasure.exe**. The unsigned app includes .NET and requires Windows x64, Microsoft Edge WebView2 Runtime and internet access.
2. Click **Add player**, search by character name or player ID, select the result and click **Track selected player**. Existing installations reuse the saved character.
3. Pick **Ocean**, **Lake**, **Baitfish**, **Other**, **Lost Shipment** or **Lost Treasure**. You can also search for a name or tier such as *T3 ocean*.
4. Follow the larger ring to the first stop. The overlay picks up to five nearby locations, starts with the lowest estimated sailing time and compares up to 24 orders for the remaining legs. **Routes can cross land.** Check the coastline before sailing.

## Map controls

**Smart zoom** keeps the gold player marker centered and the next destination in view during live auto-centering. Zooming manually pauses automatic adjustment for six seconds. Right-click and toggle **Smart zoom** to keep manual zoom.

**Minimal HUD** hides the title bar, tabs and buttons. Press **F8** again to restore the controls before moving or resizing the overlay. Both preferences are saved.

## Hotkeys and controls

Focus the overlay first. These shortcuts are local to the app.

| Control | Action |
| --- | --- |
| **F9** | Wind routing and tailwind gain |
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



Run `node test-wind.cjs` from the project root to test the embedded route planner.
