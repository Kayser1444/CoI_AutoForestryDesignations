// Auto Forestry Designations
// Copyright (c) 2026 Kayser
// Licensed under the MIT License.
//
// Unofficial mod for Captain of Industry. Captain of Industry, MaFi Games, and
// related trademarks, code, and assets belong to MaFi Games. This repository is
// intended to contain only original mod code/configuration; if MaFi Games material
// is included by mistake, I intend to correct it promptly upon discovery or notice.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using Mafi;
using Mafi.Core.PathFinding;
using Mafi.Core.Prototypes;
using Mafi.Core.Terrain.Trees;
using Mafi.Core.Vehicles;
using Mafi.Core.Vehicles.TreeHarvesters;
using Mafi.Core.Vehicles.TreePlanters;

namespace AutoForestryDesignations;

public static partial class AutoForestryDesignation
{
    private static IVehicleSurfaceProvider? s_surfaces;
    private static readonly List<MovementProfile> s_profiles = new();

    private sealed class MovementProfile
    {
        internal readonly VehiclePathFindingParams Movement;
        internal readonly Dictionary<int, (RelTile2i[] Normal, RelTile2i[] Retry)> Rings = new();

        internal MovementProfile(VehiclePathFindingParams movement) => Movement = movement;

        internal void AddRing(int radius)
        {
            if (Rings.ContainsKey(radius)) return;
            Rings.Add(radius, (Circle(radius), Circle(radius + RobustNavHelper.DEFAULT_EXTRA_TOLERANCE_PER_RETRY.Value)));
        }

        private static RelTile2i[] Circle(int radius)
        {
            var offsets = new List<RelTile2i>();
            MafiMath.IterateCirclePoints(radius, (x, y) => offsets.Add(new RelTile2i(x, y)));
            return offsets.ToArray();
        }
    }

    internal static void InitializeReachability(ProtosDb db, IVehicleSurfaceProvider surfaces)
    {
        s_surfaces = surfaces;
        s_profiles.Clear();
        foreach (var planter in db.All<TreePlanterProto>())
            Include(planter.PathFindingParams, planter.TreePlantDistance.Value);
        foreach (var harvester in db.All<TreeHarvesterProto>())
            Include(harvester.PathFindingParams, harvester.TreeHarvestDistance.Value);

        void Include(VehiclePathFindingParams movement, int radius)
        {
            var profile = s_profiles.Find(p => p.Movement.PathabilityQueryMask.Equals(movement.PathabilityQueryMask)
                && p.Movement.OceanPathability == movement.OceanPathability);
            if (profile == null) s_profiles.Add(profile = new MovementProfile(movement));
            profile.AddRing(radius);
        }
    }

