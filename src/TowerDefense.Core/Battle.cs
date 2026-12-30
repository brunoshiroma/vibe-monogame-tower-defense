using System.Numerics;

namespace TowerDefense.Core;

public enum BattleState { Playing, Won, Lost }

public enum BuildResult { Ok, Invalid, Occupied, Blocks, Locked, NoResources }

public sealed class Battle
{
    public const int TotalWaves = 10;
    public const int StartLives = 20;
    public const int VillagerEssenceCost = 3;
    public const float VillagerHarvestInterval = 1.5f;

    public readonly BiomeDef Biome;
    public readonly CityBonuses Bonuses;
    public readonly GameMap Map;
    public readonly Resources Stock;
    public readonly List<Tower> Towers = new();
    public readonly List<Villager> Villagers = new();
    public readonly List<Enemy> Enemies = new();
    public readonly List<Projectile> Projectiles = new();
    public readonly List<FloatingText> Texts = new();
    readonly Queue<ResourceNode> _collectionQueue = new();

    public int Wave;
    public int Lives = StartLives;
    public BattleState State = BattleState.Playing;
    public int Kills;

    public event Action<TowerType> TowerFired;
    public event Action EnemyHit;
    public event Action EnemyReachedGoal;

    readonly Random _rng;
    readonly Queue<EnemyType> _queue = new();
    float _spawnTimer;
    readonly int _biomeIndex;

    public Battle(Biome biome, CityBonuses bonuses, int seed)
    {
        Biome = BiomeDef.Get(biome);
        _biomeIndex = (int)biome;
        Bonuses = bonuses;
        _rng = new Random(seed * 31 + 7);
        Map = GameMap.Generate(Biome, seed);
        Stock = new Resources(bonuses.StartGold);
        Stock.Add(bonuses.StartResources);
    }

    public bool WaveInProgress => _queue.Count > 0 || Enemies.Count > 0;
    public bool CanStartWave => State == BattleState.Playing && Wave < TotalWaves;
    public int PendingSpawns => _queue.Count;
    public IEnumerable<EnemyType> PendingEnemyTypes => _queue;
    public int AvailableVillagers => Villagers.Count(v => v.Target == null);
    public int QueuedCollectionCount => _collectionQueue.Count;
    public IEnumerable<ResourceNode> QueuedCollection => _collectionQueue;
    public bool CanHireVillager => State == BattleState.Playing && Stock.Essence >= VillagerEssenceCost;

    public bool HireVillager()
    {
        if (!CanHireVillager) return false;
        Stock.Essence -= VillagerEssenceCost;
        Villagers.Add(new Villager());
        return true;
    }

    public bool QueueCollection(int x, int y)
    {
        if (!GameMap.InBounds(x, y)) return false;
        var node = Map.Nodes[x, y];
        if (node == null || _collectionQueue.Contains(node) || Villagers.Any(v => v.Target == node)) return false;
        _collectionQueue.Enqueue(node);
        AssignQueuedVillagers();
        return true;
    }

    void AssignQueuedVillagers()
    {
        foreach (var villager in Villagers)
        {
            if (villager.Target != null) continue;
            while (_collectionQueue.Count > 0)
            {
                var node = _collectionQueue.Dequeue();
                if (Map.Nodes[node.X, node.Y] != node || Villagers.Any(v => v.Target == node)) continue;
                villager.Target = node;
                villager.Cooldown = 0.5f;
                break;
            }
        }
    }

    public bool AssignVillager(ResourceNode node)
    {
        if (node == null || !GameMap.InBounds(node.X, node.Y) || Map.Nodes[node.X, node.Y] != node) return false;
        var villager = Villagers.FirstOrDefault(v => v.Target == null);
        if (villager == null) return false;
        villager.Target = node;
        villager.Cooldown = 0.5f;
        return true;
    }

