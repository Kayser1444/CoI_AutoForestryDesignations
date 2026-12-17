# Forestry settings and reachability checks

## Repeatable checks

From the AFD directory, build Debug and run the offline checks against the installed game assemblies.

```powershell
dotnet build AutoForestryDesignations.sln -c Debug
dotnet run --project tools/ForestryContracts
dotnet run --project ../CoI_AutoHelpers/tools/PreferenceContracts
$managed = 'C:\Program Files (x86)\Steam\steamapps\common\Captain of Industry\Captain of Industry_Data\Managed'
dotnet run --project tools/LocalizationContracts -- $managed bin/Debug/net48/AutoForestryDesignations.dll .
```

The forestry checks load the compiled mod and vanilla config reader, use a test tower and sample terrain, and exercise override persistence, truck IDs, resets, retired keys, configuration defaults, the public overloads and working distances. The AH runner uses temporary files and in-memory preferences to exercise cleanup, missing markers, dropped writes, edits, resets and restart detection.

## Live checks on 15 December 2026

- A temporary diagnostic in a Debug build constructed all three settings pages and a tower inspector panel in the paused ATD test 2 save from 12 December at 10-21-27. The tower-area sample included 2,300 candidate plots. All passed the distance checks with one shared movement profile and working distances of 5 and 7. The test only computed distances. It placed no designations.
- Loading the Strategic Marina save from 31 October at 10-44-46 in the same process produced a second movement profile with a working distance of 2 for KPIE. The external AFD settings file remained present. This fixture had no tower with a managed area for the probe.
- After removing the temporary diagnostic and rebuilding, a fresh game process loaded the same ATD test 2 save. The external AFD settings file was gone after verification. The mod-root copy remained. All three groups printed by `afd_get_settings` matched the first load. `afd_localization_inspect true` opened the shared window and reported all three AFD tabs and both personal controls. Both test sessions closed normally without saving.
- The seven non-English bundles passed offline language-switch checks. Live UI checks used English. A legacy BDT file was unavailable for a live import.

## Comparing old and new reachability in Debug

Pause the game and run `afd_compare_reachability`. Keep the game paused until the log shows `[AFD] COMPARE complete`. Use `afd_compare_reachability true` to include terrain samples. The command never places or removes designations.

- `towerNN-open` skips existing designations. `towerNN-rebuild` also considers existing forestry plots. Both use the saved tower's fertility, tree and flatness filters and assume reachability filtering is enabled. Both count eligible 4×4 plots before any target yield limit.
- `gridX_Y-rebuild` uses non-overlapping 128×128 tile windows. Each starts at a fertile plot near the center with a pathable center tile for all profiles. Empty windows and those without a suitable start are omitted. These are hypothetical starts without a tower footprint.
- The baseline uses the old default 3×3 driving test for the first planter, falling back to the first harvester. Unlimited scans include the old enclosed-gap rule. The scanner now retries only the sites and profiles that have no valid normal stop. It uses the game’s default extra radius (two tiles on build 633) with the height interval extended by one tile on each side. Both bounds remain exclusive. The diagnostic independently checks each target and verifies that the classification agrees.
- `old` is the 3×3 baseline, `strict` counts plots accepted before retry and `new` includes the retry. `recovered` counts old plots restored by retry. `extra` counts plots accepted only on retry that the baseline also missed. Check `new = strict + recovered + extra`.
- `lost` and `gained` count plots unique to the old and new checks respectively. Among losses, `heightOnly` counts plots that pass with height ignored, `empty` counts plots without a tree or plantable site, and `one` and `few` count plots with one or up to four failed sites. Counts can overlap. `failed` groups losses by the combination of failing working distances in tiles.
- `CMAP` rows record changed areas up to 20,000 plots in order of increasing X, then Y. B means all three checks, L old only, G accepted on the first attempt but missed by the old test, R recovered old plot, A added only on retry, X none and a dot means excluded before reachability.

### Initial comparison without retries on 15 December 2026

| Sample | Areas | Old | New | Lost | Gained |
| --- | ---: | ---: | ---: | ---: | ---: |
| ATD test 2 and AFD test 1, actual tower areas including existing plots | 4 | 5,907 | 5,892 | 72 | 57 |
| New Haven, terrain sample | 32 | 16,184 | 16,150 | 256 | 222 |
| You Shall Not Pass, terrain sample | 32 | 7,356 | 7,204 | 318 | 166 |
| Dragontail Isle, terrain sample | 35 | 15,323 | 15,223 | 300 | 200 |
| Shattered Isles with KPIE, terrain sample | 47 | 12,453 | 12,314 | 257 | 118 |

Keep actual towers and terrain samples separate because their ground can overlap. Of the 72 tower losses, 24 had no target and 48 failed only on height. Of the 1,131 terrain losses, 1,079 failed only on height. The radius-2 profile alone excluded 25 old plots on Shattered Isles. These measurements cover eligibility at nominal working distances. They do not measure vehicle retries, completed jobs or wood yield.

