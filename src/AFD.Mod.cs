// Auto Forestry Designations
// Copyright (c) 2026 Kayser
// Licensed under the MIT License.
//
// Unofficial mod for Captain of Industry. Captain of Industry, MaFi Games, and
// related trademarks, code, and assets belong to MaFi Games. This repository is
// intended to contain only original mod code/configuration; if MaFi Games material
// is included by mistake, I intend to correct it promptly upon discovery or notice.
using System;
using System.Threading;
using HarmonyLib;
using Mafi;
using Mafi.Collections;
using Mafi.Core;
using Mafi.Core.Buildings.Forestry;
using Mafi.Core.Buildings.VehicleDepots;
using Mafi.Core.Vehicles.TreeHarvesters;
using Mafi.Core.Vehicles.Trucks;
using Mafi.Core.Entities;
using Mafi.Core.Game;
using Mafi.Core.GameLoop;
using Mafi.Core.Input;
using Mafi.Core.Mods;
using Mafi.Core.Simulation;
using Mafi.Core.Prototypes;
using Mafi.Core.Console;
using Mafi.Core.PathFinding;
using Mafi.Core.SaveGame;
using Mafi.Core.Terrain.Designation;
using Mafi.Core.Terrain.Trees;
using Mafi.Core.PathFinding.Goals;
using Mafi.Core.Vehicles;
using Mafi.Core.Vehicles.Jobs;
using Mafi.Core.World;
using Mafi.Unity.Terrain;
using Mafi.Unity.Trees;
using UnityEngine;
using Mafi.Localization;
using CoI.AutoHelpers.Logging;
using CoI.AutoHelpers.Persistence;
using CoI.AutoHelpers.Settings;
using Mafi.Unity;
using Mafi.Unity.Ui.Hud;
using Mafi.Unity.UiToolkit;

namespace AutoForestryDesignations;

public sealed class AutoForestryDesignationsMod : IMod, IDisposable
{
    private Harmony? m_harmony;
    private HarvestOverlay? m_harvestOverlay;
    private readonly ModSaveLifecycle m_saveLifecycle = new ModSaveLifecycle();
    private IGameLoopEvents? m_gameLoopEvents;
    private ISimLoopEvents? m_simLoopEvents;
    private ISaveManager? m_saveManager;
    private IModStateJsonStore? m_towerSettingsStateStore;
    private IModStateJsonStore? m_preAllocationsStateStore;
    private IEntitiesManager? m_entitiesManager;

    public string Name => "Auto Forestry Designations";

    public int Version => 1;

    public bool IsUiOnly => false;

    public Option<IConfig> ModConfig { get; set; }

    public ModManifest Manifest { get; }

    public static string ModVersion { get; private set; } = "?";

    public ModJsonConfig JsonConfig { get; }

    public AutoForestryDesignationsMod(ModManifest manifest)
    {
        Manifest = manifest;
        ModVersion = manifest.Version.ToString();
        JsonConfig = new ModJsonConfig(this);
    }

    public void RegisterPrototypes(ProtoRegistrator registrator)
    {
        m_harmony = new Harmony("com.auto-forestry-designations.mod");
        AutoForestryDesignation.Apply(m_harmony);
        PreAllocationPatches.Apply(m_harmony);
    }

    public void RegisterDependencies(DependencyResolverBuilder depBuilder, ProtosDb protosDb, bool gameWasLoaded)
    {
    }

    public void EarlyInit(DependencyResolver resolver)
    {
    }

    public static bool OnlyFertileTiles { get; private set; } = true;
    public static void SetOnlyFertileTiles(bool value) => OnlyFertileTiles = value;

    /// <summary>Skip tiles that already have a tree. Default: false.</summary>
    public static bool AvoidTilesWithTrees { get; private set; } = false;
    public static void SetAvoidTilesWithTrees(bool value) => AvoidTilesWithTrees = value;

    /// <summary>Skip flat 4x4 designation tiles. Default: false.</summary>
    public static bool AvoidFlatTiles { get; private set; } = false;
    public static void SetAvoidFlatTiles(bool value) => AvoidFlatTiles = value;

    /// <summary>When enabled, create designations only on candidates reachable by vehicle pathability.</summary>
    public static bool OnlyReachableTiles { get; private set; } = true;
    public static void SetOnlyReachableTiles(bool value) => OnlyReachableTiles = value;