    public void StartWave()
    {
        if (!CanStartWave) return;
        Wave++;
        int n = Wave;
        var list = new List<EnemyType>();
        for (int i = 0; i < 4 + n * 2; i++) list.Add(EnemyType.Grunt);
        if (n >= 3) for (int i = 0; i < n; i++) list.Add(EnemyType.Runner);
        if (n >= 5) for (int i = 0; i < n - 3; i++) list.Add(EnemyType.Tank);
        list.Add(Biome.ScenarioEnemy);
        if (n == TotalWaves)
        {
            list.Add(EnemyType.Boss);
            list.Add(Biome.ScenarioBoss);
        }
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = _rng.Next(i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
        foreach (var t in list) _queue.Enqueue(t);
        AddRoundResources();
    }

    void AddRoundResources()
    {
        int target = 2 + Wave / 2;
        int added = 0;
        for (int attempt = 0; attempt < target * 20 && added < target; attempt++)
        {
            int x = _rng.Next(1, GameMap.Width - 1), y = _rng.Next(GameMap.Height);
            if (Map.IsSpecial(x, y) || Map.Blocked(x, y)) continue;
            if (Enemies.Any(e => e.Alive && Math.Abs(e.CellX - x) <= 1 && Math.Abs(e.CellY - y) <= 1)) continue;

            var n = new ResourceNode
            {
                X = x,
                Y = y,
                Kind = RandomNodeKind(),
                Variant = _rng.Next(4),
                Yield = _rng.Next(4, 8),
            };
            Map.Nodes[x, y] = n;
            var field = Map.ComputeField();
            bool reachable = float.IsFinite(field[Map.Spawn.X, Map.Spawn.Y])
                && Enemies.Where(e => e.Alive).All(e =>
                {
                    int ex = Math.Clamp(e.CellX, 0, GameMap.Width - 1);
                    int ey = Math.Clamp(e.CellY, 0, GameMap.Height - 1);
                    return float.IsFinite(field[ex, ey]);
                });
            if (reachable)
            {
                Map.Field = field;
                added++;
            }
            else Map.Nodes[x, y] = null;
        }
    }

    NodeKind RandomNodeKind()
    {
        float total = Biome.TreeDensity + Biome.RockDensity + Biome.OreDensity;
        float roll = (float)_rng.NextDouble() * total;
        if (roll < Biome.TreeDensity) return NodeKind.Tree;
        if (roll < Biome.TreeDensity + Biome.RockDensity) return NodeKind.Rock;
        return NodeKind.Ore;
    }

    float HpScale => (1f + 0.15f * (Wave - 1)) * Biome.EnemyHp * (1f + 0.2f * _biomeIndex);

    void Spawn(EnemyType type)
    {
        var def = EnemyDef.Get(type);
        float hp = def.Hp * HpScale;
        var jitter = new Vector2((float)_rng.NextDouble() * 0.4f - 0.2f, (float)_rng.NextDouble() * 0.4f - 0.2f);
        Enemies.Add(new Enemy
        {
            Def = def,
            Pos = new Vector2(Map.Spawn.X + 0.5f, Map.Spawn.Y + 0.5f) + jitter,
            Hp = hp, MaxHp = hp,
            SpeedMul = Biome.EnemySpeed,
            Bounty = Math.Max(1, (int)MathF.Round(def.Bounty * Biome.Bounty * Bonuses.GoldMul)),
        });
    }

    // ---- Stats ----
    public float TowerDamage(Tower t) => t.Def.Damage * Bonuses.Damage * (1f + 0.5f * (t.Level - 1));
    public float TowerRange(Tower t) => t.Def.Range * Bonuses.Range + 0.3f * (t.Level - 1);
    public float TowerRate(Tower t) => t.Def.Rate * Bonuses.Rate;
    public float TowerSlow(Tower t) => t.Def.Slow > 0 ? Math.Min(0.8f, t.Def.Slow + Bonuses.SlowBonus + 0.05f * (t.Level - 1)) : 0f;

    public Resources UpgradeCost(Tower t) => t.Def.Cost.Scaled(0.6f * t.Level);
    public bool CanUpgrade(Tower t) => t.Level < t.Def.MaxLevel && Stock.CanAfford(UpgradeCost(t));

    public bool Upgrade(Tower t)
    {
        if (!CanUpgrade(t)) return false;
        var c = UpgradeCost(t);
        Stock.Subtract(c);
        t.Invested.Add(c);
        t.Level++;
        return true;
    }

    // ---- Building ----
    public BuildResult CheckBuild(TowerType type, int x, int y)
    {
        if (!GameMap.InBounds(x, y) || Map.IsSpecial(x, y)) return BuildResult.Invalid;
        if (!Bonuses.Unlocked.Contains(type)) return BuildResult.Locked;
        if (Map.Blocked(x, y)) return BuildResult.Occupied;
        foreach (var e in Enemies)
            if (e.CellX == x && e.CellY == y) return BuildResult.Occupied;
        if (!Stock.CanAfford(TowerDef.Get(type).Cost)) return BuildResult.NoResources;

        // The tower may divert enemies but never seal the path.
        var tmp = new Tower { X = x, Y = y, Def = TowerDef.Get(type) };
        Map.Towers[x, y] = tmp;
        var field = Map.ComputeField();
        Map.Towers[x, y] = null;
        if (!float.IsFinite(field[Map.Spawn.X, Map.Spawn.Y])) return BuildResult.Blocks;
        foreach (var e in Enemies)
            if (!float.IsFinite(field[e.CellX, e.CellY])) return BuildResult.Blocks;
        return BuildResult.Ok;
    }

    public BuildResult PreviewBuild(TowerType type, int x, int y, out List<(int X, int Y)> route)
    {
        route = new List<(int X, int Y)>();
        var result = CheckBuild(type, x, y);
        if (result != BuildResult.Ok) return result;

        var tmp = new Tower { X = x, Y = y, Def = TowerDef.Get(type) };
        Map.Towers[x, y] = tmp;
        try
        {
            var field = Map.ComputeField();
            var cell = Map.Spawn;
            route.Add(cell);
            for (int i = 0; i < GameMap.Width * GameMap.Height && cell != Map.Goal; i++)
            {
                var next = Map.NextCell(cell.X, cell.Y, field);
                if (next == cell)
                {
                    route.Clear();
                    break;
                }
                cell = next;
                route.Add(cell);
            }
            if (cell != Map.Goal) route.Clear();
        }
        finally
        {
            Map.Towers[x, y] = null;
        }
        return route.Count > 0 ? BuildResult.Ok : BuildResult.Blocks;
    }

    public BuildResult Build(TowerType type, int x, int y)
    {
        var r = CheckBuild(type, x, y);
        if (r != BuildResult.Ok) return r;
        var def = TowerDef.Get(type);
        Stock.Subtract(def.Cost);
        var t = new Tower { X = x, Y = y, Def = def, Invested = def.Cost.Clone() };
        Towers.Add(t);
        Map.Towers[x, y] = t;
        Map.RecomputeField();
        return BuildResult.Ok;
    }

    public void Sell(Tower t)
    {
        Stock.Add(t.Invested.Scaled(0.6f));
        Towers.Remove(t);
        Map.Towers[t.X, t.Y] = null;
        Map.RecomputeField();
    }

    /// <summary>Hit a resource node; returns true if something was hit.</summary>
    public bool Harvest(int x, int y)
    {
        if (!GameMap.InBounds(x, y)) return false;
        var n = Map.Nodes[x, y];
        if (n == null) return false;
        Harvest(n);
        return true;
    }

    void Harvest(ResourceNode n)
    {
        n.Hits--;
        int gain = 1;
        if (n.Hits <= 0)
        {
            gain = Math.Max(1, n.Yield - 2);
            Map.Nodes[n.X, n.Y] = null;
            Map.RecomputeField();
        }
        Stock[n.Resource] += gain;
        Texts.Add(new FloatingText { Pos = new Vector2(n.X + 0.5f, n.Y), Text = "+" + gain, Color = 0xFFFFFF });
    }

    // ---- Simulation ----
    public void Update(float dt)
    {
        if (State != BattleState.Playing) return;

        _spawnTimer -= dt;
        if (_queue.Count > 0 && _spawnTimer <= 0)
        {
            Spawn(_queue.Dequeue());
            _spawnTimer = 0.75f;
        }

        UpdateEnemies(dt);
        UpdateVillagers(dt);
        UpdateTowers(dt);
        UpdateProjectiles(dt);

        Enemies.RemoveAll(e => !e.Alive);
        Projectiles.RemoveAll(p => p.Done);
        foreach (var t in Texts) { t.Ttl -= dt; t.Pos.Y -= dt * 0.6f; }
        Texts.RemoveAll(t => t.Ttl <= 0);

        if (Lives <= 0) { Lives = 0; State = BattleState.Lost; }
        else if (Wave >= TotalWaves && !WaveInProgress) State = BattleState.Won;
    }

    void UpdateVillagers(float dt)
    {
        AssignQueuedVillagers();
        foreach (var villager in Villagers)
        {
            if (villager.Target == null) continue;
            var target = villager.Target;
            if (Map.Nodes[target.X, target.Y] != target)
            {
                villager.Target = null;
                continue;
            }
            villager.Cooldown -= dt;
            if (villager.Cooldown > 0) continue;
            Harvest(target);
            villager.Cooldown = VillagerHarvestInterval;
            if (Map.Nodes[target.X, target.Y] != target) villager.Target = null;
        }
        AssignQueuedVillagers();
    }

    void UpdateEnemies(float dt)
    {
        foreach (var e in Enemies)
        {
            if (!e.Alive) continue;
            int cx = Math.Clamp(e.CellX, 0, GameMap.Width - 1), cy = Math.Clamp(e.CellY, 0, GameMap.Height - 1);

            if ((cx, cy) == Map.Goal)
            {
                var gc = new Vector2(cx + 0.5f, cy + 0.5f);
                if (Vector2.Distance(e.Pos, gc) < 0.45f)
                {
                    Lives -= e.Def.Leak;
                    e.Alive = false;
                    EnemyReachedGoal?.Invoke();
                    continue;
                }
            }

            var next = Map.NextCell(cx, cy);
            Vector2 target = (next == (cx, cy)) ? new Vector2(cx + 0.5f, cy + 0.5f) : new Vector2(next.X + 0.5f, next.Y + 0.5f);
            var dir = target - e.Pos;
            float len = dir.Length();
            if (len > 0.001f) dir /= len;
            e.Heading = Vector2.Lerp(e.Heading, dir, Math.Min(1f, dt * 10f));

            if (e.SlowTime > 0) e.SlowTime -= dt;
            float speed = e.Def.Speed * e.SpeedMul * (e.SlowTime > 0 ? 1f - e.SlowFactor : 1f);
            float step = Math.Min(speed * dt, len);
            e.Pos += (len > 0.001f ? dir : Vector2.Zero) * step;
        }
    }

    void UpdateTowers(float dt)
    {
        foreach (var t in Towers)
        {
            if (t.Def.Damage <= 0) continue;
            t.Cooldown -= dt;
            if (t.Cooldown > 0) continue;
            float range = TowerRange(t);
            Enemy best = null;
            float bestD = float.MaxValue;
            foreach (var e in Enemies)
            {
                if (!e.Alive) continue;
                if (Vector2.Distance(t.Center, e.Pos) > range) continue;
                int cx = Math.Clamp(e.CellX, 0, GameMap.Width - 1), cy = Math.Clamp(e.CellY, 0, GameMap.Height - 1);
                float d = Map.Field[cx, cy]; // closest to the goal first
                if (d < bestD) { bestD = d; best = e; }
            }
            if (best == null) continue;
            t.Cooldown = 1f / TowerRate(t);
            t.Angle = MathF.Atan2(best.Pos.Y - t.Center.Y, best.Pos.X - t.Center.X);
            Projectiles.Add(new Projectile
            {
                Pos = t.Center, Target = best, LastTarget = best.Pos,
                Damage = TowerDamage(t), Splash = t.Def.Splash, Slow = TowerSlow(t),
                Color = t.Def.Color,
            });
            TowerFired?.Invoke(t.Def.Type);
        }
    }

    void UpdateProjectiles(float dt)
    {
        foreach (var p in Projectiles)
        {
            if (p.Target != null && p.Target.Alive) p.LastTarget = p.Target.Pos;
            var d = p.LastTarget - p.Pos;
            float len = d.Length();
            float step = 12f * dt;
            if (len <= step) { Impact(p); p.Done = true; }
            else p.Pos += d / len * step;
        }
    }

    void Impact(Projectile p)
    {
        if (p.Splash > 0)
        {
            foreach (var e in Enemies)
                if (e.Alive && Vector2.Distance(e.Pos, p.LastTarget) <= p.Splash) Hit(e, p);
        }
        else if (p.Target != null && p.Target.Alive) Hit(p.Target, p);
    }

    void Hit(Enemy e, Projectile p)
    {
        e.Hp -= p.Damage;
        EnemyHit?.Invoke();
        if (p.Slow > 0) { e.SlowFactor = e.SlowTime > 0 ? Math.Max(e.SlowFactor, p.Slow) : p.Slow; e.SlowTime = 1.5f; }
        if (e.Hp <= 0 && e.Alive)
        {
            e.Alive = false;
            Kills++;
            Stock.Gold += e.Bounty;
            Stock.Essence += e.Def.EssenceBounty;
            Texts.Add(new FloatingText { Pos = e.Pos, Text = "+" + e.Bounty, Color = 0xFFD54F });
            Texts.Add(new FloatingText { Pos = e.Pos + new Vector2(0, -0.3f), Text = "+" + e.Def.EssenceBounty, Color = 0xCE93D8 });
        }
    }
}
