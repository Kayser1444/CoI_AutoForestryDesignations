// Auto Forestry Designations
// Copyright (c) 2026 Kayser
// Licensed under the MIT License.
//
// Unofficial mod for Captain of Industry. Captain of Industry, MaFi Games, and
// related trademarks, code, and assets belong to MaFi Games. This repository is
// intended to contain only original mod code/configuration; if MaFi Games material
// is included by mistake, I intend to correct it promptly upon discovery or notice.
#if DEBUG
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Mafi;
using Mafi.Core.Buildings.Forestry;
using Mafi.Core.Console;
using Mafi.Core.Terrain.Designation;
using Mafi.Core.Terrain.Trees;

namespace AutoForestryDesignations;

[GlobalDependency(RegistrationMode.AsSelf, false, false)]
public sealed class AfdComparisonCommands
{
    [ConsoleCommand(true, false, "Compare eligible forestry plots before yield limits. Pause first. Optional grid samples virtual tower areas.", "afd_compare_reachability")]
    private string Compare(bool grid = false) => AutoForestryDesignation.BeginComparison(grid);
}

public static partial class AutoForestryDesignation
{
    // One result per aligned 4x4 plot. The legacy 3x3 test is based on the
    // first planter (or first harvester), which is always movement profile 0.
    private sealed class ReachabilityComparison
    {
        internal readonly HashSet<Tile2i> Visited = new();
        private readonly int[] m_failures;
        private readonly bool[] m_neededRetry;
        private readonly bool[] m_geometryFailure;
        private readonly bool[] m_noTarget;
        private readonly ushort[] m_badSites;
        private readonly List<int> m_radii = new();
        internal ReachabilityComparison(int count)
        {
            m_failures = new int[count];
            m_neededRetry = new bool[count];
            m_geometryFailure = new bool[count];
            m_noTarget = new bool[count];
            m_badSites = new ushort[count];
            foreach (var group in s_profiles)
                foreach (var r in group.Rings.Keys)
                    if (!m_radii.Contains(r)) m_radii.Add(r);
        }

        internal void Observe(int i, Tile2i origin, MovementProfile profile, Dictionary<Tile2i,int> distances,
            Func<Tile2i, HeightTilesF> surface)
        {
            bool any = false;
            for (int site = 0; site < 16; site++)
            {
                var target = origin + new RelTile2i(site % 4, site / 4);
                if (TargetHeight(target) is not HeightTilesF h) continue;
                any = true;
                var low = h.TilesHeightFloored.HeightTilesF - ThicknessTilesF.One;
                var high = h.TilesHeightCeiled.HeightTilesF + ThicknessTilesF.One;
                foreach (var ring in profile.Rings)
                {
                    bool path = false;
                    bool Passes(RelTile2i[] offsets, HeightTilesF min, HeightTilesF max)
                    {
                        foreach (var offset in offsets)
                        {
                            var stop = target + offset;
                            if (!distances.ContainsKey(stop)) continue;
                            path = true;
                            var z = surface(stop);
                            if (z > min && z < max) return true;
                        }
                        return false;
                    }
                    if (Passes(ring.Value.Normal, low, high)) continue;
                    m_neededRetry[i] = true;
                    if (Passes(ring.Value.Retry, low - ThicknessTilesF.One, high + ThicknessTilesF.One)) continue;
                    m_failures[i] |= 1 << m_radii.IndexOf(ring.Key);
                    m_badSites[i] |= (ushort)(1 << site);
                    if (!path) m_geometryFailure[i] = true;
                }
            }
            m_noTarget[i] = !any;
        }

        private bool Legacy(Tile2i origin)
        {
            for (int x = 1; x <= 3; x++)
            for (int y = 1; y <= 3; y++)
                if (Visited.Contains(origin + new RelTile2i(x, y))) return true;
            return false;
        }

