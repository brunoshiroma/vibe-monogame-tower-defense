using System.Text.Json;

namespace TowerDefense.Core;

public sealed class SaveData
{
    public int[] Levels { get; set; }
    public int[] Stock { get; set; }
    public float Citizens { get; set; }
    public bool[] Completed { get; set; }
}

public sealed class City
{
    public const int BuildingCount = 8;

    public int[] Levels = new int[BuildingCount];
    public Resources Stock = new Resources(200, 60, 40, 10);
    public float Citizens = 5f;
    public bool[] Completed = new bool[BiomeDef.All.Length];
    float _accum;
    float _foodAccum, _foodUseAccum;

    public City()
    {
        Levels[(int)BuildingType.TownHall] = 1;
        Levels[(int)BuildingType.House] = 1;
    }

    public int Level(BuildingType t) => Levels[(int)t];
    public int Capacity => 5 + 5 * Level(BuildingType.House);
    public float GoldMul => 1f + 0.25f * Level(BuildingType.Market);
    public float FoodPerSecond => Level(BuildingType.Farm) * 0.6f;
    public float GoldPerSecond => Citizens * 0.2f * GoldMul + Level(BuildingType.Farm) * 0.12f;

    public int MaxLevelFor(BuildingType t) =>
        t == BuildingType.TownHall ? BuildingDef.Get(t).MaxLevel
        : Math.Min(BuildingDef.Get(t).MaxLevel, Level(BuildingType.TownHall) + 1);

    public void Update(float dt)
    {
        if (Level(BuildingType.Farm) > 0)
        {
            _foodAccum += FoodPerSecond * dt;
            int produced = (int)_foodAccum;
            if (produced > 0) { Stock.Food += produced; _foodAccum -= produced; }

            _foodUseAccum += Citizens * 0.04f * dt;
            int consumed = (int)_foodUseAccum;
            if (consumed > 0)
            {
                Stock.Food = Math.Max(0, Stock.Food - consumed);
                _foodUseAccum -= consumed;
            }
        }
        if (Citizens < Capacity && (Level(BuildingType.Farm) == 0 || Stock.Food > 0))
            Citizens = MathF.Min(Capacity, Citizens + 0.15f * dt);
        _accum += GoldPerSecond * dt;
        int whole = (int)_accum;
        if (whole > 0) { Stock.Gold += whole; _accum -= whole; }
    }

    public Resources UpgradeCost(BuildingType t) => BuildingDef.Get(t).CostFor(Level(t));

    public bool CanUpgrade(BuildingType t) =>
        Level(t) < MaxLevelFor(t) && Stock.CanAfford(UpgradeCost(t));

    public bool Upgrade(BuildingType t)
    {
        if (!CanUpgrade(t)) return false;
        Stock.Subtract(UpgradeCost(t));
        Levels[(int)t]++;
        return true;
    }

    public CityBonuses Bonuses()
    {
        var b = new CityBonuses();
        b.Damage = 1f + 0.12f * Level(BuildingType.Blacksmith);
        b.Range = 1f + 0.06f * Level(BuildingType.Workshop);
        b.Rate = 1f + 0.08f * Level(BuildingType.Workshop);
        b.SlowBonus = 0.05f * Level(BuildingType.Alchemist);
        b.GoldMul = GoldMul;
        int w = Level(BuildingType.Warehouse);
        b.StartResources = new Resources(0, 10 * w, 8 * w, 4 * w);
        if (Level(BuildingType.Blacksmith) >= 1) b.Unlocked.Add(TowerType.Cannon);
        if (Level(BuildingType.Alchemist) >= 1) b.Unlocked.Add(TowerType.Frost);
        b.StartGold = 50;
        return b;
    }

    public bool IsUnlocked(Biome b) => b == Biome.Forest || Completed[(int)b - 1];

    /// <summary>Gold brought from the treasury, funded by the citizens.</summary>
    public int WarChest() => Math.Min(Stock.Gold, (int)(Citizens * 6f * GoldMul));

    public CityBonuses PrepareBattle(out int chest)
    {
        var b = Bonuses();
        chest = WarChest();
        Stock.Gold -= chest;
        b.StartGold += chest;
        b.StartResources.Essence = Stock.Essence;
        Stock.Essence = 0;
        return b;
    }

    public void ApplyResult(Biome biome, bool won, Resources leftovers)
    {
        float resKeep = won ? 1f : 0.5f;
        float goldKeep = won ? 0.5f : 0.25f;
        Stock.Wood += (int)(leftovers.Wood * resKeep);
        Stock.Stone += (int)(leftovers.Stone * resKeep);
        Stock.Metal += (int)(leftovers.Metal * resKeep);
        Stock.Essence += (int)(leftovers.Essence * resKeep);
        Stock.Food += (int)(leftovers.Food * resKeep);
        Stock.Gold += (int)(leftovers.Gold * goldKeep);
        if (won)
        {
            if (!Completed[(int)biome]) Stock.Gold += 100 * ((int)biome + 1);
            Completed[(int)biome] = true;
        }
    }

    public string ToJson() => JsonSerializer.Serialize(new SaveData
    {
        Levels = Levels, Stock = Stock.V, Citizens = Citizens, Completed = Completed,
    });

    public static City FromJson(string json)
    {
        var city = new City();
        var d = JsonSerializer.Deserialize<SaveData>(json);
        if (d == null) return city;
        if (d.Levels?.Length == BuildingCount) city.Levels = d.Levels;
        else if (d.Levels?.Length == BuildingCount - 1) Array.Copy(d.Levels, city.Levels, d.Levels.Length);
        if (d.Stock?.Length is >= 4 and <= 6)
        {
            city.Stock = new Resources();
            Array.Copy(d.Stock, city.Stock.V, d.Stock.Length);
        }
        city.Citizens = Math.Max(1f, d.Citizens);
        if (d.Completed?.Length == city.Completed.Length) city.Completed = d.Completed;
        else if (d.Completed?.Length < city.Completed.Length) Array.Copy(d.Completed, city.Completed, d.Completed.Length);
        return city;
    }
}

public static class SaveStore
{
    public static string Path;

    public static City Load()
    {
        try
        {
            if (Path != null && File.Exists(Path)) return City.FromJson(File.ReadAllText(Path));
        }
        catch { }
        return new City();
    }

    public static void Save(City city)
    {
        try
        {
            if (Path != null) File.WriteAllText(Path, city.ToJson());
        }
        catch { }
    }
}