    /// <summary>Sustainable wood target per in-game month. 0 = no target.</summary>
    public static int TargetYield { get; private set; } = 0;
    public static void SetTargetYield(int value) => TargetYield = Math.Max(0, value);

    /// <summary>After placing designations, mark harvest-ready trees in the area for harvest.</summary>
    public static bool MarkHarvestReadyForHarvest { get; private set; } = false;
    public static void SetMarkHarvestReadyForHarvest(bool value) => MarkHarvestReadyForHarvest = value;

    /// <summary>Default collapsed state for the Forestry designations inspector panel.</summary>
    public static bool ForestryDesignationsPanelCollapsed { get; private set; } = false;
    public static void SetForestryDesignationsPanelCollapsed(bool value) => ForestryDesignationsPanelCollapsed = value;

    /// <summary>Default collapsed state for the Forestry information inspector panel.</summary>
    public static bool ForestryInformationPanelCollapsed { get; private set; } = false;
    public static void SetForestryInformationPanelCollapsed(bool value) => ForestryInformationPanelCollapsed = value;

    /// <summary>When enabled, trucks assigned to forestry towers (or their harvesters) are pooled and balanced automatically. Default: true.</summary>
    public static bool TruckPoolingEnabled { get; private set; } = true;
    public static void SetTruckPoolingEnabled(bool value) => TruckPoolingEnabled = value;

    private static int s_forestryVehicleOptimizationsRequested = 1;

    /// <summary>Requested world setting. Vehicle behavior applies it at the next simulation update boundary. Default: true.</summary>
    public static bool ForestryVehicleOptimizations
        => Volatile.Read(ref s_forestryVehicleOptimizationsRequested) != 0;

    public static void SetForestryVehicleOptimizations(bool value)
    {
        int requested = value ? 1 : 0;
        if (Interlocked.Exchange(ref s_forestryVehicleOptimizationsRequested, requested) == requested)
            return;

        AutoForestryDesignation.LogInfo(value
            ? "Forestry vehicle optimizations enabled."
            : "Forestry vehicle optimizations disabled.");
    }

    public void Initialize(DependencyResolver resolver, bool gameWasLoaded)
    {
        try
        {
            // Enable console logging for easier debugging (must precede any log output)
            AutoForestryDesignation.s_log.EnableConsoleLogging();
            m_gameLoopEvents = resolver.Resolve<IGameLoopEvents>();
            m_simLoopEvents = resolver.Resolve<ISimLoopEvents>();
            m_saveManager = resolver.Resolve<ISaveManager>();
            m_gameLoopEvents.Terminate.AddNonSaveable(this, onGameTerminated);
            m_simLoopEvents.BeforeSave.AddNonSaveable(this, beforeSave);
            m_saveManager.OnSaveDone += onSaveDone;

            AutoForestryDesignation.s_log.RegisterAutoConsoleMirroring(this, m_gameLoopEvents, resolver.Resolve<GameConsoleCommandsExecutor>());
            RegisterRendererServices(resolver);

            ITerrainDesignationsManager desigManager = resolver.Resolve<ITerrainDesignationsManager>();
            IVehiclePathFindingManager vehiclePathFindingManager = resolver.Resolve<IVehiclePathFindingManager>();
            ProtosDb protosDb = resolver.Resolve<ProtosDb>();
            IWorldMapManager worldMapManager = resolver.Resolve<IWorldMapManager>();
            IEntitiesManager entitiesManager = resolver.Resolve<IEntitiesManager>();
            AutoForestryDesignationsTicker ticker = new GameObject("AutoForestryDesignationsTicker").AddComponent<AutoForestryDesignationsTicker>();
            UnityEngine.Object.DontDestroyOnLoad(ticker.gameObject);
            m_entitiesManager = entitiesManager;
            DepotCache.Start(entitiesManager, m_gameLoopEvents);
            m_entitiesManager.EntityRemoved.AddNonSaveable(this, onEntityRemoved);

            AutoForestryDesignation.InitializeReachability(protosDb, resolver.Resolve<IVehicleSurfaceProvider>());
            AutoForestryDesignation.Initialize(
                desigManager,
                protosDb,
                worldMapManager,
                ticker,
                entitiesManager,
                m_simLoopEvents,
                vehiclePathFindingManager,
                resolver.Resolve<IInputScheduler>());
            m_towerSettingsStateStore = ModStateJsonStores.CreateDefault(JsonConfig, AutoForestryDesignation.TowerSettingsConfigKey);
            AutoForestryDesignation.LoadTowerSettingsFromJsonStore(m_towerSettingsStateStore, JsonConfig,
                resolver.Resolve<IFileSystemHelper>().GameDataRootDirPath, gameWasLoaded);
            AutoForestryDesignation.InitializeVehicleOptimizations(
                resolver.Resolve<ITreesManager>(),
                resolver.Resolve<TreeHarvestingJob.Factory>(),
                resolver.Resolve<NavigateToJob.Factory>(),
                resolver.Resolve<TreeVehicleGoal.Factory>(),
                resolver.Resolve<PlantingVehicleGoal.Factory>(),
                resolver.Resolve<UnreachableTerrainDesignationsManager>(),
                resolver.Resolve<IVehiclesManager>());
            m_simLoopEvents.UpdateStart.AddNonSaveable(this, AutoForestryDesignation.VehicleOptimizationsUpdateStart);
            TowerTruckAssignments.ReconcileAndPurgeStaleEntries(entitiesManager);

            m_preAllocationsStateStore = ModStateJsonStores.CreateDefault(JsonConfig, "afdPendingVehicleAllocations");
            PendingVehicleAllocations.LoadFromJsonStore(m_preAllocationsStateStore);
            PendingVehicleAllocations.ReconcileQueues(entitiesManager);
        }
        catch (Exception ex)
        {
            unsubscribeWorldEvents();
            AutoForestryDesignation.s_log.Exception(ex, "AutoForestryDesignations init");
        }
    }

