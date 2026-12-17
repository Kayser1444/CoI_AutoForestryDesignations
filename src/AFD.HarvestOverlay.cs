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
using HarmonyLib;
using Mafi;
using Mafi.Collections;
using Mafi.Core;
using Mafi.Core.Buildings.Forestry;
using Mafi.Core.GameLoop;
using Mafi.Core.Simulation;
using Mafi.Core.Terrain.Trees;
using Mafi.Localization;
using Mafi.Numerics;
using Mafi.Unity.InputControl.AreaTool;
using Mafi.Unity.Terrain;
using Mafi.Unity.Ui.Controllers;
using Mafi.Unity.Ui.Library;
using Mafi.Unity.UiToolkit;
using Mafi.Unity.UiToolkit.Component;
using Mafi.Unity.UiToolkit.Library;
using UnityEngine;

namespace AutoForestryDesignations;

/// <summary>Read-only feedback for the vanilla manual harvesting tool.</summary>
internal sealed class HarvestOverlay : IDisposable
{
    private static readonly Color BoundaryColor = new Color(0.25f, 0.9f, 0.85f, 0.8f);
    private readonly DependencyResolver m_resolver;
    private readonly IGameLoopEvents m_events;
    private readonly TreeHarvestingDesignatorController m_tool;
    private readonly ForestryTowersManager m_towers;
    private readonly AreaSelectionTool? m_drag;
    private readonly Set<TreeId>? m_selection;
    private readonly ITreesManager m_trees;
    private readonly ISimLoopEvents m_sim;
    private readonly CursorFollowPanel m_counter;
    private readonly Label m_treeCount = new Label().FontBold().NoTextWrap();
    private readonly Label m_woodAmount = new Label().FontBold().NoTextWrap();
    private readonly List<(Polygon2iFast? Shape, TerrainAreaOutlineRenderer Line)> m_outlines = new();
    private (SimStep Step, Tile2i? Tile, int Selected, bool Adding)? m_lastPreview;
    private int m_displayedTrees;
    private long m_displayedWood;

    internal HarvestOverlay(DependencyResolver resolver, IGameLoopEvents events)
    {
        m_resolver = resolver;
        m_events = events;
        m_tool = resolver.Resolve<TreeHarvestingDesignatorController>();
        m_towers = resolver.Resolve<ForestryTowersManager>();
        m_trees = resolver.Resolve<ITreesManager>();
        m_sim = resolver.Resolve<ISimLoopEvents>();
        m_counter = resolver.Instantiate<CursorFollowPanel>();
        m_counter.Body.AlignItemsCenter().Gap(3.pt()).Add(
            TreeIcon.BuildMature(24), m_treeCount,
            new VerticalDivider(),
            new Icon("Assets/Base/Products/Icons/Wood.svg").NoTint().Size(24.px()), m_woodAmount);
        m_counter.IgnoreInputPicking(recursive: true);

        // Both references are stable for the controller's lifetime. Read them once,
        // then follow the game's highlight set without scanning the map again.
        var tool = Traverse.Create(m_tool);
        m_drag = tool.Field("m_areaSelectionTool").GetValue<AreaSelectionTool>();
        m_selection = tool.Field("m_selectedTrees").GetValue<Set<TreeId>>();
        if (m_drag == null || m_selection == null)
            AutoForestryDesignation.s_log.Warning("Harvest selection unavailable. Only forestry boundaries will be shown.");

        // AreaSelectionTool refreshes its selection during SyncUpdate, including while paused.
        events.SyncUpdateEnd.AddNonSaveable(this, Refresh);
    }

    private void Refresh(GameTime time)
    {
        if (!m_tool.IsActive)
        {
            if (m_outlines.Count != 0) TrimOutlines(0);
            HideCount();
            return;
        }

        // The game's shared tower layer also shows mines. Use forestry polygons alone.
        var towers = m_towers.Towers;
        TrimOutlines(towers.Count);
        for (int i = 0; i < towers.Count; i++)
        {
            var area = towers[i].Area;
            var shape = area.PolygonFast.ValueOrNull;
            if (i == m_outlines.Count)
                m_outlines.Add((null, m_resolver.Instantiate<TerrainAreaOutlineRenderer>()));

            var (previous, line) = m_outlines[i];
            if (ReferenceEquals(previous, shape)) continue;
            line.SetArea(area, BoundaryColor);
            m_outlines[i] = (shape, line);
        }

        if (m_drag == null || !m_drag.IsActive || m_selection == null)
        {
            HideCount();
            return;
        }

        // Moving the rectangle can swap trees without changing its count. A new
        // simulation step can change the yield even with the cursor held still.
        var step = m_sim.CurrentStep;
        var cursor = m_drag.TerrainCursor;
        Tile2i? tile = cursor.HasValue ? cursor.Tile2iClampedToLimits : null;
        var preview = (step, tile, m_selection.Count, m_drag.AdditionMode);
        if (m_lastPreview != preview)
        {
            int trees = 0;
            long wood = 0;
            foreach (var id in m_selection)
            {
                if (!m_trees.Trees.TryGetValue(id, out var tree)) continue;
                trees++;
                if (tree.HarvestedProductId == IdsCore.Products.Wood)
                    wood += tree.GetHarvestedQuantityAt(step).Value;
            }

            int sign = m_drag.AdditionMode ? 1 : -1;
            if (m_lastPreview == null || m_displayedTrees != sign * trees)
            {
                m_displayedTrees = sign * trees;
                m_treeCount.Value(new LocStrFormatted(m_displayedTrees.ToString("N0")));
            }
            if (m_lastPreview == null || m_displayedWood != sign * wood)
            {
                m_displayedWood = sign * wood;
                m_woodAmount.Value(new LocStrFormatted(m_displayedWood.ToString("N0")));
            }
            m_lastPreview = preview;
        }
        // Reattach after the cursor crosses another UI element.
        m_counter.Show();
    }

    private void HideCount()
    {
        if (m_lastPreview == null) return;
        m_counter.Hide();
        m_lastPreview = null;
    }

    private void TrimOutlines(int count)
    {
        while (m_outlines.Count > count)
        {
            int last = m_outlines.Count - 1;
            var line = m_outlines[last].Line;
            line.ClearArea(); // Cancel queued terrain refreshes before returning the line to the pool.
            line.Dispose();
            m_outlines.RemoveAt(last);
        }
    }

    public void Dispose()
    {
        m_events.SyncUpdateEnd.RemoveNonSaveable(this, Refresh);
        HideCount();
        TrimOutlines(0);
    }
}
