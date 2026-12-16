// Auto Forestry Designations
// Copyright (c) 2026 Kayser
// Licensed under the MIT License.
//
// Unofficial mod for Captain of Industry. Captain of Industry, MaFi Games, and
// related trademarks, code, and assets belong to MaFi Games. This repository is
// intended to contain only original mod code/configuration; if MaFi Games material
// is included by mistake, I intend to correct it promptly upon discovery or notice.
// Auto Forestry Designations - Settings Loading and Parsing
using System;
using System.IO;
using CoI.AutoHelpers.Preferences;
using CoI.AutoHelpers.Settings;
using Mafi.Collections;
using Mafi.Core.Mods;
using Mafi.Localization;
using Mafi.Serialization;
using L = AutoForestryDesignations.AfdLocalization;
using Mod = AutoForestryDesignations.AutoForestryDesignationsMod;

namespace AutoForestryDesignations;

internal sealed class AfdSetting
{
    internal readonly string Key, ConfigKey;
    internal readonly object Factory;
    internal readonly LocStr Label, Tip;
    internal readonly Func<object> Current;
    internal readonly Action<object> Apply;
    internal readonly bool Player, Tower;
    internal object Preferred;

    private AfdSetting(string key, object factory, LocStr label, LocStr tip, Func<object> current,
        Action<object> apply, bool player = false, bool tower = true)
    {
        Key = key;
        ConfigKey = System.Text.RegularExpressions.Regex.Replace(key, "[A-Z]", "_$0").ToLowerInvariant();
        Preferred = Factory = factory;
        Label = label;
        Tip = tip;
        Current = current;
        Apply = apply;
        Player = player;
        Tower = tower && !player;
    }

    internal bool Valid(object value) => Factory is int ? value is int n && n >= 0 : value is bool;

    internal static readonly AfdSetting OnlyFertileTiles = new("onlyFertileTiles", true,
        L.OnlyFertileTilesLabel, L.OnlyFertileTilesTip,
        () => Mod.OnlyFertileTiles, v => Mod.SetOnlyFertileTiles((bool)v));
    internal static readonly AfdSetting AvoidTilesWithTrees = new("avoidTilesWithTrees", false,
        L.SettingsAvoidTilesWithTreesLabel, L.SettingsAvoidTilesWithTreesTip,
        () => Mod.AvoidTilesWithTrees, v => Mod.SetAvoidTilesWithTrees((bool)v));
    internal static readonly AfdSetting AvoidFlatTiles = new("avoidFlatTiles", false,
        L.AvoidFlatTilesLabel, L.AvoidFlatTilesTip,
        () => Mod.AvoidFlatTiles, v => Mod.SetAvoidFlatTiles((bool)v));
    internal static readonly AfdSetting OnlyReachableTiles = new("onlyReachableTiles", true,
        L.OnlyReachableTilesLabel, L.OnlyReachableTilesTip,
        () => Mod.OnlyReachableTiles, v => Mod.SetOnlyReachableTiles((bool)v));
    internal static readonly AfdSetting TargetYield = new("targetYield", 0,
        L.TargetYieldLabel, L.TargetYieldTip,
        () => Mod.TargetYield, v => Mod.SetTargetYield((int)v));
    internal static readonly AfdSetting MarkHarvestReadyForHarvest = new("markHarvestReadyForHarvest", false,
        L.SettingsMarkHarvestReadyLabel, L.SettingsMarkHarvestReadyTip,
        () => Mod.MarkHarvestReadyForHarvest, v => Mod.SetMarkHarvestReadyForHarvest((bool)v));
    internal static readonly AfdSetting TruckPoolingEnabled = new("truckPoolingEnabled", true,
        L.TruckPoolingLabel, L.TruckPoolingTip,
        () => Mod.TruckPoolingEnabled, v => Mod.SetTruckPoolingEnabled((bool)v));
    internal static readonly AfdSetting ForestryVehicleOptimizations = new("forestryVehicleOptimizations", true,
        L.ForestryVehicleOptimizationsLabel, L.ForestryVehicleOptimizationsTip,
        () => Mod.ForestryVehicleOptimizations, v => Mod.SetForestryVehicleOptimizations((bool)v), tower: false);
    internal static readonly AfdSetting ForestryDesignationsPanelCollapsed = new("forestryDesignationsPanelCollapsed", false,
        L.SettingsForestryPanelCollapsedLabel, L.SettingsForestryPanelCollapsedTip,
        () => Mod.ForestryDesignationsPanelCollapsed, v => Mod.SetForestryDesignationsPanelCollapsed((bool)v), player: true);
    internal static readonly AfdSetting ForestryInformationPanelCollapsed = new("forestryInformationPanelCollapsed", false,
        L.SettingsInfoPanelCollapsedLabel, L.SettingsInfoPanelCollapsedTip,
        () => Mod.ForestryInformationPanelCollapsed, v => Mod.SetForestryInformationPanelCollapsed((bool)v), player: true);
    internal static readonly AfdSetting[] All =
    {
        OnlyFertileTiles,
        AvoidTilesWithTrees,
        AvoidFlatTiles,
        OnlyReachableTiles,
        TargetYield,
        MarkHarvestReadyForHarvest,
        TruckPoolingEnabled,
        ForestryVehicleOptimizations,
        ForestryDesignationsPanelCollapsed,
        ForestryInformationPanelCollapsed
    };
}

