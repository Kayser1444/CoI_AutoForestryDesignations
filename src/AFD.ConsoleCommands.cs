// Auto Forestry Designations
// Copyright (c) 2026 Kayser
// Licensed under the MIT License.
//
// Unofficial mod for Captain of Industry. Captain of Industry, MaFi Games, and
// related trademarks, code, and assets belong to MaFi Games. This repository is
// intended to contain only original mod code/configuration; if MaFi Games material
// is included by mistake, I intend to correct it promptly upon discovery or notice.
// Auto Forestry Designations - In-Game Console Commands
using System.Text;
using Mafi;
using Mafi.Core.Console;

namespace AutoForestryDesignations;

/// <summary>
/// Registers AFD console commands. Automatically discovered via [GlobalDependency] scanning.
/// Command names are derived from method names using camelCase tokenization (e.g. afdSetTargetYield -> afd_set_target_yield).
/// </summary>
[GlobalDependency(RegistrationMode.AsSelf, false, false)]
public sealed class AfdConsoleCommands
{
    [ConsoleCommand(true, false, "Prints AFD settings by scope.", null)]
    private string afdGetSettings()
    {
        var sb = new StringBuilder();
        sb.AppendLine("[AFD] Player preferences");
        sb.AppendLine($"  DiagnosticLevel = {AfdDiagnostics.Describe()}");
        foreach (var item in AfdSetting.All)
            if (item.Player) sb.AppendLine($"  {item.Key} = {item.Current()}");
        sb.AppendLine("World settings");
        foreach (var item in AfdSetting.All)
            if (!item.Player) sb.AppendLine($"  {item.Key} = {item.Current()}");
        sb.AppendLine("New world defaults");
        foreach (var item in AfdSetting.All)
            if (!item.Player) sb.AppendLine($"  {item.Key} = {item.Preferred}");
        return sb.ToString();
    }

    [ConsoleCommand(true, false, "Gets or sets the persistent AFD diagnostic level. Allowed: default, warning, info, debug, trace.", "afd_diagnostic_level")]
    private string afdDiagnosticLevel(string value = "")
    {
        if (string.IsNullOrWhiteSpace(value))
            return ReportCurrentValue($"Diagnostic level: {AfdDiagnostics.Describe()}.");

        if (!AfdDiagnostics.TryApplyConfiguredLevel(value, out string error))
            return $"[AFD] Invalid diagnostic level '{value}'. {error}";

        AutoForestryDesignation.SaveDiagnostics();
        return $"[AFD] Diagnostic level saved: {AfdDiagnostics.Describe()}.";
    }

    [ConsoleCommand(false, false, "Sets whether fertile-only tiles are targeted (true/false).", null)]
    private string afdSetOnlyFertileTiles(bool value)
    {
        AutoForestryDesignationsMod.SetOnlyFertileTiles(value);
        return $"[AFD] OnlyFertileTiles set to {AutoForestryDesignationsMod.OnlyFertileTiles}.";
    }

    [ConsoleCommand(false, false, "Sets whether tiles that already have a tree are skipped (true/false).", null)]
    private string afdSetAvoidTrees(bool value)
    {
        AutoForestryDesignationsMod.SetAvoidTilesWithTrees(value);
        return $"[AFD] AvoidTilesWithTrees set to {AutoForestryDesignationsMod.AvoidTilesWithTrees}.";
    }

    [ConsoleCommand(false, false, "Sets whether flat 4x4 tiles are skipped (true/false).", null)]
    private string afdSetAvoidFlatTiles(bool value)
    {
        AutoForestryDesignationsMod.SetAvoidFlatTiles(value);
        return $"[AFD] AvoidFlatTiles set to {AutoForestryDesignationsMod.AvoidFlatTiles}.";
    }

    [ConsoleCommand(false, false, "Sets whether unreachable tiles are skipped by vehicle pathability (true/false).", null)]
    private string afdSetOnlyReachableTiles(bool value)
    {
        AutoForestryDesignationsMod.SetOnlyReachableTiles(value);
        return $"[AFD] OnlyReachableTiles set to {AutoForestryDesignationsMod.OnlyReachableTiles}.";
    }

    [ConsoleCommand(false, false, "Sets the current world sustainable wood target per in-game month (0 = no target).", null)]
    private string afdSetTargetYield(int value)
    {
        AutoForestryDesignationsMod.SetTargetYield(value);
        return $"[AFD] TargetYield set to {AutoForestryDesignationsMod.TargetYield}.";
    }

    [ConsoleCommand(false, false, "Sets whether harvest-ready trees in the area are marked for harvest after scanning (true/false).", null)]
    private string afdSetMarkReadyForHarvest(bool value)
    {
        AutoForestryDesignationsMod.SetMarkHarvestReadyForHarvest(value);
        return $"[AFD] MarkHarvestReadyForHarvest set to {AutoForestryDesignationsMod.MarkHarvestReadyForHarvest}.";
    }

    [ConsoleCommand(true, false, "Sets whether the Forestry designations panel starts collapsed by default (true/false).", null)]
    private string afdSetForestryDesignationsPanelCollapsed(bool value)
    {
        AutoForestryDesignation.SetPreference(AfdSetting.ForestryDesignationsPanelCollapsed, value);
        return $"[AFD] ForestryDesignationsPanelCollapsed set to {AutoForestryDesignationsMod.ForestryDesignationsPanelCollapsed}.";
    }

    [ConsoleCommand(true, false, "Sets whether the Forestry information panel starts collapsed by default (true/false).", null)]
    private string afdSetForestryInformationPanelCollapsed(bool value)
    {
        AutoForestryDesignation.SetPreference(AfdSetting.ForestryInformationPanelCollapsed, value);
        return $"[AFD] ForestryInformationPanelCollapsed set to {AutoForestryDesignationsMod.ForestryInformationPanelCollapsed}.";
    }

    [ConsoleCommand(true, false, "Use current world settings for new worlds.", "afd_save_new_world_defaults")]
    private string afdSaveNewWorldDefaults()
    {
        AutoForestryDesignation.SaveNewWorldDefaults();
        return "[AFD] Saved new world defaults.";
    }

    private static string ReportCurrentValue(string message)
    {
        AutoForestryDesignation.LogInfo(message);
        return $"[AFD] {message}";
    }
}