    private void beforeSave()
    {
        if (m_entitiesManager != null)
        {
            TowerTruckAssignments.ReconcileAndPurgeStaleEntries(m_entitiesManager);
        }

        IModStateJsonStore store = m_towerSettingsStateStore
            ?? ModStateJsonStores.CreateDefault(JsonConfig, AutoForestryDesignation.TowerSettingsConfigKey);
        m_towerSettingsStateStore = store;
        AutoForestryDesignation.SaveTowerSettingsToJsonStore(store);

        if (m_preAllocationsStateStore != null)
        {
            if (m_entitiesManager != null)
            {
                PendingVehicleAllocations.ReconcileQueues(m_entitiesManager);
            }
            PendingVehicleAllocations.SaveToJsonStore(m_preAllocationsStateStore);
        }

        AutoForestryDesignation.BeforeVehicleOptimizationsSave();
        m_saveLifecycle.BeforeVanillaSave();
    }

    private void onSaveDone(SaveResult result)
    {
        m_saveLifecycle.AfterVanillaSave();
    }

    private void onGameTerminated()
    {
        unsubscribeWorldEvents();
        m_saveLifecycle.DisposeRuntime();
        PendingVehicleAllocations.ClearAll();
        TowerTruckAssignments.ClearAll();
        AutoForestryDesignation.ClearVehicleOptimizations();
    }

    private void unsubscribeWorldEvents()
    {
        m_harvestOverlay?.Dispose();
        m_harvestOverlay = null;
        DepotCache.Stop();
        if (m_gameLoopEvents != null)
        {
            try { m_gameLoopEvents.Terminate.RemoveNonSaveable(this, onGameTerminated); }
            catch { }
            m_gameLoopEvents = null;
        }

        if (m_simLoopEvents != null)
        {
            try { m_simLoopEvents.BeforeSave.RemoveNonSaveable(this, beforeSave); }
            catch { }
            try { m_simLoopEvents.UpdateStart.RemoveNonSaveable(this, AutoForestryDesignation.VehicleOptimizationsUpdateStart); }
            catch { }
            m_simLoopEvents = null;
        }

        if (m_saveManager != null)
        {
            try { m_saveManager.OnSaveDone -= onSaveDone; }
            catch { }
            m_saveManager = null;
        }

        if (m_entitiesManager != null)
        {
            try { m_entitiesManager.EntityRemoved.RemoveNonSaveable(this, onEntityRemoved); }
            catch { }
            m_entitiesManager = null;
        }
    }

