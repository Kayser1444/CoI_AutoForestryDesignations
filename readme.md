# 🌲 Automatic Forestry Designations

Kayser's Automatic Forestry Designations is the long-awaited sister mod to **Automatic Terrain Designations**, bringing the same one-click quality-of-life spirit to forestry towers.

[Download from the Captain of Industry Hub](https://coigame.com/Mod/5)

Instead of painting forestry designations by hand, select a forestry tower and use **Create designations** to scan its area and fill eligible ground automatically. Use **Clear designations** to remove only forestry designations in that tower's area without touching mining, dumping, or leveling designations.

The mod also adds a live **Forestry information** panel to the tower inspector, giving you a quick read on tree count, maturity, sustainable yield, estimated capacity, and growth distribution.

## ⚙️ Features
- 🌲 **Manual harvesting** - press **H** to see forestry tower boundaries in turquoise. Drag to see the tree count and how much wood those trees would yield now. They may grow before harvest. Right-drag to remove marks and see both amounts as negative numbers. The counter also works without a tower.
- 🌱 **Create designations** - scan the tower area and place forestry designations automatically.
- 🗑️ **Clear designations** - remove forestry designations in the selected tower area without touching other designation types.
- 🚚 **Reachable tiles only** - check every planting position against all loaded planters and harvesters, including unresearched models.
- 📐 **Override terrain designations** - Shift-click **Create designations** to replace mining, dumping, or leveling orders for that run.
- 🪨 **Avoid flat tiles** - use uneven, rough ground for forestry to preserve flat tiles for buildings.
- 🍃 **Fertile tiles only** - place designations only where the ground supports tree growth.
- 📍 **Closest tiles first** - fill reachable candidates by driving distance from the selected tower.
- 🎯 **Target yield** - type the desired wood output per month and press **Enter**. Enter **0** for no target (∞).
- ⚙️ **Tower settings** - click the gear beside **Create designations** to change the planting filters, harvest marking or truck pooling for this tower.
- 📊 **Forestry information panel** - inspect tree count, estimated capacity, maturity, sustainable yield, and growth buckets.
- 🏗️ **Vehicle enqueueing** - order vehicle construction directly from the forestry tower's assignment UI, automatically routed to the closest depot by driving distance. Ordered vehicles are pre-assigned and will automatically join the tower once completed.
- 🔧 **Configurable defaults** - choose player preferences, world settings and new world defaults. Use the reset arrow on a tower to follow the world setting again.

**Sync via Steam Cloud** is on by default under **Player preferences**. When Steam Cloud is enabled for Captain of Industry, AFD syncs player preferences and new world defaults across PCs on the same Steam account. Tower overrides, vehicle orders and current world settings stay in the save. Diagnostic logging stays local.

Each setting uses the most recent change, including resets. If you play offline, your changes stay on this PC until you load a world online. Let Steam finish syncing before switching PCs. You can turn sync off separately for each mod on each PC. Turning it back on takes effect the next time you load a world.

BDT and AFD share one Cloud file. If you reach the file limit, Steam may leave an older save on your PC only.

The two panel preferences apply across worlds. **Save as new world defaults** copies your current world settings for future games. AFD imports supported settings from the previous ModConfigs file and removes it on a later launch after checking the migration.

## 📋 Notes
- Compatible with vanilla saves.
- Can be added to or removed from existing saves.
- Requires Captain of Industry Update 4.3 (`0.8.8`) or newer.

## 💾 Installation
- Download the latest version from the [CoI Hub](https://coigame.com/Mod/5)
- Extract the mod folder into your Captain of Industry mods directory (`%AppData%\Captain of Industry\Mods`)
- Enable the mod when loading or starting a new game
- Can be safely added and removed from saves

## 🛠️ Build from source
- Install the .NET SDK with .NET Framework 4.8 targeting support
- Make sure Captain of Industry is installed, or set `CAPTAIN_INDUSTRY_MANAGED_PATH` to the game's `Captain of Industry_Data\Managed` directory
- Place [CoI_AutoHelpers](https://github.com/Kayser1444/CoI_AutoHelpers) at `external/CoI_AutoHelpers` inside the AFD directory
- Run `./build.ps1 -Configuration Release -Package`
- The release zip is created in the project root

## 📜 License
MIT. See [LICENSE](LICENSE).

## Attribution and trademarks

Auto Forestry Designations is an unofficial, community-made mod for Captain of Industry.

Captain of Industry, MaFi Games, and related names, trademarks, game code, and
assets are the property of MaFi Games. This mod is not affiliated with,
endorsed by, or sponsored by MaFi Games.

This repository is intended to contain only original mod code and configuration,
licensed under the MIT License. It does not intentionally include Captain of
Industry game code, game assets, or other MaFi Games intellectual property. If
any such material is found to have been included by mistake, I intend to correct
it promptly upon discovery or notice.