        internal void Report(string name, List<DesignationCandidate> list, HashSet<Tile2i> existing, bool rebuild,
            bool fill, Tile2i min, Tile2i max)
        {
            var direct = new HashSet<Tile2i>();
            foreach (var c in list)
                if ((rebuild || !existing.Contains(c.Origin)) && Legacy(c.Origin)) direct.Add(c.Origin);
            int both = 0, neither = 0, lost = 0, gained = 0, holes = 0, heightOnly = 0, empty = 0, one = 0, few = 0;
            int strict = 0, recovered = 0, extra = 0;
            var breakdown = new Dictionary<int, int>();
            int width = (max.X - min.X) / 4 + 1;
            var map = new char[width * ((max.Y - min.Y) / 4 + 1)];
            for (int j = 0; j < map.Length; j++) map[j] = '.';
            for (int i = 0; i < list.Count; i++)
            {
                var c = list[i];
                var o = c.Origin;
                if (!rebuild && existing.Contains(o)) continue;
                bool old = direct.Contains(o);
                if (!old && fill && direct.Contains(o.AddX(4)) && direct.Contains(o.AddX(-4)) &&
                    direct.Contains(o.AddY(4)) && direct.Contains(o.AddY(-4))) { old = true; holes++; }
                bool current = c.DrivingDistanceToTower.HasValue;
                int mask = m_failures[i];
                if (current != (mask == 0 && !m_noTarget[i])) throw new InvalidOperationException("Comparison disagrees with scanner.");
                bool retryOnly = current && m_neededRetry[i];
                if (current && !retryOnly) strict++;
                if (retryOnly && old) recovered++;
                if (retryOnly && !old) extra++;
                map[(o.Y - min.Y) / 4 * width + (o.X - min.X) / 4] = retryOnly
                    ? (old ? 'R' : 'A')
                    : old ? (current ? 'B' : 'L') : (current ? 'G' : 'X');
                if (old && current) both++;
                else if (current) gained++;
                else if (!old) neither++;
                else
                {
                    lost++;
                    if (m_noTarget[i]) { empty++; continue; }
                    if (!m_geometryFailure[i]) heightOnly++;
                    breakdown.TryGetValue(mask, out int n);
                    breakdown[mask] = n + 1;
                    int count = 0;
                    for (int bits = m_badSites[i]; bits != 0; bits &= bits - 1) count++;
                    if (count == 1) one++;
                    if (count <= 4) few++;
                }
            }
            string failed = string.Join(",", breakdown.Select(kv =>
                string.Join("+", m_radii.Where((_, j) => (kv.Key & (1 << j)) != 0)) + ":" + kv.Value));
            string id = name + (rebuild ? "-rebuild" : "-open");
            s_log.Info($"COMPARE {id} plots={both+lost+gained+neither} old={both+lost} strict={strict} recovered={recovered} extra={extra} new={both+gained} lost={lost} gained={gained} neither={neither} backfilled={holes} heightOnly={heightOnly} empty={empty} one={one} few={few} failed={failed}");
            if (rebuild && (lost + gained + recovered > 0) && map.Length <= 20000)
                s_log.Info($"CMAP {id} width={width} tiles={new string(map)}");
        }
    }

    private static bool s_comparing;
    internal static string BeginComparison(bool grid)
    {
        if (s_comparing) return "Comparison already running.";
        if (s_simLoopEvents?.IsSimPaused != true) return "Pause before comparing forestry reachability.";
        if (s_coroutineHost == null || s_profiles.Count == 0 || s_vehiclePathFindingManager == null)
            return "Forestry pathfinding unavailable.";
        s_coroutineHost.StartCoroutine(CompareForests(grid));
        return "Read-only forestry comparison started. See COMPARE rows in the game log.";
    }

    private static IEnumerator CompareForests(bool grid)
    {
        s_comparing = true;
        try
        {
            s_vehiclePathFindingManager!.PathabilityProvider.UpdateChangedTiles();
            s_log.Info("COMPARE start radii=" + string.Join("/", s_profiles.Select(p => string.Join("+",p.Rings.Keys))));
            foreach (var tower in s_entitiesManager!.GetAllEntitiesOfType<ForestryTower>().ToArray())
            {
                if (tower.Area.IsEmpty) continue;
                var min = TerrainDesignation.GetOrigin(tower.Area.BoundingBoxMin);
                var max = TerrainDesignation.GetOrigin(tower.Area.BoundingBoxMax);
                yield return CompareArea("tower" + tower.Id, tower, min, max);
            }
            if (grid)
            {
                var terrain = s_desigManager!.TerrainManager;
                int dx = Math.Max(128, terrain.TerrainWidth / 8 / 4 * 4);
                int dy = Math.Max(128, terrain.TerrainHeight / 8 / 4 * 4);
                for (int y = dy / 8 * 4; y + 64 < terrain.TerrainHeight; y += dy)
                for (int x = dx / 8 * 4; x + 64 < terrain.TerrainWidth; x += dx)
                {
                    var center = new Tile2i(x,y);
                    if (terrain.IsOffLimitsOrInvalid(center)) continue;
                    yield return CompareArea($"grid{x}_{y}", null, center.AddXy(-64), center.AddXy(60));
                }
            }
            s_log.Info("COMPARE complete");
        }
        finally { s_comparing = false; }
    }

