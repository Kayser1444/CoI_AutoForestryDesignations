![image.png](/content-images/fa7571fbbdb5d7f6349692f02d72811329bfc886cdecffefe38d3cfdba53af4a/image.png)

# 🌲 Automatic Forestry Designations

***Forestry for Lazy Captains***

## Overview

**Kayser's Automatic Forestry Designations (AFD)** automates day-to-day work around Forestry Towers. Create and clear forestry designations, inspect live tree and growth data, order vehicles, coordinate field work, and balance trucks across active Tree Harvesters.

Select a Forestry Tower and use **Create designations** to scan its area and fill eligible ground automatically. The integrated **Forestry Information** panel reports tree count, maturity, sustainable yield, and growth distribution, with interactive controls for highlighting trees and toggling harvest designations.

Your save keeps world settings and individual tower overrides. The mod can be added to or removed from games at any time. 100% open source.

## ✨ Feature List

[🌲 **Manual harvesting**](#manual-harvesting)

[🌱 **Create designations**](#create-designations)

[📊 **Forestry Information panel**](#forestry-information-panel)

[🏗️ **Vehicle ordering**](#vehicle-ordering)

[🧭 **Forestry vehicle optimizations**](#forestry-vehicle-optimizations)

[🚚 **Truck pooling**](#truck-pooling)

[⚙️ **Additional settings**](#additional-settings)

### 🌲 Manual harvesting

Press **H** to see forestry tower boundaries in turquoise. Drag over trees to see the tree count and how much wood they would yield now. Young trees may grow before the harvester reaches them. The preview also works outside tower areas and before you build your first tower.

Right-drag to remove harvest marks. Both numbers turn negative to show what you are removing from the harvest order.

### 🌱 Create designations

![](/content-images/d89ca4f8158794368b381c3be215fae9f99cfbd27d900f3e3bf8335e444d69a6/image.png)![](/content-images/0f94dfec659f4dea3aeb969493bbe85cd9058fb48cc36e0c0b3c10151b195c03/image.png)*Automatic designation scanning and placement across eligible tiles in the Forestry Tower area.*

Click **Create designations** to fill eligible ground and keep existing terrain orders. To replace mining, dumping or leveling orders on eligible tiles, hold **Shift** until you release the mouse button on **Create designations**. The button turns red. You can release Shift once the scan starts. All other filters still apply.

Click the gear beside **Create designations** to change planting filters, harvest marking or truck pooling for this tower. **Target yield** stays on the main panel.

- 🍃 **Fertile tiles only** — Keep this on for automatic planting. The tower needs the entire 4×4 plot to be fertile and free of obstructions.
- 🚚 **Reachable tiles only** — Check every planting position and existing tree for all loaded planters and harvesters, even before you research or assign them. If a vehicle has no suitable stop at its normal distance, AFD checks again two tiles farther out with one extra tile of height tolerance.
- 🎯 **Target yield** — Type the desired wood output per in-game month and press **Enter**. A scan adds eligible designations until projected sustainable production reaches the target. Enter **0** for no target (∞).
- 🗑️ **Clear designations** — Clear forestry designations instantly without affecting terrain designations.

Changing the filters leaves your existing forest in place. If an older tower used a tile limit, check **Target yield** before creating new designations.

### 📊 Forestry Information panel

![image.png](/content-images/ac90a0414910d2c87413ff619aadb5415a199a11674a1059bec026f7f8304c5d/image.png)

*Live Forestry Information panel with tree KPIs and an interactive growth distribution chart.*

Inspect real-time forestry data for the tower's assigned area:

- **Trees & capacity** — Live tree count versus the area's estimated maximum capacity.
- **Maturity** — Average growth toward maturity and average tree age.
- **Sustainable yield** — Estimated monthly wood output for a fully planted and growing designation.
- **Interactive growth distribution** — A bar chart split into growth brackets. Hover to highlight matching trees in the world; click to toggle their harvest designations.

### 🏗️ Vehicle ordering

![image.png](/content-images/8e6d5efcf25edd0c3acc4a6a260554a2063f0143ce0a99d568ddda6a651c0fee/image.png)

*Order and pre-assign vehicles directly from the Forestry Tower inspector.*

Order vehicle construction directly from the Forestry Tower's vehicle assignment UI. AFD selects the closest eligible Vehicle Depot, places the order, and highlights the ordered depot card. Once built, the vehicle automatically reports to the tower.

Shift and Ctrl modifiers let you order 5 or 10 vehicles at once. Shift+Alt-click the **+** button to order directly even when a free vehicle could be assigned.

Use the ∪ and ∩ controls in vehicle panel headers to show or hide unlocked vehicle types you do not own. Owned vehicles and orders queued at the tower remain visible.

### 🧭 Forestry vehicle optimizations

![image.png](/content-images/26783cf2c3e7297f8cf8028071611568271be7779265afe92622e07a3ae9be49/image.png)

*Keep assigned forestry vehicles working in the field instead of making unnecessary return trips.*

Enable the default-on **Forestry vehicle optimizations** toggle in the world-level mod settings to coordinate Tree Planters and Tree Harvesters:

- **Predictive positioning** — Tree Harvesters stage near the best same-tower trees expected to reach the configured harvest threshold next.
- **Planting coordination** — The closest loaded, idle Tree Planter reserves the future planting spot for a Tree Harvester's target, preventing several planters from flocking to one tile.
- **Field waiting** — When no current or future target exists, enabled assigned vehicles stay put instead of returning to the tower.
- **Vanilla work first** — Active harvesting, planting, refueling, and resupply jobs always take priority over staging.

### 🚚 Truck pooling

![image.png](/content-images/a24dcd590dbe254b3b3c55d865ce84b961bf414c8ea7e83862b07f34b0fc554c/image.png)

*Truck pooling controls in the Forestry Tower inspector.*

![image.png](/content-images/a32e5c6de86060d96a4862834955f583b5112a07140070e871374e8f0ccabf97/image.png)

*Pooled trucks balanced across the tower's active Tree Harvesters.*

Enable **Truck pooling** to manage trucks at the tower level. Trucks assigned to the Forestry Tower are pooled and automatically distributed to active Tree Harvesters based on capacity and physical footprint. With KPIE 0.10.4 or newer, Foragers, Miners, Fishermen, and Fishing Boats are excluded from the cargo truck pool. Haulers and Cart Haulers can still join the pool. Pausing, unpausing, or changing the harvester setup dynamically rebalances allocations.

### ⚙️ Additional settings

![](/content-images/28efe8891987be74fb686bcfc73a8f0f14fc285f0791ffc40b4b5bb01391b1d6/image.png)

*Configure world-wide behavior, tower defaults, and interface preferences in AFD's Mod Settings.*

Open **Mod Settings** and select AFD.

- **Player preferences** remembers whether the forestry designations and information panels start collapsed. Clicking either panel header updates that preference across towers and worlds.
- **World settings** controls the current save. Towers inherit the planting filters, target yield and truck pooling settings until you override them in the inspector. Use the reset arrow beside an override to follow the world again. **Forestry vehicle optimizations** applies to the whole world.
- **New world defaults** sets the starting values for future games. Choose **Save as new world defaults** at the bottom right of **World settings** to copy your current settings.

Reset an individual setting with its arrow, or choose **Reset this tab** and confirm. World settings reset to your new world defaults. Player preferences and new world defaults reset to the original values.

**Avoid flat tiles** leaves level land available for building. **Avoid tiles with trees** skips plots that already contain trees. **Mark harvest-ready trees** selects trees that meet the tower's harvest threshold. Those marks remain if you later remove the designation, move the tower area or pause the tower.

**Sync via Steam Cloud** is on by default under **Player preferences**. When Steam Cloud is enabled for Captain of Industry, AFD syncs player preferences and new world defaults across PCs on the same Steam account. Tower overrides, vehicle orders and current world settings stay in the save. Diagnostic logging stays local.

Each setting uses the most recent change, including resets. If you play offline, your changes stay on this PC until you load a world online. Let Steam finish syncing before switching PCs. You can turn sync off separately for each mod on each PC. Turning it back on takes effect the next time you load a world.

AFD stores player preferences and new world defaults in PlayerPrefs. It imports supported settings from the old ModConfigs file automatically. On a later launch, it removes the file once it has verified the import and checked that the file is unchanged.

---

Chop away!

PS. Leave a 👍 or a ⭐️ if you found this mod useful.