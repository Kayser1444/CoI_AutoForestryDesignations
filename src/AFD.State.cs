// Auto Forestry Designations
// Copyright (c) 2026 Kayser
// Licensed under the MIT License.
//
// Unofficial mod for Captain of Industry. Captain of Industry, MaFi Games, and
// related trademarks, code, and assets belong to MaFi Games. This repository is
// intended to contain only original mod code/configuration; if MaFi Games material
// is included by mistake, I intend to correct it promptly upon discovery or notice.
using System;
using System.Collections.Generic;
using Mafi;
using Mafi.Collections;
using Mafi.Core;
using Mafi.Core.Buildings.Forestry;
using Mafi.Core.Buildings.Towers;
using Mafi.Core.Entities;
using Mafi.Core.Input;
using Mafi.Core.PathFinding;
using Mafi.Core.Prototypes;
using Mafi.Core.Simulation;
using Mafi.Core.Terrain;
using Mafi.Core.Terrain.Designation;
using Mafi.Core.Terrain.Trees;
using Mafi.Core.Vehicles.TreeHarvesters;
using Mafi.Core.Vehicles.Trucks;
using Mafi.Core.World;
using Mafi.Unity.Terrain;
using Mafi.Unity.Trees;
using Mafi.Unity.Utils;
using UnityEngine;
using CoI.AutoHelpers.Logging;
using EntityId = Mafi.Core.EntityId;

namespace AutoForestryDesignations
{
    public static partial class AutoForestryDesignation
    {
        internal static readonly ModLogger s_log = new ModLogger("AFD");

        private static TerrainDesignationsManager? s_desigManager;
        private static TerrainDesignationProto? s_forestryProto;
        private static MonoBehaviour? s_coroutineHost;
        private static ProtosDb? s_protosDb;
        private static WorldMapManager? s_worldMapManager;
        private static IEntitiesManager? s_entitiesManager;
        private static ISimLoopEvents? s_simLoopEvents;
        private static IInputScheduler? s_inputScheduler;
        internal static IVehiclePathFindingManager? s_vehiclePathFindingManager;


        // Presence is the override. An explicit choice survives a matching world default.
        private static readonly Dictionary<EntityId, Dictionary<AfdSetting, object>> s_towerSettingsByEntityId = new();

        internal static void LogInfo(string message)
        {
            AfdDiagnostics.Info(s_log, message);
        }

        [System.Diagnostics.Conditional("DEBUG")]
        internal static void LogDebug(string message)
        {
            AfdDiagnostics.Debug(s_log, message);
        }

        internal static void LogTrace(string message)
        {
            AfdDiagnostics.Trace(s_log, message);
        }

        private static bool TryGetTowerEntityId(IAreaManagingTower tower, out EntityId entityId)
        {
            entityId = EntityId.Invalid;
            if (tower is IEntity entity && entity.Id.IsValid)
            {
                entityId = entity.Id;
                return true;
            }

            return false;
        }

        internal static object TowerValue(IAreaManagingTower? tower, AfdSetting setting)
        {
            if (tower != null && TryGetTowerEntityId(tower, out var id)
                && s_towerSettingsByEntityId.TryGetValue(id, out var values)
                && values.TryGetValue(setting, out var value)) return value;
            return setting.Current();
        }

        internal static bool HasOverride(IAreaManagingTower? tower, AfdSetting setting) =>
            tower != null && TryGetTowerEntityId(tower, out var id)
            && s_towerSettingsByEntityId.TryGetValue(id, out var values) && values.ContainsKey(setting);

        internal static void SetTowerValue(IAreaManagingTower tower, AfdSetting setting, object? value)
        {
            if (!setting.Tower || !TryGetTowerEntityId(tower, out var id)) return;
            object previous = TowerValue(tower, setting);
            if (value == null)
            {
                if (!s_towerSettingsByEntityId.TryGetValue(id, out var values)) return;
                values.Remove(setting);
                if (values.Count == 0) s_towerSettingsByEntityId.Remove(id);
            }
            else
            {
                if (!setting.Valid(value)) throw new ArgumentException(nameof(value));
                if (!s_towerSettingsByEntityId.TryGetValue(id, out var values))
                    s_towerSettingsByEntityId[id] = values = new();
                values[setting] = value;
            }
            if (setting == AfdSetting.TruckPoolingEnabled && !Equals(previous, TowerValue(tower, setting)))
                ApplyTruckPooling(tower, GetTowerTruckPoolingEnabled(tower));
        }

