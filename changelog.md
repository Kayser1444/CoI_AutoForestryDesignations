v0.6.2 [unreleased]

v0.6.1 [released]

- Fixed Shift-click on **Create designations**. The button turned red, but its click handler did not accept modifier keys, so the override scan never started.

v0.6.0 [released]

- Move the six forestry tower options behind the Settings gear. Keep Target yield on the main panel and allow direct numeric entry there and in the world settings and defaults. The step buttons and reset arrows still work.
- Align the compact Save as new world defaults button to the right of Reset this tab in World settings.

- Show forestry tower boundaries while the manual harvest tool is active. Show the tree count and current wood yield beside the cursor using the AFD tree and vanilla wood icons. Both numbers turn negative when removing harvest marks.

v0.5.3 [released]

- Sync forestry panel preferences and new world defaults across PCs with Steam Cloud. Tower overrides, vehicle orders and current world settings stay in the save. Diagnostic logging stays local.
- Merge each setting by UTC modification time and propagate resets. Keep the per-mod switch local. First import favors a valid Cloud value over an older preference without a timestamp.
- Use the AutoHelpers shared writer and preserve other mods' entries. The optional counter experiment is excluded from normal builds.

v0.5.2 [released]

- Split player preferences, current world settings and new world defaults into three tabs with per-setting resets and confirmed tab resets.
- Inherit world defaults per tower and retain explicit overrides until reset. Keep truck assignments and pending orders in the save. Diagnostic verbosity persists via the console.
- Shift-click Create designations to replace terrain orders for one run. Retire the old override switch, batch size, pathability square and legacy tile limits.
- Check every plantable position and existing tree against all loaded planter and harvester profiles. Apply vanilla’s single retry at the wider radius and height tolerance when the first attempt fails. Leave unreachable gaps empty.
- Existing designations stay in place. Legacy maximum-tile values are ignored when scanning. Check the monthly yield target before regenerating a forest.
- The one-argument CreateDesignationsForTower call preserves terrain orders. The new bool overload lets a caller opt into replacement per scan.
- Keep the two existing save container keys for compatibility. Store personal preferences and new world overrides with PlayerPrefs. Import supported settings from ModConfigs/AFDsettings.json and verify them on a later launch before deleting the unchanged file.

v0.5.1 [released]

- Add the optional truck pool eligibility API. KPIE 0.10.4 uses it to exclude Fishermen and Fishing Boats alongside Foragers and Miners. Haulers and Cart Haulers remain eligible. The original Forager and Miner exclusions also apply when paired with older KPIE versions.

- Store global settings in `ModConfigs/AutoForestryDesignations/AFDsettings.json` so in-game mod updates preserve them. Copy an existing settings file on first load.

- Release checks verified all 16 ZIP entries and eight locale files. The Release DLL passed KPIE compatibility and settings migration checks using committed AutoHelpers source (5dbbb7c). The build completed with a warning that the sandbox could not reach NuGet vulnerability metadata.

v0.5.0 [released]

- Bundle Harmony 2.4.3 with MonoMod.Core 1.3.6, which includes the Unity Mono detour fix for affected Proton configurations. Keep the version aligned across ATD, AFD, BDT, and KPIE because the game can reuse the first loaded copy.

- Require Captain of Industry Update 4.3 and load the mod DLL directly. Remove the pre-4.3 implementation and dual-version loader.

v0.4.5 [released]

- Release verification on 0.8.8a b628: dual Debug/Release builds and current/legacy compiled references pass; same-process English/Swedish/English settings reload preserves unique tabs and leaves the save unchanged. See docs/test/release-preparation-0.4.5.md for checks and limits.

- Use a stable defaults-tab ID and the shared scene-reset settings fix for native language changes through world reload. Add Debug-only inspection/reload commands for same-process regression testing.

- Repair five stale English-template symbols to match the unchanged C# fallback; preserve all seven non-English bundles.

- Pilot native Update 4.3 localization: migrate all 93 AFD keys to manifest-prefixed IDs, retain translation values, use native locale filenames, and exclude late splice/rebind code from the current payload. Keep the older-game localization path and serialized IDs unchanged.

