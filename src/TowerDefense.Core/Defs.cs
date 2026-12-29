using System.Numerics;

namespace TowerDefense.Core;

public enum Res { Gold = 0, Wood = 1, Stone = 2, Metal = 3, Essence = 4 }

public sealed class Resources
{
    public int[] V = new int[5];

    public Resources() { }
    public Resources(int gold, int wood = 0, int stone = 0, int metal = 0, int essence = 0)
    {
        V[0] = gold; V[1] = wood; V[2] = stone; V[3] = metal; V[4] = essence;
    }

    public int this[Res r] { get => V[(int)r]; set => V[(int)r] = value; }
    public int Gold { get => V[0]; set => V[0] = value; }
    public int Wood { get => V[1]; set => V[1] = value; }
    public int Stone { get => V[2]; set => V[2] = value; }
    public int Metal { get => V[3]; set => V[3] = value; }
    public int Essence { get => V[4]; set => V[4] = value; }

    public bool CanAfford(Resources cost)
    {
        for (int i = 0; i < V.Length; i++) if (V[i] < cost.V[i]) return false;
        return true;
    }

    public void Subtract(Resources c) { for (int i = 0; i < V.Length; i++) V[i] -= c.V[i]; }
    public void Add(Resources c) { for (int i = 0; i < V.Length; i++) V[i] += c.V[i]; }

    public Resources Scaled(float f)
    {
        var r = new Resources();
        for (int i = 0; i < V.Length; i++) r.V[i] = (int)MathF.Round(V[i] * f);
        return r;
    }

    public Resources Clone() => Scaled(1f);
}

public enum Biome { Forest, Cave, Tundra, Desert, Caatinga }

public enum NodeKind { Tree, Rock, Ore }

public sealed class BiomeDef
{
    public Biome Id;
    public string Name;
    public string Description;
    public uint Ground, GroundAlt;      // 0xRRGGBB
    public uint TreeColor, RockColor, OreColor;
    public string TreeName, RockName, OreName;
    public float TreeDensity, RockDensity, OreDensity; // fraction of cells
    public float EnemyHp = 1f, EnemySpeed = 1f, Bounty = 1f;

    public static readonly BiomeDef[] All =
    {
        new BiomeDef { Id = Biome.Forest, Name = "FLORESTA", Description = "MUITA MADEIRA. INIMIGOS EQUILIBRADOS.",
            Ground = 0x3E7B34, GroundAlt = 0x37702E, TreeColor = 0x1B5E20, RockColor = 0x8D8D8D, OreColor = 0xB0BEC5,
            TreeName = "ARVORE", RockName = "ROCHA", OreName = "FERRO",
            TreeDensity = 0.13f, RockDensity = 0.04f, OreDensity = 0.015f },
        new BiomeDef { Id = Biome.Cave, Name = "CAVERNA", Description = "RICA EM METAIS. POUCA MADEIRA.",
            Ground = 0x4A4650, GroundAlt = 0x433F49, TreeColor = 0x6D4C41, RockColor = 0x78909C, OreColor = 0xFFC107,
            TreeName = "RAIZES", RockName = "PEDRA", OreName = "OURO NEGRO",
            TreeDensity = 0.025f, RockDensity = 0.10f, OreDensity = 0.07f, EnemyHp = 1.1f },
        new BiomeDef { Id = Biome.Tundra, Name = "TUNDRA", Description = "INIMIGOS RESISTENTES. MUITA ROCHA.",
            Ground = 0xDCE8F0, GroundAlt = 0xCFDFEA, TreeColor = 0x2E5D4B, RockColor = 0x90A4AE, OreColor = 0x4FC3F7,
            TreeName = "PINHEIRO", RockName = "GELO", OreName = "CRISTAL",
            TreeDensity = 0.06f, RockDensity = 0.10f, OreDensity = 0.04f, EnemyHp = 1.3f },
        new BiomeDef { Id = Biome.Desert, Name = "DESERTO", Description = "INIMIGOS RAPIDOS. POUCA MADEIRA.",
            Ground = 0xE0C27A, GroundAlt = 0xD6B86C, TreeColor = 0x558B2F, RockColor = 0xBCAAA4, OreColor = 0xFF7043,
            TreeName = "CACTO", RockName = "ARENITO", OreName = "COBRE",
            TreeDensity = 0.03f, RockDensity = 0.07f, OreDensity = 0.05f, EnemySpeed = 1.2f, EnemyHp = 1.2f },
        new BiomeDef { Id = Biome.Caatinga, Name = "CAATINGA", Description = "SECA DURA. RECOMPENSAS MAIORES.",
            Ground = 0xB59A5B, GroundAlt = 0xA98E50, TreeColor = 0x7B8B3A, RockColor = 0x8D6E63, OreColor = 0xE0E0E0,
            TreeName = "MANDACARU", RockName = "LAJEDO", OreName = "PRATA",
            TreeDensity = 0.07f, RockDensity = 0.08f, OreDensity = 0.04f, EnemySpeed = 1.2f, EnemyHp = 1.5f, Bounty = 1.3f },
    };

    public static BiomeDef Get(Biome b) => All[(int)b];
}

public enum TowerType { Wall, Arrow, Cannon, Frost }

public sealed class TowerDef
{
    public TowerType Type;
    public string Name;
    public Resources Cost;
    public float Range;      // cells
    public float Damage;
    public float Rate;       // shots/s
    public float Splash;     // cells, 0 = single
    public float Slow;       // 0..1 speed reduction applied on hit
    public uint Color;
    public int MaxLevel = 3;