    private static IEnumerator CompareArea(string name, ForestryTower? tower, Tile2i min, Tile2i max)
    {
        var terrain = s_desigManager!.TerrainManager;
        var trees = s_desigManager.TreesManager;
        var list = new List<DesignationCandidate>();
        var existing = new HashSet<Tile2i>();
        bool fertile = tower == null || (bool)TowerValue(tower, AfdSetting.OnlyFertileTiles);
        bool avoidTrees = tower != null && (bool)TowerValue(tower, AfdSetting.AvoidTilesWithTrees);
        bool avoidFlat = tower != null && (bool)TowerValue(tower, AfdSetting.AvoidFlatTiles);
        bool fill = tower == null || (int)TowerValue(tower, AfdSetting.TargetYield) == 0;
        var pos = tower == null ? min.AddXy(64) : GetTowerPosition(tower, min, max);
        bool Eligible(Tile2i p)
        {
            for (int i = 0; i < 16; i++)
            {
                var t = p + new RelTile2i(i % 4, i / 4);
                if (tower != null ? !tower.Area.ContainsTile(t) : terrain.IsOffLimitsOrInvalid(t)) return false;
                if (fertile && (!trees.IsGroundFertileAtPosition(t) || trees.IsBlockedOrOccupied(t))) return false;
                if (avoidTrees && trees.HasTree(new TreeId(t.AsSlim))) return false;
            }
            return !avoidFlat || !IsFlatAtIntegerHeight(terrain.GetHeight(p), terrain.GetHeight(p.AddX(4)),
                terrain.GetHeight(p.AddXy(4)), terrain.GetHeight(p.AddY(4)));
        }
        var timer = Stopwatch.StartNew();
        for (int y = min.Y; y <= max.Y; y += 4)
        for (int x = min.X; x <= max.X; x += 4)
        {
            if (timer.ElapsedMilliseconds > 10) { yield return null; timer.Restart(); }
            var p = new Tile2i(x,y);
            if (!Eligible(p)) continue;
            var designation = s_desigManager.GetDesignationAt(p);
            if (designation.HasValue)
            {
                if (!designation.Value.IsForestry) continue;
                existing.Add(p);
            }
            list.Add(new DesignationCandidate(p, default, p.DistanceSqrTo(pos)));
        }
        if (list.Count == 0) yield break;
        if (tower == null)
        {
            // Pathable, fertile virtual start near the center, avoiding water and isolated rocks.
            list.Sort((a,b) => a.DistanceSqrToTower.CompareTo(b.DistanceSqrToTower));
            var provider = s_vehiclePathFindingManager!.PathabilityProvider;
            var first = list.FindIndex(c => s_profiles.All(g =>
                provider.IsPathable(c.Origin.AddXy(2), g.Movement.PathabilityQueryMask)));
            if (first < 0) yield break;
            pos = list[first].Origin.AddXy(2);
        }
        foreach (var group in s_profiles)
            if (!TryFindNearestPathableTile(s_vehiclePathFindingManager!.PathabilityProvider, group.Movement, pos, out _))
            {
                s_log.Warning($"COMPARE {name} has no start tile for one profile.");
                yield break;
            }
        var comparison = new ReachabilityComparison(list.Count);
        yield return AssignDrivingDistancesCoroutine(list, pos, min, max, comparison);
        if (tower != null) comparison.Report(name, list, existing, false, fill, min, max);
        comparison.Report(name, list, existing, true, fill, min, max);
    }
}
#endif