- Move test web API startup to the game launch command; retain early AutoHelpers console mirroring for version and DLL timestamp rows.

v0.4.4 [released]

- Release scope: technical/experimental compatibility with Captain of Industry Update 4.3 (0.8.8), retaining support for 0.8.7d. Extensive playtesting remains; successful startup and focused checks do not certify extended gameplay.

- Release preparation: owner confirms the current features and successful game/save loading on both 0.8.7d and 0.8.8. Ship one version-switching Release package with both implementations. Retain current version until public distribution is confirmed.

- Added an experimental automatic game-version selector with both 0.8.7d and 0.8.8 implementations in one installed mod. Native loader and binary-reference checks pass on both APIs; the owner subsequently confirmed game/save loading on both supported versions.

* Restored UI click and invalid-operation sounds for Captain of Industry 0.8.8 (Update 4.3, build 622), retaining the previous prefab/field fallback. Debug build and shared audio contracts pass; in-game verification remains pending.

v0.4.3 [released]

* Added a vehicle-panel toggle to show or hide unlocked vehicle types that are not owned. Owned vehicles and orders queued at the tower remain visible.
* Fixed: Forestry truck pooling no longer claims KPIE Foragers or Miners, and removes saved specialist entries from cargo truck pools so their tower jobs are preserved.

v0.4.2 [released]

* Fixed unsafe main-thread entity enumeration in `FindClosestDepot`: seed depot references once during `SyncUpdate`, then apply queued `EntityAdded`/`EntityRemoved` changes at sync boundaries. Clear the non-saveable cache and subscriptions on world teardown and failed initialization; revalidate destroyed entities and depot eligibility when confirming an order.
* Verified compatibility with Captain of Industry 0.8.7d (build 619).

v0.4.1 [released]

* Fixed truck pooling retaining jobs tied to a previous tree harvester when reallocating a truck, preventing pooled trucks from becoming stuck at the old harvester.

v0.4.0 [released]

* Moved **Override terrain designations** into the **Designation behaviors** world settings section, defaulting it off so existing terrain designations remain protected.
* Removed the obsolete per-tower terrain-designation override and migrated old `avoidMiningDesignations` values into the world-level inverted setting.
* Made finite **Target yield** scans responsive with one incremental spatial capacity projection and 10 ms play / 30 ms paused frame budgets.
* Fixed slow and unsafe multi-frame placement by planning under the frame budget, then committing through the game's simulation-safe bulk designation command; completed designations now appear together without a toast.
* Fixed **Avoid flat tiles** unnecessarily running driving-distance search when **Reachable tiles only** was off.
* Fixed **Avoid flat tiles** rejecting visibly rough terrain by replacing integer truncation with the game's `HeightTilesF` surface-height tolerance.
* Added per-tower **Avoid flat tiles** filtering to preserve uneven ground for forestry and level ground for buildings.
* Replaced the new-user-facing maximum-designations control with **Target yield**, a spacing-aware sustainable wood/month planning target with ∞ meaning no target.
* Preserved legacy `MaxTiles` limits during migration and added save-backed persistence for the new settings.
* Restored localization for the Forestry designations and Forestry information panel header tooltips across all supported languages.

v0.3.0 [released]

* Added the default-on world-level **Forestry vehicle optimizations** toggle. Assigned planters and harvesters now coordinate globally exclusive, same-tower future work claims, stage at vanilla working distance, and stay in the field instead of returning to the tower merely to wait.
* Replaced the narrower loaded-planter behavior with claim-based planter recruitment and smart harvester staging, including active-work preemption, save-safe transient state, and vanilla unreachable-target handling.
* Fixed: Future harvest claims now require the tree to be managed by the assigned tower, preventing mature or manually targeted trees outside its forestry designations from holding a harvester in place.

v0.2.6 [released]

* Added the optional world-level **Keep loaded planters in the field** optimization, including save persistence and a Debug-build log when a loaded planter's return to its tower is suppressed.
* Simplified the AFD Mod Settings UI into one tab with Tower settings defaults, Tower panels defaults, Designation behaviors, and Optimizations sections.
* Removed the `Default:` prefix from designation behavior tooltips and flagged the changed English strings for translation.

v0.2.5 [released]

