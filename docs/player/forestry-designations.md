# Forestry designations — Player guide

## Overview

Automatic Forestry Designations adds a **Forestry designations** panel to the forestry tower inspector and a live **Forestry information** panel. Instead of painting forestry designations by hand you select a tower and press **Create designations** to fill its area automatically.

---

## Manual harvesting

Press **H** to see forestry tower boundaries in turquoise. Drag over trees to see the tree count and how much wood they would yield now. Young trees may grow before the harvester reaches them. The preview also works outside tower areas and before you build your first tower.

Right-drag to remove harvest marks. Both numbers turn negative to show what you are removing from the harvest order.

---

## Create designations

Scans the selected tower's area and places forestry designations on eligible tiles. The scan respects the world-level designation behavior and current per-tower settings.

**Eligible tiles** (with default settings) are tiles that:

- are inside the tower's area
- do not already have any terrain designation, unless you hold **Shift** when clicking **Create designations**
- are fertile and reachable by every loaded planter and harvester

If **Avoid flat tiles** is enabled, flat 4×4 candidates are also skipped when
all four designation-corner heights are within the game's surface-height
tolerance of the same integer height.

The scan runs in the background across multiple frames to avoid hitches.

---

## Clear designations

Removes all forestry designations inside the selected tower's area. Mining, dumping, and leveling designations are not affected.

---

## Settings and inheritance

The **Player preferences** tab remembers the two panels’ collapsed states across all towers and worlds. You can also click a panel header to update this preference.

The **World settings** tab controls the current game. **Forestry vehicle optimizations** applies to the whole world. Each tower follows the other settings until you change one in its inspector. The reset arrow restores inheritance for that setting, even if the override happens to match the world value.

The **New world defaults** tab controls future games. Use **Save as new world defaults** on the world tab to copy the current settings. Resetting a world setting uses your new-world default. Resetting a personal preference or new-world default uses the factory value. Resetting a whole tab requires confirmation.

### Tower settings

Click the gear beside **Create designations** to open **Settings** for this tower. Click the gear again or click outside to close it.

**Target yield** stays on the main panel. Type a whole number and press **Enter** or click away to apply it. Press **Escape** to cancel. Enter **0** for no target (∞). You can also use the **−** and **+** buttons. Hold **Shift** to step by 10 or **Ctrl** to step by 100.

| Setting | Default | Description |
|---|---|---|
| **Avoid tiles with trees** | Off | Skip plots that already contain a tree. |
| **Mark harvest-ready trees** | Off | Mark eligible trees for harvesting after scanning. |
| **Truck pooling** | On | Balance assigned trucks across active harvesters. |
| **Fertile tiles only** | On | Place designations only where the ground supports tree growth (not rock, sand, or ocean). |
| **Avoid flat tiles** | Off | Use only uneven, rough tiles for forestry. (This preserves flat tiles for buildings.) |
| **Reachable tiles only** | On | Require access for every loaded tree planter and harvester. |
| **Target yield** | ∞ (no target) | Fill eligible managed capacity until projected sustainable wood production reaches this amount per in-game month. The final scan may overshoot. |

Changing the filters leaves existing designations in place. To replace mining, dumping or leveling orders for **one scan**, Shift-click **Create designations**. The button changes color only while hovered with Shift held. Releasing Shift after clicking has no effect on that run.

Keep **Fertile tiles only** on for automatic planting. If part of a 4×4 plot is infertile, the tower waits until the whole plot is ready, even if a vehicle can reach the fertile positions.

The reachability check covers all potential planting positions and existing trees in each 4×4 plot. Each loaded planter and harvester model must have a reachable place to work, even before research or assignment. Different vehicles can work from different positions. AFD leaves unreachable gaps empty. If a vehicle has no suitable stop at its normal working distance, AFD checks once more two tiles farther out, with one extra tile of height tolerance in either direction. The search uses current terrain and bounded driving distances. Later terrain changes, new mods or changes to vehicle specifications can affect access.

Target yield uses the forestry tower's existing tree-type and harvest settings,
including spacing-aware planting capacity. It counts only managed trees and
managed future planting capacity. **∞** is stored as `0` and means no target,
which restores the normal unlimited eligible scan. Old tile-count limits
are ignored. Check the target before regenerating an older forest.

---

## Forestry information panel

The **Forestry information** panel gives a live read of tree data inside the tower's area. Press the refresh button (↺) to sample current data.

| Stat | Meaning |
|---|---|
| **Trees** | Current tree count versus estimated maximum capacity for the area. |
| **Maturity** | Average growth toward maturity, with average tree age. |
| **Sustainable yield** | Estimated sustainable wood production per month. |
| **Growth distribution** | Bar chart split into five growing buckets (greens) and one harvest-ready bucket (amber). Unfilled capacity is shown in dark grey. |

---

## Settings migration and console

AFD imports supported settings from `ModConfigs/AutoForestryDesignations/AFDsettings.json` into PlayerPrefs. Existing PlayerPrefs take priority. Saved worlds keep their gameplay settings and tower overrides. On a later launch, AFD removes the old file after verifying the imported values and checking that the file has not changed. The mod folder’s copy is ignored.

Use `afd_get_settings` to inspect the three scopes and `afd_save_new_world_defaults` to copy the current world settings. `afd_diagnostic_level` reads or changes the persistent logging level. Use `afd_diagnostic_level default` to restore the build default.