        internal static bool GetTowerTruckPoolingEnabled(IAreaManagingTower tower) =>
            tower != null && !tower.IsDestroyed && (bool)TowerValue(tower, AfdSetting.TruckPoolingEnabled);

        internal static void ChangeWorldValue(AfdSetting setting, object value)
        {
            if (Equals(setting.Current(), value)) return;
            setting.Apply(value);
            if (setting == AfdSetting.TruckPoolingEnabled && s_entitiesManager != null)
                foreach (var tower in s_entitiesManager.GetAllEntitiesOfType<ForestryTower>())
                    if (!HasOverride(tower, setting)) ApplyTruckPooling(tower, (bool)value);
        }

        private static void ApplyTruckPooling(IAreaManagingTower tower, bool value)
        {
            if (tower is ForestryTower ft)
            {
                if (value)
                {
                    var trucksToPool = new List<Truck>();
                    for (int i = 0; i < ft.AllVehicles.Count; i++)
                    {
                        if (ft.AllVehicles[i] is TreeHarvester harvester)
                        {
                            for (int j = 0; j < harvester.AllVehicles.Count; j++)
                            {
                                if (harvester.AllVehicles[j] is Truck truck)
                                {
                                    trucksToPool.Add(truck);
                                }
                            }
                        }
                    }
                    TowerTruckAssignments.AssignTrucksToTower(ft, trucksToPool, s_entitiesManager);
                }
                else
                {
                    TowerTruckAssignments.SetTruckIdsForTower(ft.Id, Array.Empty<EntityId>());
                    TowerTruckAssignments.RefreshTowerVehicleState(ft);
                }
            }
        }

        public static void Initialize(
            ITerrainDesignationsManager desigManager,
            ProtosDb protosDb,
            IWorldMapManager worldMapManager,
            MonoBehaviour coroutineHost,
            IEntitiesManager entitiesManager,
            ISimLoopEvents? simLoopEvents = null,
            IVehiclePathFindingManager? vehiclePathFindingManager = null,
            IInputScheduler? inputScheduler = null)
        {
            s_desigManager = desigManager as TerrainDesignationsManager;
            s_coroutineHost = coroutineHost;
            s_protosDb = protosDb;
            s_worldMapManager = worldMapManager as WorldMapManager;
            s_entitiesManager = entitiesManager;
            s_simLoopEvents = simLoopEvents;
            s_inputScheduler = inputScheduler;
            s_vehiclePathFindingManager = vehiclePathFindingManager;

            if (protosDb.TryGetProto(new Proto.ID("ForestryDesignator"), out TerrainDesignationProto proto))
                s_forestryProto = proto;
            else
                s_log.Warning("ForestryDesignator proto not found");
        }

        /// <summary>Returns true once Initialize has completed successfully.</summary>
        internal static bool IsInitialized => s_desigManager != null && s_coroutineHost != null;

        private static TreesRenderer? s_treesRenderer;
        internal static void SetTreesRenderer(TreesRenderer? renderer) => s_treesRenderer = renderer;
        internal static TreesRenderer? GetTreesRenderer() => s_treesRenderer;

        private static Action? s_clickSound;
        internal static void SetClickSound(Action? clickSound) => s_clickSound = clickSound;
        internal static void PlayClickSound()
        {
            if (s_clickSound != null)
            {
                try { s_clickSound(); } catch { }
            }
        }

        internal static TreesManager? GetTreesManager() => s_desigManager?.TreesManager;

        private static IActivator? s_harvestOverlayActivator;
        internal static void SetHarvestHighlightManager(TreeHarvestingHighlightManager? manager)
            => s_harvestOverlayActivator = manager?.CreateActivator();
        internal static void ActivateHarvestOverlayIfNeeded()
            => s_harvestOverlayActivator?.ActivateIfNotActive();
        internal static void DeactivateHarvestOverlay()
            => s_harvestOverlayActivator?.DeactivateIfActive();

        internal static UnityEngine.Coroutine? StartCoroutine(System.Collections.IEnumerator routine)
            => s_coroutineHost?.StartCoroutine(routine);
        internal static void StopCoroutine(UnityEngine.Coroutine? coroutine)
        {
            if (coroutine != null) s_coroutineHost?.StopCoroutine(coroutine);
        }

        internal static SimStep? GetCurrentSimStep() => s_simLoopEvents?.CurrentStep;

        internal static void ForgetTower(EntityId id) => s_towerSettingsByEntityId.Remove(id);
    }
}
