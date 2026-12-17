using System.Reflection;
using System.Text.Json;
using Mafi;
using Mafi.Core;
using Mafi.Core.Buildings.Towers;
using Mafi.Core.Mods;
using Mafi.Serialization;

internal static class Program
{
    // Run after a Debug build. No live game, game saves or Unity PlayerPrefs required.
    private static void Main(string[] args)
    {
        string managed = args.Length > 0 ? args[0] :
            @"C:\Program Files (x86)\Steam\steamapps\common\Captain of Industry\Captain of Industry_Data\Managed";
        var root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../.."));
        var bin = Path.Combine(root, "bin", "Debug", "net48");
        AppDomain.CurrentDomain.AssemblyResolve += (_, request) =>
        {
            foreach (var dir in new[] { managed, bin })
            {
                string file = Path.Combine(dir, new AssemblyName(request.Name).Name + ".dll");
                if (File.Exists(file)) return Assembly.LoadFrom(file);
            }
            return null;
        };
        Run(root, Assembly.LoadFrom(Path.Combine(bin, "AutoForestryDesignations.dll")));
    }

    private static void Run(string root, Assembly assembly)
    {
        int count = 0;
        void Check(bool success, string message)
        {
            if (!success) throw new Exception(message);
            count++;
        }
        const BindingFlags flags = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
        Type AfdType(string name) => assembly.GetType("AutoForestryDesignations." + name, true)!;
        Type afd = AfdType("AutoForestryDesignation"), options = AfdType("AfdSetting");
        object? Call(string name, params object?[] args) =>
            afd.GetMethods(flags).Single(m => m.Name == name && m.GetParameters().Length == args.Length).Invoke(null, args);
        object Setting(string name) => options.GetField(name, flags)!.GetValue(null)!;
        object Field(object obj, string name) => options.GetField(name, BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(obj)!;
        Check(ModJsonConfig.TryLoadFromFile(Path.Combine(root, "config.json"), "AutoForestryDesignations",
            out var config, out string error), error);
        foreach (object setting in (Array)Setting("All"))
        {
            var key = (string)Field(setting, "ConfigKey");
            bool exists = config.Parameters.TryGetValue(key, out var param);
            Check((bool)Field(setting, "Player") ? !exists : exists && Equals(param!.DefaultValue, Field(setting, "Factory")), key);
        }

        var tower = DispatchProxy.Create<IAreaManagingTower, Tower>();
        object target = Setting("TargetYield"), flat = Setting("AvoidFlatTiles");
        object? Read(object item) => Call("TowerValue", tower, item);
        void Change(object value) => Call("ChangeWorldValue", target, value);
        var editYield = AfdType("AfdModSettingsTab").GetMethod("TargetYieldChange", flags)!
            .CreateDelegate<Func<string, int, object?, object?, int?>>();
        Check(editYield("137", 40, tower, tower) == 137, "typed tower yield");
        Check(editYield("0", 40, tower, tower) == 0, "typed unlimited yield");
        Check(editYield("40", 40, tower, tower) == null, "unchanged edit preserves inheritance");
        Check(editYield("137", 40, tower, new object()) == null, "discard edit after tower switch");
        Check(editYield("137", 40, tower, null) == null, "discard edit after tower deselection");
        Check(editYield("2147483647", 0, null, null) == int.MaxValue, "typed world yield");
        foreach (string invalid in new[] { "", "∞", "-1", "3.5", "wood", "2147483648" })
            Check(editYield(invalid, 40, tower, tower) == null, "reject invalid yield " + invalid);

        Change(40);
        Check(Equals(Read(target), 40), "initial inheritance");
        Call("SetTowerValue", tower, target, 40);
        Change(60);
        Check(Equals(Read(target), 40), "matching explicit override");
        Call("ChangeWorldValue", flat, true);
        Check(Equals(Read(flat), true), "independent inheritance");
        Call("SetTowerValue", tower, target, null);
        Check(Equals(Read(target), 60), "reset");
        const string old = """[{"entityId":42,"maxTiles":8,"targetYield":60,"onlyFertileTiles":false,"forestryInformationPanelCollapsed":true,"assignedTruckIds":[19]}]""";
        Call("RestoreTowers", (object)new JsonParser().Parse(new StringReader(old)));
        string json = (string)Call("BuildTowerSettingsStateJsonForConfig")!;
        var saved = JsonDocument.Parse(json).RootElement;
        var entry = saved.GetProperty("towerSettings")[0];
        Check(entry.GetProperty("targetYield").GetInt32() == 60, "explicit override matching default in save");
        Check(!entry.GetProperty("onlyFertileTiles").GetBoolean(), "old tower override");
        Check(entry.GetProperty("assignedTruckIds")[0].GetInt32() == 19, "truck assignment");
        Check(!json.Contains("maxTiles") && !json.Contains("Collapsed") && !json.Contains("overrideTerrainDesignations"), "retired and personal keys");
        Check(saved.GetProperty("worldSettings").EnumerateObject().Count() == 8, "world setting count");
        Check(AfdType("AutoForestryDesignationsApi").GetMethods(flags).Count(m => m.Name == "CreateDesignationsForTower") == 2, "API overloads");

        // Use the scanner's actual ring cache so the tests cover vanilla's radial increment.
        var profileType = afd.GetNestedType("MovementProfile", BindingFlags.NonPublic)!;
        const BindingFlags instance = BindingFlags.Instance | BindingFlags.NonPublic;
        var profile = Activator.CreateInstance(profileType, instance, null,
            new object[] { Mafi.Core.PathFinding.VehiclePathFindingParams.DEFAULT }, null)!;
        void AddRing(int radius) => profileType.GetMethod("AddRing", instance)!.Invoke(profile, new object[] { radius });
        var rings = (Dictionary<int, (RelTile2i[] Normal, RelTile2i[] Retry)>)
            profileType.GetField("Rings", instance)!.GetValue(profile)!;
        AddRing(5);
        AddRing(7);
        Check(rings[5].Retry.SequenceEqual(rings[7].Normal), "five-tile retry equals the normal seven-tile ring");
        Check(rings[7].Retry.Contains(new RelTile2i(9, 0)), "seven-tile retry reaches nine tiles");
        var distances = new Dictionary<Tile2i, int>();
        var origin = new Tile2i(20, 20);
        for (int y = 10; y <= 33; y++)
        for (int x = 10; x <= 33; x++) distances[new Tile2i(x, y)] = 6;
        int Reach(Func<Tile2i, HeightTilesF?>? targetHeight = null, Func<Tile2i, HeightTilesF>? surface = null) =>
            (int)Call("CheckPositions", origin, rings, distances, 0,
                targetHeight ?? (_ => HeightTilesF.Zero), surface ?? (_ => HeightTilesF.Zero))!;
        Check(Reach() == 6, "all positions reachable");
        var one = ThicknessTilesF.One;
        Check(Reach(surface: _ => HeightTilesF.Zero + one) == 6, "upper boundary recovered on retry");
        Check(Reach(surface: _ => HeightTilesF.Zero - one) == 6, "lower boundary recovered on retry");
        Check(Reach(surface: _ => HeightTilesF.Zero + one + one) == -1, "retry upper limit excluded");
        Check(Reach(surface: _ => HeightTilesF.Zero - one - one) == -1, "retry lower limit excluded");
        Check(Reach(_ => null) == -1, "no plantable positions");
        foreach (var offset in rings[7].Normal) distances.Remove(origin + offset);
        Check(Reach() == 6, "harvester can retry at nine tiles");
        foreach (var offset in rings[7].Retry) distances.Remove(origin + offset);
        Check(Reach() == -1, "one corner has no harvester stop on either ring");
        Check(Reach(t => t.Equals(origin) ? null : HeightTilesF.Zero) == 6, "non-plantable corner excluded");
        rings.Remove(7);
        Check(Reach() == 6, "planter can still reach every position");
        rings.Clear();
        AddRing(2);
        foreach (var offset in rings[2].Normal) distances.Remove(origin + offset);
        Check(Reach() == 6, "short reach profile retries at four tiles");
        foreach (var offset in rings[2].Retry) distances.Remove(origin + offset);
        Check(Reach() == -1, "short reach profile constrains a previously valid plot");

        HeightTilesF? Corner(Tile2i target) => target.Equals(origin) ? HeightTilesF.Zero : null;
        distances.Clear();
        var normalStop = origin.AddX(2);
        distances[normalStop] = 9;
        distances[origin.AddX(3)] = 1;
        Check(Reach(Corner, _ => HeightTilesF.Zero + one) == -1, "no widening at normal or intermediate distance");
        distances[origin.AddX(4)] = 3;
        Check(Reach(Corner) == 9, "first attempt takes precedence over shorter retry");
        Check(Reach(Corner, t => t.Equals(normalStop) ? HeightTilesF.Zero + one : HeightTilesF.Zero) == 3,
            "retry trip used only when first stop fails");
        distances.Clear();
        distances[origin.AddX(6)] = 4;
        Check(Reach(Corner) == -1, "no second retry");

        Console.WriteLine($"PASS: {count} forestry settings, persistence, API and reachability checks.");
    }
}

public class Tower : DispatchProxy
{
    protected override object? Invoke(MethodInfo? method, object?[]? args) =>
        method?.Name == "get_Id" ? new EntityId(42) : throw new NotSupportedException(method?.Name);
}