### Single retry comparison on 15 December 2026

Game 0.8.8d build 633, AFD 0.5.2 Debug. Run the terrain comparison on ATD test 2 (12 December, 10-21-27), AFD YSNP test (18 July, 10-56-51), Dragontail test (3 September, 22-36-03) and Revitalized Reef (4 December, 17-56-20). Also run the tower-only comparison on AFD test 1 (24 May, 10-27-33). All saves are from 2026.

All 150 areas matched the earlier candidate, old and first-attempt counts. Where the original log contained a plot map, the old and first-attempt classifications matched at every plotted position.

| Sample | Areas | Old | First attempt | With retry | Recovered | Extra | Still lost |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Existing tower areas including forestry plots | 4 | 5,907 | 5,892 | 5,989 | 34 | 63 | 38 |
| New Haven | 32 | 16,184 | 16,150 | 16,627 | 185 | 292 | 71 |
| You Shall Not Pass | 32 | 7,356 | 7,204 | 7,727 | 209 | 314 | 109 |
| Dragontail Isle | 35 | 15,323 | 15,223 | 15,731 | 206 | 302 | 94 |
| Shattered Isles with KPIE | 47 | 12,453 | 12,314 | 12,751 | 174 | 263 | 83 |
| All terrain windows | 146 | 51,316 | 50,891 | 52,836 | 774 | 1,171 | 357 |
| Under 100 old plots | 64 | 1,680 | 1,528 | 1,845 | 119 | 198 | 118 |
| 100–499 old plots | 32 | 9,191 | 8,966 | 9,750 | 321 | 463 | 134 |
| 500 or more old plots | 50 | 40,445 | 40,397 | 41,241 | 334 | 510 | 105 |

The retry added 1,945 eligible terrain plots. Of the 357 old plots still excluded, 345 would pass without the height limits. Among the four actual towers, 24 lost plots had no tree or potential planting site and 14 failed only on height. The last three rows group the same terrain windows by the old plot count. The comparison ran while paused and did not measure actual vehicle trips or wood production.

### Live forestry jobs on 15 December 2026

On 0.8.8d build 633, AFD test 1 (24 May 2026, 10-27-33) contained 97 plots accepted only after retry. The three actual towers had 23, 33 and 41 such plots. A temporary Debug probe recorded every site in those plots where at least one profile failed the first attempt. It ran all five loaded models at all 307 positions. No probe code is included in AFD.

| Vehicle prototype | Jobs | Pathfinder retries | Successful jobs |
| --- | ---: | ---: | ---: |
| TreeHarvesterT1 | 307 | 169 | 307 |
| TreeHarvesterT2 | 307 | 170 | 307 |
| TreeHarvesterT2H | 307 | 169 | 307 |
| TreePlanterT1 | 307 | 263 | 307 |
| TreePlanterT1H | 307 | 263 | 307 |

- A total of 290 positions in 90 plots supported tower planting and harvesting. On tower 36, 17 more positions were individually plantable but their seven 4×4 designations each had one or more infertile tiles. The tower refused planting there before any trip. A second load with instant building off confirmed manual planting at all 17 and tower harvesting at those same coordinates. The results count each model and site once, using the first run for the 290 tower-ready sites and the second for the remaining 17.
- The pathfinder retried 1,034 jobs. The scanner predicted every retry except one extra retry by TreeHarvesterT2 at (888, 1508), which also completed. The observation came from the navigation task's retry number for the matching vehicle and target.
- Each fresh vehicle started at the scanner's pathable origin near the tower. The probe cleared nearby trees for spacing, added missing forestry designations and assigned vanilla jobs directly. Planters received a sapling. Harvesters received a mature tree of the same species at the tested position. The probe required a completed job, a counter increment and either a new tree and consumed sapling or a removed tree with wood in cargo. It did not substitute navigation or change working limits.
- Both sessions used unsaved simulation state. The test did not cover autonomous target selection, normal growth, delivery to trucks, KPIE vehicles or all possible terrain. Turning off the fertility filter can admit mixed plots that need terrain improvement before the tower will plant.

## Shift-click regression in 0.6.1

On 17 December 2026, Kayser confirmed the fix passed in-game testing. The offline check compared the compiled button binding with Unity's pointer activation rules. A plain left-click worked in both versions. Shift + left-click failed in 0.6.0 and passed in 0.6.1.

## Interactive checks

1. Hold Shift away from the Create designations button, then hover and release Shift. Verify that only the hovered button changes color and the label and size remain stable.
2. Set **Target yield** to ∞ and place a leveling order on an otherwise eligible plot in the tower area. Click **Create designations** normally and verify the order stays. Hold Shift through the left-button release on the red button, then release Shift during the scan. Verify the plot gets a forestry designation. The color change alone does not establish that the click started a scan. Repeat with the other Shift key. A subsequent plain click must again protect new terrain orders.
3. Save and reopen a disposable world with an explicit override equal to the world setting. Change the world setting, check that the tower stays pinned, then reset it and confirm inheritance.