* Fixed: Holding Alt while assigning a vehicle from the default logistics zone now checks that zone before offering to order a new vehicle.
* Updated maximum verified game version to 0.8.7 after verification against the new vanilla build.

v0.2.4 [released]

* Fixed: Restricted vehicle pre-allocation UI updates to ForestryTower inspectors, preventing AFD from overwriting ATD mine-tower vehicle-order displays when both mods are installed.

v0.2.3 [released]

* Fixed: Shift-Alt-clicking a tower vehicle-order button no longer enqueues both a pre-assigned truck and a second free truck.
* Fixed: Dot-prefixed translation metadata is excluded from runtime localization scans and release packages.

v0.2.2 | 2026-08-01 [released]

* Fixed truck pool rebalancing when assigning a harvester with 0 trucks to a Forestry Tower by moving harvester assignment and unassignment rebalance triggers from `TreeHarvester.OnAssignTo` / `UnassignFrom` to `ForestryTower.AssignVehicle` and `ForestryTower.UnassignVehicle` postfixes. This ensures `RebalanceTowerTrucks` runs after `ForestryTower.AllVehicles` has been updated by the game engine.
* Excluded dot-prefixed translation tooling files from release packages so the runtime localization loader only receives locale bundles.

v0.2.1 | 2026-07-30 [released]

* Added `worldSettings` block to `afdTowerSettingsStateJson` in save files to persist world-level settings and truck pooling defaults per save game.
* Fixed truck pool assignment persistence so assigned truck IDs are saved even for towers using global default settings (`allTowerIds` union fix in `TowerSettingsConfigPersistence`).
* Improved truck pool redistribution algorithm (`RebalanceTowerTrucks`) to use stability-preserving proto-level quotas, prioritizing harvesters with higher current truck counts during tie-breaking (when remainder > 0) to avoid unnecessary truck re-assignments between equal-sized harvesters.
* Fixed `CanVehicleBeAssigned` prefix patch to check whether truck pooling is enabled on the target tower before overriding assignment rules.
* Optimized `OnEnabledChanged` Harmony patches by targeting `ForestryTower.OnEnabledChanged` and `Vehicle.OnEnabledChanged` specifically instead of patching base `Entity.OnEnabledChanged`.
* Cached reflection `MethodInfo` for `ForestryTower.updateAssignedVehicles` via static `System.Lazy<MethodInfo?>` across all invocation sites.
* Optimized `TowerTruckAssignments.GetTruckIdsForTower` to return `List<EntityId>` instead of allocating a `HashSet<EntityId>`.
* Fixed `ForestryTowerUnassignVehiclePostfix` by guarding with `TowerTruckAssignments.IsRebalancing` to prevent programmatic unassignments during rebalance from removing trucks from the pool.
* Fixed truck pool initialization on save load so all trucks currently assigned to harvesters are automatically adopted into the tower's virtual truck pool (`AdoptHarvesterTrucksForTower`), resolving issues where loaded towers reported 0 pool trucks while harvesters held untracked vehicles.

v0.2.0 [released]

* Added **Truck Pooling** feature for Forestry Towers: virtually pools and balances assigned trucks across all active tree harvesters of a tower.
* Added **Truck pool** vehicle assigner section (`TruckPoolTitle`) to the Forestry Tower inspector, displaying real-time pooled vehicle count and assignments.
* Added per-tower and global **Truck pooling** toggle settings with `AFDsettings.json` persistence (`truckPoolingEnabled`), including global Mod Settings tab integration.
* Added dynamic visibility observer so the "Truck pool" inspector section automatically shows when Truck Pooling is enabled and hides completely when disabled.
* Disabled `+` and `-` truck assignment buttons on Tree Harvester inspectors when Truck Pooling is enabled on their assigned tower, tinting the button icons with warning amber styling (`Theme.WarningColor`) and appending explanatory notes ("Note: Truck pooling enabled on {0}. Assigned vehicles may be redistributed.") directly to button tooltips and hover floaters.
* Added automatic truck redistribution when pausing or unpausing tree harvesters or forestry towers (`Entity.OnEnabledChanged`).
* Added capacity- and physical footprint-based truck allocation priority sorting largest harvesters and largest trucks first.
* Fixed batch truck collection (`AssignTrucksToTower`) when enabling Truck Pooling to ensure all trucks from all harvesters are pooled before rebalancing, preventing accidental truck unassignments.
* Fixed vehicle assigner row visibility when starting a new game where vehicle technology is not yet unlocked but initial starting vehicles (Pickups) are owned (`stats.Owned > 0`).
* Improved Russian translation with reviewed community localization and updated translatable strings across all 7 supported languages (`de`, `en`, `es`, `it`, `pt`, `ru`, `sv`, `zh`).

