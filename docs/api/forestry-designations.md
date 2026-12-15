# AFD public API — Forestry designations

This document covers the public API surface of AutoForestryDesignations.

All members are `static` on `AutoForestryDesignations.AutoForestryDesignationsApi`.

---

## Guard

```csharp
bool IsInitialized
```

Returns `true` once AFD has finished initializing. Check this before calling any
designation or panel method from early-init code.

## Forestry tower truck pool

```csharp
void RegisterTruckPoolEligibility(string prototypeId, bool eligible)
```

Call during prototype registration, before AFD restores tower assignments.
This method works even when `IsInitialized` is false. Pass the exact, case-sensitive
truck prototype ID and `false` to exclude a specialist. Passing `true` restores
normal eligibility without assigning a truck to a tower.

Prototypes are eligible by default, with legacy exclusions for KPIE Foragers and Miners.
The last call for an ID wins. Registrations
remain in memory across world assignment resets and are never saved. Register
at startup because changing eligibility does not immediately reassign trucks.

---

## Designation operations

```csharp
void CreateDesignationsForTower(IAreaManagingTower tower)
void CreateDesignationsForTower(IAreaManagingTower tower, bool overrideTerrainDesignations)
```

The original method preserves existing terrain designations. Pass
`overrideTerrainDesignations: true` to request the same replacement behavior
as Shift-click for one scan. The flag is captured when the scan starts and
all other filters still apply. The coroutine may span several frames.

A tower inherits each world setting until the player explicitly overrides it.
With reachability enabled, AFD checks each potential planting site against
every loaded tree planter and harvester profile. AFD tries the normal working
distance first. If that fails for a particular site and vehicle, it tries the
game’s retry distance and height limits once. Only a failed first attempt can
contribute a retry distance to the plot's driving estimate. A finite target plans toward
sustainable wood output per month. Zero means no target.

```csharp
void ClearDesignationsForTower(IAreaManagingTower tower)
```

Removes all AFD-placed forestry designations inside the tower's area.

---

## Panel builders

Use these to embed AFD's inspector panels inside a custom inspector layout.

```csharp
PanelWithHeader BuildDesignationPanel(Func<IAreaManagingTower?> getTower, object key)
```

Builds the **Forestry designations** panel (create / clear buttons and per-tower
settings toggles). Pass an opaque `key` (typically your inspector instance) that
is used to identify this panel for refresh operations.

```csharp
void RefreshDesignationPanel(object key)
```

Refreshes the display values of a previously built Forestry designations panel.
Call this when the inspector activates or switches to a different tower.

```csharp
PanelWithHeader BuildForestryInfoPanel(Func<IAreaManagingTower?> getTower, object key)
```

Builds the **Forestry information** panel (tree count, maturity, sustainable
yield, estimated capacity, growth distribution). The panel's built-in refresh
button triggers a re-scan of tree data.

```csharp
void RefreshForestryInfoPanel(object key)
```

Refreshes the display values of a previously built Forestry information panel.

Pass the same `key` to all panel-builder and refresh calls for a given inspector
instance.

---

## What is not public API

The following are intentionally internal and should not be treated as stable
integration points:

- the designation scan coroutine and its filtering pipeline
- pathability search internals (`s_pathabilitySearchDirections`, BFS logic)
- per-tower override storage and mutation
- tree data sampling and growth bucket calculation internals
- the parsing details of `AFDsettings.json`
- `AfdLocalization` static class members

If you need integration hooks in one of those areas, add or request a dedicated
API entry point instead of binding to internal classes.
