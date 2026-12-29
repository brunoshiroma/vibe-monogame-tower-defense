using System.Numerics;

namespace TowerDefense.Core;

public sealed class ResourceNode
{
    public int X, Y;
    public NodeKind Kind;
    public int Hits = 3;
    public int Yield;
    public int Variant;

    public Res Resource => Kind == NodeKind.Tree ? Res.Wood : Kind == NodeKind.Rock ? Res.Stone : Res.Metal;
}

public sealed class Tower
{
    public int X, Y;
    public TowerDef Def;
    public int Level = 1;
    public float Cooldown, Angle;
    public Resources Invested = new Resources();
    public Vector2 Center => new Vector2(X + 0.5f, Y + 0.5f);
}

public sealed class Villager
{
    public ResourceNode Target;
    public float Cooldown;
}

public sealed class Enemy
{
    public EnemyDef Def;
    public Vector2 Pos;
    public float Hp, MaxHp, SpeedMul = 1f;
    public int Bounty;
    public float SlowTime, SlowFactor;
    public bool Alive = true;
    public Vector2 Heading = Vector2.UnitX;
    public int CellX => (int)MathF.Floor(Pos.X);
    public int CellY => (int)MathF.Floor(Pos.Y);
}

public sealed class Projectile
{
    public Vector2 Pos;
    public Enemy Target;
    public Vector2 LastTarget;
    public float Damage, Splash, Slow;
    public uint Color;
    public bool Done;
}

public sealed class FloatingText
{
    public Vector2 Pos;
    public string Text;
    public uint Color;
    public float Ttl = 1f;
}

public sealed class GameMap
{
    public const int Width = 26, Height = 15;

    public readonly ResourceNode[,] Nodes = new ResourceNode[Width, Height];
    public readonly Tower[,] Towers = new Tower[Width, Height];
    public (int X, int Y) Spawn, Goal;
    public float[,] Field = new float[Width, Height];

    public static bool InBounds(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height;
    public bool Blocked(int x, int y) => Nodes[x, y] != null || Towers[x, y] != null;
    public bool IsSpecial(int x, int y) => (x, y) == Spawn || (x, y) == Goal;

    public static GameMap Generate(BiomeDef biome, int seed)
    {
        var rng = new Random(seed);
        var m = new GameMap();
        m.Spawn = (0, rng.Next(3, Height - 3));
        m.Goal = (Width - 1, rng.Next(3, Height - 3));
        for (int x = 2; x < Width - 2; x++)
            for (int y = 0; y < Height; y++)
            {
                float roll = (float)rng.NextDouble();
                NodeKind kind;
                if (roll < biome.TreeDensity) kind = NodeKind.Tree;
                else if (roll < biome.TreeDensity + biome.RockDensity) kind = NodeKind.Rock;
                else if (roll < biome.TreeDensity + biome.RockDensity + biome.OreDensity) kind = NodeKind.Ore;
                else continue;
                var n = new ResourceNode
                {
                    X = x, Y = y, Kind = kind, Variant = rng.Next(4),
                    Yield = kind == NodeKind.Ore ? rng.Next(3, 6) : rng.Next(4, 8),
                };
                m.Nodes[x, y] = n;
                m.RecomputeField();
                if (!m.Reachable(m.Spawn)) m.Nodes[x, y] = null;
            }
        m.RecomputeField();
        return m;
    }

    public bool Reachable((int X, int Y) c) => float.IsFinite(Field[c.X, c.Y]);

    public bool CanStep(int x, int y, int dx, int dy)
    {
        int nx = x + dx, ny = y + dy;
        if (!InBounds(nx, ny) || Blocked(nx, ny)) return false;
        if (dx != 0 && dy != 0 && (Blocked(x + dx, y) || Blocked(x, y + dy))) return false;
        return true;
    }

    static readonly (int, int)[] Dirs = { (1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (1, -1), (-1, 1), (-1, -1) };

    public void RecomputeField() => Field = ComputeField();

    public float[,] ComputeField()
    {
        var f = new float[Width, Height];
        for (int x = 0; x < Width; x++) for (int y = 0; y < Height; y++) f[x, y] = float.PositiveInfinity;
        var pq = new PriorityQueue<(int, int), float>();
        f[Goal.X, Goal.Y] = 0;
        pq.Enqueue(Goal, 0);
        while (pq.TryDequeue(out var c, out float d))
        {
            if (d > f[c.Item1, c.Item2]) continue;
            foreach (var (dx, dy) in Dirs)
            {
                // CanStep is symmetric, so stepping outward from the goal equals stepping toward it.
                if (!CanStep(c.Item1, c.Item2, dx, dy)) continue;
                int nx = c.Item1 + dx, ny = c.Item2 + dy;
                float nd = d + (dx != 0 && dy != 0 ? 1.4142f : 1f);
                if (nd < f[nx, ny]) { f[nx, ny] = nd; pq.Enqueue((nx, ny), nd); }
            }
        }
        return f;
    }

    /// <summary>Best neighbour cell for an enemy standing at (x, y), or the same cell if none is better.</summary>
    public (int X, int Y) NextCell(int x, int y) => NextCell(x, y, Field);

    public (int X, int Y) NextCell(int x, int y, float[,] field)
    {
        var best = (x, y);
        float bd = field[x, y];
        foreach (var (dx, dy) in Dirs)
        {
            if (!CanStep(x, y, dx, dy)) continue;
            float d = field[x + dx, y + dy];
            if (d < bd) { bd = d; best = (x + dx, y + dy); }
        }
        return best;
    }
}