    public static readonly TowerDef[] All =
    {
        new TowerDef { Type = TowerType.Wall, Name = "MURO", Cost = new Resources(5, 3, 3), Range = 0, Damage = 0, Rate = 0, Color = 0x9E9E9E, MaxLevel = 1 },
        new TowerDef { Type = TowerType.Arrow, Name = "ARQUEIRA", Cost = new Resources(30, 5, 1), Range = 3.4f, Damage = 12, Rate = 1.6f, Color = 0xA1887F },
        new TowerDef { Type = TowerType.Cannon, Name = "CANHAO", Cost = new Resources(60, 0, 6, 4), Range = 3.0f, Damage = 34, Rate = 0.7f, Splash = 1.3f, Color = 0x455A64 },
        new TowerDef { Type = TowerType.Frost, Name = "GELO", Cost = new Resources(50, 2, 3, 3), Range = 3.0f, Damage = 5, Rate = 1.2f, Slow = 0.45f, Color = 0x4FC3F7 },
    };

    public static TowerDef Get(TowerType t) => All[(int)t];

    public static string RequirementText(TowerType t) => t switch
    {
        TowerType.Cannon => "FERREIRO NV1",
        TowerType.Frost => "ALQUIMISTA NV1",
        _ => "",
    };
}

public enum EnemyType { Grunt, Runner, Tank, Boss }

public sealed class EnemyDef
{
    public EnemyType Type;
    public string Name;
    public float Hp, Speed;   // speed in cells/s
    public int Bounty, Leak, EssenceBounty;
    public float Radius;
    public uint Color;

    public static readonly EnemyDef[] All =
    {
        new EnemyDef { Type = EnemyType.Grunt, Name = "SOLDADO", Hp = 40, Speed = 1.5f, Bounty = 5, Leak = 1, EssenceBounty = 1, Radius = 0.28f, Color = 0xC62828 },
        new EnemyDef { Type = EnemyType.Runner, Name = "CORREDOR", Hp = 24, Speed = 2.7f, Bounty = 4, Leak = 1, EssenceBounty = 1, Radius = 0.22f, Color = 0xFB8C00 },
        new EnemyDef { Type = EnemyType.Tank, Name = "BRUTO", Hp = 160, Speed = 0.95f, Bounty = 12, Leak = 2, EssenceBounty = 3, Radius = 0.36f, Color = 0x6A1B9A },
        new EnemyDef { Type = EnemyType.Boss, Name = "CHEFE", Hp = 900, Speed = 0.85f, Bounty = 80, Leak = 5, EssenceBounty = 20, Radius = 0.45f, Color = 0x212121 },
    };

    public static EnemyDef Get(EnemyType t) => All[(int)t];
}

public enum BuildingType { TownHall, House, Market, Blacksmith, Workshop, Alchemist, Warehouse }

public sealed class BuildingDef
{
    public BuildingType Type;
    public string Name, Description;
    public Resources BaseCost;
    public int MaxLevel = 5;
    public uint Color;

    public static readonly BuildingDef[] All =
    {
        new BuildingDef { Type = BuildingType.TownHall, Name = "PREFEITURA", Description = "LIBERA NIVEIS DAS OUTRAS CONSTRUCOES", BaseCost = new Resources(150, 40, 40, 10), Color = 0xFFD54F },
        new BuildingDef { Type = BuildingType.House, Name = "CASAS", Description = "+5 CIDADAOS POR NIVEL. CIDADAOS GERAM OURO", BaseCost = new Resources(60, 25, 10, 0), Color = 0xA1887F },
        new BuildingDef { Type = BuildingType.Market, Name = "MERCADO", Description = "+25% OURO DOS CIDADAOS POR NIVEL", BaseCost = new Resources(100, 20, 10, 0), Color = 0xE57373 },
        new BuildingDef { Type = BuildingType.Blacksmith, Name = "FERREIRO", Description = "+12% DANO DAS TORRES. NV1 LIBERA CANHAO", BaseCost = new Resources(120, 10, 30, 20), Color = 0x607D8B },
        new BuildingDef { Type = BuildingType.Workshop, Name = "OFICINA", Description = "+6% ALCANCE E +8% CADENCIA POR NIVEL", BaseCost = new Resources(110, 35, 20, 10), Color = 0x8D6E63 },
        new BuildingDef { Type = BuildingType.Alchemist, Name = "ALQUIMISTA", Description = "NV1 LIBERA TORRE DE GELO. MAIS LENTIDAO", BaseCost = new Resources(130, 15, 15, 25), Color = 0x7E57C2 },
        new BuildingDef { Type = BuildingType.Warehouse, Name = "ARMAZEM", Description = "RECURSOS INICIAIS NAS FASES", BaseCost = new Resources(90, 30, 30, 5), Color = 0xBCAAA4 },
    };

    public static BuildingDef Get(BuildingType t) => All[(int)t];

    public Resources CostFor(int currentLevel) => BaseCost.Scaled(MathF.Pow(1f + currentLevel, 1.6f));
}

public sealed class CityBonuses
{
    public float Damage = 1f, Range = 1f, Rate = 1f, SlowBonus = 0f, GoldMul = 1f;
    public Resources StartResources = new Resources();
    public int StartGold = 50;
    public HashSet<TowerType> Unlocked = new() { TowerType.Wall, TowerType.Arrow };
}