v0.1.12 [released]
* Restored vehicle-prototype-based pre-allocation UI patching for tree harvesters and tree planters, including compatible modded subclasses and non-tower assignment panels.
* Fixed the pre-allocation visibility observer to use the stable inspector parent, matching vanilla and avoiding a hidden-row update cycle.
* Added a full Shift-Alt-click vehicle-order hint to the vanilla assign tooltip and aligned the confirmation wording and action button on "Order".
* Fixed the full vehicle-order tooltip to resolve its target and depot on hover, after the inspector entity provider is initialized, while always preserving the vanilla floater.
* Corrected the manifest's maximum verified game version to 0.8.6b, matching the existing Update 4.2 compatibility declaration.

v0.1.11 [released]
* Fixed: Restricted vehicle pre-allocation UI patches to ForestryTower entities only.

v0.1.10 [released]
* Updated for compatibility with Captain of Industry Update 4.2 (v0.8.6).
* Changed: Minimum supported Captain of Industry version is now 0.8.5. Older versions may still work, but are unsupported and untested.
* Fixed build script compatibility with PowerShell 5.1 / .NET Framework environments.

v0.1.9 [released]
* Fixed AFD-only patching for vehicle-construction assignment controls so mine towers are no longer affected when ATD is installed; AFD now targets forestry towers only and ATD handles the equivalent mining feature.
* Fixed overlapping depot-queue decorations between AFD and ATD when both mods are installed; each mod now only clears UI decoration state it owns.
* Changed nearest-depot selection for tower vehicle orders to use immediate straight-line distance, avoiding the confirmation delay that came from the earlier heavier terrain/path-search approach.
* Fixed plus-button behavior for tower vehicle orders so supported unlocked forestry vehicles can still be ordered even when no idle vehicle is currently assignable or owned.
* Tightened assignment-control ownership by matching vehicle proto families instead of the inspector entity-provider runtime type, preserving forestry-only and mining-only handlers without disabling order buttons.
* Added concise nearest-depot selection diagnostics for vehicle orders, including eligible depot count, chosen depot, and squared straight-line distance.
* Updated the Zoom-to-depot button icon to the MapPin icon.
* Added a pending-ticket lifecycle for pre-allocated vehicle orders, including stale-ticket expiry, cleanup after failed enqueue attempts, and cancellation handling before depot queue removal.
* Improved queue completion and desync recovery by tracking actual build-queue count changes, healing prototype mismatches during completion, and reconciling queues before saving.
* Fixed enqueue confirmation so it respects `closestDepot.CanWork` instead of relying on an outdated hard-coded queue-count check.
* Optimized depot inspector queue decoration by replacing recursive child-list allocations with a lighter helper.
* Added diagnostic logging for edge cases such as destroyed towers, failed assignment eligibility checks, missing tower references, and prototype queue mismatches.
* Fixed release ZIP entry paths to use portable forward slashes, allowing reliable extraction on Linux.
* Updated localized growth-range formatting across the supported non-English languages.

v0.1.8 [packaged]
* Added vehicle construction enqueueing for forestry tower assignments, including closest-depot by driving distance ordering, gold border highlighting on enqueued cards, and pre-assignment tooltips in the vehicle depot UI
* Added confirmation dialog when enqueuing vehicles with camera panning to the target depot and bold entity highlights
* Added click sound on confirmation popup buttons and support for canceling enqueued orders at the closest depot via the minus button when active vehicle allocation is zero
* Added Shift+Alt+Click shortcuts to directly enqueue or cancel a single vehicle, bypassing confirmation prompts and available vehicle checks
* Added button click sound when interactive growth-stage segments are clicked in the Forestry information panel
* Fixed: enqueued vehicle construction orders now correctly survive save and load