    private static IEnumerator AssignDrivingDistancesCoroutine(List<DesignationCandidate> candidates,
        Tile2i towerPosition, Tile2i bbMin, Tile2i bbMax
#if DEBUG
        , ReachabilityComparison? comparison = null
#endif
        )
    {
        if (candidates.Count == 0) yield break;
        var surfaces = s_surfaces;
        if (s_vehiclePathFindingManager == null || s_profiles.Count == 0 || surfaces == null)
        {
            s_log.Warning("Forestry reachability unavailable. No tiles can be certified reachable.");
            yield break;
        }
        var provider = s_vehiclePathFindingManager.PathabilityProvider;
        try { provider.UpdateChangedTiles(); }
        catch (Exception ex)
        {
            s_log.Warning($"Cannot refresh forestry pathability: {ex.Message}");
            yield break;
        }

        // Record the longest required trip. Publish distances only after all profiles pass.
        var trips = new int[candidates.Count];
        var distances = new Dictionary<Tile2i, int>();
        var queue = new Queue<Tile2i>();
        var timer = Stopwatch.StartNew();
        foreach (var profile in s_profiles)
        {
            var movement = profile.Movement;
            if (!TryFindNearestPathableTile(provider, movement, towerPosition, out Tile2i start)) yield break;
            distances.Clear();
            queue.Clear();
            distances[start] = 0;
            queue.Enqueue(start);
            int minX = Math.Min(bbMin.X, towerPosition.X) - PATHABILITY_SEARCH_MARGIN_TILES;
            int minY = Math.Min(bbMin.Y, towerPosition.Y) - PATHABILITY_SEARCH_MARGIN_TILES;
            int maxX = Math.Max(bbMax.X, towerPosition.X) + PATHABILITY_SEARCH_MARGIN_TILES;
            int maxY = Math.Max(bbMax.Y, towerPosition.Y) + PATHABILITY_SEARCH_MARGIN_TILES;
            while (queue.Count > 0 && distances.Count < MAX_PATHABILITY_SEARCH_TILES)
            {
                var current = queue.Dequeue();
#if DEBUG
                if (comparison != null && profile == s_profiles[0]) comparison.Visited.Add(current);
#endif
                int distance = distances[current];
                foreach (var direction in s_pathabilitySearchDirections)
                {
                    Tile2i next = current + direction;
                    if (next.X < minX || next.X > maxX || next.Y < minY || next.Y > maxY ||
                        distances.ContainsKey(next) || !provider.IsPathable(next, movement.PathabilityQueryMask))
                        continue;
                    distances.Add(next, distance + 1);
                    queue.Enqueue(next);
                }
                if (timer.ElapsedMilliseconds >= GetTargetPlanningSliceBudgetMilliseconds())
                {
                    yield return null;
                    timer.Restart();
                }
            }

            bool ocean = movement.OceanPathability == OceanPathability.AllowOcean;
            HeightTilesF Surface(Tile2i tile) => surfaces.GetVehicleSurfaceAt(tile, ocean, out _);
            Func<Tile2i, HeightTilesF> surfaceHeight = Surface;
            for (int i = 0; i < candidates.Count; i++)
            {
#if DEBUG
                comparison?.Observe(i, candidates[i].Origin, profile, distances, surfaceHeight);
#endif
                if (trips[i] >= 0)
                    trips[i] = CheckPositions(candidates[i].Origin, profile.Rings, distances, trips[i], TargetHeight, surfaceHeight);
                if (timer.ElapsedMilliseconds >= GetTargetPlanningSliceBudgetMilliseconds())
                {
                    yield return null;
                    timer.Restart();
                }
            }
        }

        for (int i = 0; i < candidates.Count; i++)
        {
            if (trips[i] < 0) continue;
            var c = candidates[i];
            candidates[i] = new DesignationCandidate(c.Origin, c.Data, c.DistanceSqrToTower, trips[i]);
        }
    }

    private static HeightTilesF? TargetHeight(Tile2i target)
    {
        // Tree spacing changes as the forest grows. Check potential planting sites
        // and existing trees independently of current reservations and spacing.
        var trees = s_desigManager!.TreesManager;
        if (!trees.HasTree(new TreeId(target.AsSlim)) &&
            (!trees.IsGroundFertileAtPosition(target) || trees.IsBlockedOrOccupied(target))) return null;
        return s_desigManager.TerrainManager.GetHeight(target);
    }

    private static int CheckPositions(Tile2i origin, Dictionary<int, (RelTile2i[] Normal, RelTile2i[] Retry)> rings,
        Dictionary<Tile2i, int> distances, int longest, Func<Tile2i, HeightTilesF?> targetHeight,
        Func<Tile2i, HeightTilesF> surfaceHeight)
    {
        bool any = false;
        for (int y = 0; y < 4; y++)
        for (int x = 0; x < 4; x++)
        {
            Tile2i target = origin + new RelTile2i(x, y);
            if (targetHeight(target) is not HeightTilesF height) continue;
            any = true;
            var low = height.TilesHeightFloored.HeightTilesF - ThicknessTilesF.One;
            var high = height.TilesHeightCeiled.HeightTilesF + ThicknessTilesF.One;
            foreach (var ring in rings.Values)
            {
                int best = BestStop(target, ring.Normal, low, high, distances, longest, surfaceHeight);
                // Both forestry jobs use one navigation retry. Only the outer ring
                // gets the extra height tolerance. Keep a successful first trip.
                if (best == int.MaxValue)
                    best = BestStop(target, ring.Retry, low - ThicknessTilesF.One, high + ThicknessTilesF.One,
                        distances, longest, surfaceHeight);
                if (best == int.MaxValue) return -1;
                longest = Math.Max(longest, best);
            }
        }
        return any ? longest : -1;
    }

    private static int BestStop(Tile2i target, RelTile2i[] offsets, HeightTilesF low, HeightTilesF high,
        Dictionary<Tile2i, int> distances, int longest, Func<Tile2i, HeightTilesF> surfaceHeight)
    {
        int best = int.MaxValue;
        foreach (var offset in offsets)
        {
            Tile2i stop = target + offset;
            if (!distances.TryGetValue(stop, out int trip) || trip >= best) continue;
            var surface = surfaceHeight(stop);
            if (surface <= low || surface >= high) continue;
            best = trip;
            if (best <= longest) break;
        }
        return best;
    }
}