public static partial class AutoForestryDesignation
{
    private static PreferenceStore s_preferences = null!;
    internal static bool CloudEnabled => s_preferences.CloudEnabled;
    internal static void SetCloudEnabled(bool enabled) => s_preferences.SetCloudEnabled(enabled);

    private static void InitializePreferences(ModJsonConfig config, string gameDataRoot, bool existingWorld,
        Dict<string, object>? world)
    {
        s_preferences = PreferenceUi.ForPlayer(config.ModId);
        SteamPreferences.Attach(s_preferences, localOnly: "diagnosticLevel");
        string path = ModSettingsFile.GetPath(gameDataRoot, config.ModId, "AFDsettings.json");
        var legacy = new Dict<string, object>();
        try
        {
            if (s_preferences.NeedsLegacyImport && File.Exists(path))
            {
                string json = File.ReadAllText(path);
                legacy = new JsonParser().Parse(new StringReader(json)) as Dict<string, object>
                    ?? throw new InvalidDataException("Expected a settings object.");
                s_preferences.BeginLegacyImport(json);
            }
        }
        catch (Exception ex) { s_log.Warning($"Cannot read legacy settings: {ex.Message}"); }

        legacy.TryGetValue("diagnosticLevel", out object diagnostic);
        string level = (string)s_preferences.Import("diagnosticLevel", false, "Default",
            v => AfdDiagnostics.IsValid((string)v), diagnostic, null, existingWorld);
        AfdDiagnostics.TryApplyConfiguredLevel(level, out _);
        foreach (var setting in AfdSetting.All)
        {
            legacy.TryGetValue(setting.Key, out object previous);
            object? saved = null;
            if (existingWorld) world?.TryGetValue(setting.Key, out saved);
            setting.Preferred = s_preferences.Import(setting.Key, !setting.Player, setting.Factory, setting.Valid,
                previous, saved, existingWorld);
            object value = setting.Preferred;
            if (!setting.Player)
            {
                object configured = config.Parameters.TryGetValue(setting.ConfigKey, out var param)
                    ? param.CurrentValue : setting.Factory;
                value = PreferenceStore.SeedWorld(configured, setting.Factory, value, existingWorld);
                if (PreferenceStore.Normalize(saved, setting.Factory) is object restored && setting.Valid(restored))
                    value = restored;
                if (!existingWorld && !Equals(value, configured) && !config.TrySetValue(setting.ConfigKey, value, out string error))
                    s_log.Warning($"Cannot initialize {setting.Key}: {error}");
            }
            setting.Apply(setting.Valid(value) ? value : setting.Factory);
        }
        s_preferences.FinishLegacyImport(path, message => s_log.Warning(message));
        s_preferences.Flush();
    }

    internal static void SaveDiagnostics()
    {
        s_preferences.Set("diagnosticLevel", false, AfdDiagnostics.ConfiguredLevel, "Default");
        s_preferences.Flush();
    }

    internal static void SetPreference(AfdSetting setting, object value, bool flush = true)
    {
        setting.Preferred = value;
        if (setting.Player) setting.Apply(value);
        s_preferences.Set(setting.Key, !setting.Player, value, setting.Factory);
        if (flush) s_preferences.Flush();
    }

    internal static void SaveNewWorldDefaults()
    {
        foreach (var setting in AfdSetting.All)
            if (!setting.Player) SetPreference(setting, setting.Current(), flush: false);
        s_preferences.Flush();
    }
}