v0.1.7 | 2026-06-08 [released]
* Fixed: Optimized tree designation checks (using `HashSet` lookup instead of linear nested loops) to eliminate tower inspector UI lag

v0.1.6 | 2026-06-06
* Added AutoHelpers shared **Mod Settings** tabs for AFD defaults, game settings, scan performance, and panel defaults, with localized labels and tooltips
* Added Chinese translation
* Fixed: release package now includes `config.json`, which is required for save-backed per-tower settings storage
* Updated latest verified game version to 0.8.5

v0.1.5 | 2026-05-24
* Added save-backed per-tower settings persistence using CoI AutoHelpers JSON state storage. Tower options and panel collapsed states now survive quit/reload and remain preserved in the save even if the mod is temporarily removed.
* Kept saved tower settings compact by storing only per-tower values that differ from the current global defaults.
* Improved the Forestry information panel visuals with speckled panel card backgrounds, better growth breakdown alignment, a clearer bordered growth bar, and more consistent bottom spacing.
* Made the Trees KPI a live green display box that refreshes the current managed-tree count while the inspector is open.
* Made growth-stage segments interactive: hover highlights the corresponding trees with a brighter tint of the segment colour, and click marks or unmarks those trees for harvest.
* Opening a growth-stage segment now activates the Tree harvesting overlay so marked trees are visible; the overlay is hidden again when the inspector closes.
* Cleaned up growth-stage tooltips with named maturity brackets, multi-line formatting, simpler harvest-threshold wording, and localized hover/click instructions.
* Refined English UI labels for vanilla-style sentence case, including **Fertile tiles only**, **Reachable tiles only**, and **Maximum number of designations**.
* Added Portuguese translation.
* Updated localized UI strings and tooltips to match the revised labels and clarify that the Trees KPI is a live count of current managed trees.

v0.1.4 | 2026-05-14
* Revised Swedish, German, and Russian translations — terminology aligned with base game wording and reviewed for accuracy across all panel labels, tooltips, and status messages


v0.1.3 | 2026-05-13
* Renamed the Forestry information KPI label from **Tree maturity** to **Maturity** to fit translations
* Fixed: The **Fertile tiles only** filter now also excludes tiles blocked by buildings or other entities
* Added experimental translation framework, including Swedish, Russian, and German translations
* Minor cosmetic corrections

v0.1.2 | 2026-05-04
* **AFDsettings.json** is no longer distributed inside the mod ZIP — it is generated automatically in the mod folder on first run, populated with the current defaults and inline documentation.
* Settings file now contains a **settingsVersion** stamp; when the mod version advances the file is automatically migrated while preserving user values.
* Added **afd_save_settings** console command to write current in-memory global defaults back to **AFDsettings.json** at any time.
* Added global defaults for whether the Forestry designations and Forestry information panels start expanded or collapsed, configurable via **AFDsettings.json** or console commands.

v0.1.1 | 2026-05-03
* Added concise license and attribution notices to source files and README.

v0.1.0 | 2026-05-03
* First public release of Kayser's Automatic Forestry Designations.
* Added Create designations and Clear designations controls directly to forestry towers.
* Automatically scans the selected tower area and places valid forestry designations on eligible 4x4 tiles.
* Clear removes only forestry designations inside the selected tower area and leaves other terrain designations alone.
* Supports per-tower placement options for fertile-only tiles, reachable tiles, existing terrain designations, max tiles per run, and harvest-ready tree marking.
* Uses vehicle pathability to prefer tiles reachable by TreePlanters and TreeHarvesters.
* Sorts designation candidates by driving distance so nearby reachable ground is filled first.
* Adds a collapsible Forestry information panel with tree count, estimated capacity, tree maturity, sustainable yield, and growth breakdown.
* Estimates tree capacity from actual plantable designation tiles instead of vanilla approximate capacity.
* Uses the tower's harvest threshold and game difficulty tree maturity settings in labels, charts, and yield estimates.
* Refreshes forestry information after creating or clearing designations and when the tower harvest threshold changes.
* Includes AFDsettings.json for startup defaults.