    private void onEntityRemoved(IEntity entity)
    {
        if (entity is ForestryTower tower)
        {
            AutoForestryDesignation.ForgetTower(tower.Id);
            TowerTruckAssignments.OnTowerDestroyed(tower.Id);
            PendingVehicleAllocations.OnTowerDestroyed(tower.Id);
        }
        else if (entity is Truck truck)
        {
            TowerTruckAssignments.OnTruckDestroyed(truck.Id, m_entitiesManager);
        }
        else if (entity is TreeHarvester harvester)
        {
            TowerTruckAssignments.OnHarvesterRemoved(harvester, m_entitiesManager);
        }
        else if (entity is IEntityAssignedWithVehicles)
        {
            PendingVehicleAllocations.OnTowerDestroyed(entity.Id);
        }
        else if (entity is VehicleDepotBase)
        {
            PendingVehicleAllocations.OnDepotDestroyed(entity.Id);
        }
    }

    private void RegisterRendererServices(DependencyResolver resolver)
    {
        IGameLoopEvents gameLoopEvents = resolver.Resolve<IGameLoopEvents>();
        gameLoopEvents.RegisterRendererInitState(this, () =>
        {
            AutoForestryDesignation.s_log.Info($"AutoForestryDesignations v{ModVersion} | dll: {ModLogger.GetDllBuildTimestamp(typeof(AutoForestryDesignationsMod).Assembly)}");
            AutoForestryDesignation.LogInfo($"Diagnostics: {AfdDiagnostics.Describe()}.");
            // The native loader merged mod translations after prototype registration.
            // Build our UI afterwards; LocStr stays live, but formatted UI text does not.
            AutoForestryDesignation.LogDebug($"Localization: native mod translations, culture='{LocalizationManager.CurrentLangInfo.CultureInfoId}'.");
            RegisterSettingsTabs(resolver);
            try
            {
                m_harvestOverlay = new HarvestOverlay(resolver, gameLoopEvents);
            }
            catch (Exception ex)
            {
                AutoForestryDesignation.s_log.Exception(ex, "Harvest overlay initialization");
            }
            try
            {
                AutoForestryDesignation.SetTreesRenderer(resolver.Resolve<TreesRenderer>());
                AutoForestryDesignation.LogDebug("TreesRenderer resolved successfully.");
            }
            catch (Exception ex)
            {
                AutoForestryDesignation.s_log.Warning($"TreesRenderer not available at renderer init: {ex.Message}");
            }
            try
            {
                var uiRoot = resolver.Resolve<Mafi.Unity.UiToolkit.UiRoot>();
                var clickSound = CoI.AutoHelpers.Compatibility.UiAudio.Bind(uiRoot, "ButtonClick");
                AutoForestryDesignation.SetClickSound(clickSound);
                AutoForestryDesignation.LogDebug("ButtonClick audio source resolved successfully.");
            }
            catch (Exception ex)
            {
                AutoForestryDesignation.s_log.Warning($"ButtonClick audio source not available at renderer init: {ex.Message}");
            }
            try
            {
                AutoForestryDesignation.SetHarvestHighlightManager(resolver.Resolve<TreeHarvestingHighlightManager>());
                AutoForestryDesignation.LogDebug("TreeHarvestingHighlightManager resolved successfully.");
            }
            catch (Exception ex)
            {
                AutoForestryDesignation.s_log.Warning($"TreeHarvestingHighlightManager not available at renderer init: {ex.Message}");
            }
        });
    }

    private static void RegisterSettingsTabs(DependencyResolver resolver)
    {
        try
        {
            ModSettings.EnsureInitialized(
                resolver.Resolve<HudController>(),
                resolver.Resolve<UiRoot>(),
                resolver.Resolve<IRootEscapeManager>());

            AfdModSettingsTab.Register();
        }
        catch (Exception ex)
        {
            AutoForestryDesignation.s_log.Exception(ex, "AFD settings tab registration");
        }
    }


    public void MigrateJsonConfig(VersionSlim savedVersion, Dict<string, object> savedValues)
    {
    }

    public void Dispose()
    {
        unsubscribeWorldEvents();
        m_saveLifecycle.DisposeRuntime();
        m_harmony?.UnpatchAll("com.auto-forestry-designations.mod");
    }
}
