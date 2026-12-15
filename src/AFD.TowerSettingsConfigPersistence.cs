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
using System.Globalization;
using System.IO;
using System.Text;
using CoI.AutoHelpers.Persistence;
using CoI.AutoHelpers.Preferences;
using Mafi.Core.Mods;
using Mafi.Collections;
using Mafi.Core;
using Mafi.Serialization;

namespace AutoForestryDesignations
{
    public static partial class AutoForestryDesignation
    {
        internal const string TowerSettingsConfigKey = "afdTowerSettingsStateJson";

        private const int TowerSettingsConfigSchemaVersion = 4;

        internal static void LoadTowerSettingsFromJsonStore(IModStateJsonStore store, ModJsonConfig config,
            string gameDataRoot, bool gameWasLoaded)
        {
            s_towerSettingsByEntityId.Clear();
            TowerTruckAssignments.ClearAll();
            Dict<string, object>? world = null;
            bool existingWorld = gameWasLoaded && !config.LoadedVersion.IsEmpty;
            if (gameWasLoaded)
            {
                try
                {
                    if (new JsonParser().Parse(new StringReader(store.LoadJson())) is Dict<string, object> root
                        && TryGetInt(root, "schemaVersion", out int schema) && schema >= 1 && schema <= TowerSettingsConfigSchemaVersion)
                    {
                        if (root.TryGetValue("worldSettings", out object raw)) world = raw as Dict<string, object>;
                        // Older saves can predate version tracking. A freshly added mod has
                        // the empty schema-4 container, even in an established world.
                        if (schema < TowerSettingsConfigSchemaVersion || world?.Count > 0) existingWorld = true;
                        if (root.TryGetValue("towerSettings", out object towers) && towers is object[] entries && entries.Length > 0)
                        {
                            existingWorld = true;
                            RestoreTowers(entries);
                        }
                    }
                    else s_log.Warning("Unsupported tower settings schema.");
                }
                catch (Exception ex) { s_log.Warning($"Cannot read tower settings: {ex.Message}"); }
            }
            InitializePreferences(config, gameDataRoot, existingWorld, world);
        }

        internal static void SaveTowerSettingsToJsonStore(IModStateJsonStore store)
        {
            string json = BuildTowerSettingsStateJsonForConfig(out int savedCount);
            ModStateJsonSaveResult result = store.SaveJson(json);
            if (!result.Succeeded)
            {
                s_log.Warning($"Persistence: failed to update {result.StorageKind} value '{result.StateKey}': {result.ErrorMessage}");
                return;
            }

            LogInfo($"Persistence: staged {savedCount} tower setting override record(s) in {store.StorageKind}.");
        }

        internal static string BuildTowerSettingsStateJsonForConfig()
        {
            return BuildTowerSettingsStateJsonForConfig(out int _);
        }

        private static string BuildTowerSettingsStateJsonForConfig(out int savedCount)
        {
            savedCount = 0;
            var sb = new StringBuilder();
            sb.Append("{\"schemaVersion\":");
            sb.Append(TowerSettingsConfigSchemaVersion.ToString(CultureInfo.InvariantCulture));
            sb.Append(",\"worldSettings\":{");
            bool firstSetting = true;
            foreach (var setting in AfdSetting.All)
            {
                if (setting.Player) continue;
                if (!firstSetting) sb.Append(',');
                firstSetting = false;
                AppendSetting(sb, setting, setting.Current());
            }
            sb.Append("},\"towerSettings\":[");

            // Combine entity IDs from tower settings overrides and truck assignments
            var allTowerIds = new HashSet<EntityId>(s_towerSettingsByEntityId.Keys);
            foreach (var towerId in TowerTruckAssignments.GetAllTowerIdsWithTrucks())
            {
                allTowerIds.Add(towerId);
            }

            bool first = true;
            foreach (var entityId in allTowerIds)
            {
                if (!entityId.IsValid)
                {
                    continue;
                }

                s_towerSettingsByEntityId.TryGetValue(entityId, out var settings);
                List<EntityId> truckIds = TowerTruckAssignments.GetTruckIdsForTower(entityId);

                if (settings == null && truckIds.Count == 0)
                {
                    continue;
                }

                if (!first)
                {
                    sb.Append(',');
                }

                first = false;
                savedCount++;
                sb.Append("{\"entityId\":");
                sb.Append(entityId.Value.ToString(CultureInfo.InvariantCulture));
                if (settings != null)
                    foreach (var item in settings)
                    {
                        sb.Append(',');
                        AppendSetting(sb, item.Key, item.Value);
                    }

                if (truckIds.Count > 0)
                {
                    sb.Append(",\"assignedTruckIds\":[");
                    bool firstTruck = true;
                    foreach (var tid in truckIds)
                    {
                        if (!firstTruck) sb.Append(',');
                        firstTruck = false;
                        sb.Append(tid.Value.ToString(CultureInfo.InvariantCulture));
                    }
                    sb.Append(']');
                }

                sb.Append('}');
            }

            sb.Append("]}");
            return sb.ToString();
        }

        private static void RestoreTowers(object[] entries)
        {
            foreach (object rawEntry in entries)
            {
                if (!(rawEntry is Dict<string, object> entry)
                    || !TryGetInt(entry, "entityId", out int entityIdValue)
                    || entityIdValue <= 0)
                {
                    continue;
                }

                EntityId towerId = new EntityId(entityIdValue);
                var settings = new Dictionary<AfdSetting, object>();
                foreach (var setting in AfdSetting.All)
                    if (setting.Tower && entry.TryGetValue(setting.Key, out object raw)
                        && PreferenceStore.Normalize(raw, setting.Factory) is object value && setting.Valid(value))
                        settings.Add(setting, value);
                if (settings.Count > 0) s_towerSettingsByEntityId[towerId] = settings;

                if (entry.TryGetValue("assignedTruckIds", out object rawTrucks) && rawTrucks is object[] truckArray)
                {
                    var truckIds = new List<EntityId>();
                    foreach (object item in truckArray)
                    {
                        if (item is int idVal && idVal > 0)
                        {
                            truckIds.Add(new EntityId(idVal));
                        }
                        else if (item is double dVal && dVal > 0)
                        {
                            truckIds.Add(new EntityId((int)dVal));
                        }
                        else if (item is long lVal && lVal > 0)
                        {
                            truckIds.Add(new EntityId((int)lVal));
                        }
                    }
                    if (truckIds.Count > 0)
                    {
                        TowerTruckAssignments.SetTruckIdsForTower(towerId, truckIds);
                    }
                }
            }
        }

        private static void AppendSetting(StringBuilder sb, AfdSetting setting, object value)
        {
            sb.Append('"').Append(setting.Key).Append("\":");
            if (value is bool enabled) sb.Append(enabled ? "true" : "false");
            else sb.Append(((int)value).ToString(CultureInfo.InvariantCulture));
        }

        private static bool TryGetInt(Dict<string, object> dict, string key, out int value)
        {
            value = 0;
            if (dict.TryGetValue(key, out object rawValue))
            {
                if (rawValue is int intValue)
                {
                    value = intValue;
                    return true;
                }

                if (rawValue is double doubleValue)
                {
                    value = (int)doubleValue;
                    return Math.Abs(value - doubleValue) < 0.0001d;
                }
            }

            return false;
        }
    }
}
