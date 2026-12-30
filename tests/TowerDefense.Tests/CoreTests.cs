using TowerDefense.Core;
using Xunit;

public class CoreTests
{
    static Battle NewBattle(Biome b = Biome.Forest, int seed = 1)
    {
        var bonuses = new City().Bonuses();
        bonuses.StartGold = 10000;
        bonuses.StartResources = new Resources(0, 500, 500, 500);
        return new Battle(b, bonuses, seed);
    }

    [Fact]
    public void EveryBiomeHasPathFromSpawnToGoal()
    {
        foreach (Biome b in Enum.GetValues<Biome>())
            for (int seed = 0; seed < 5; seed++)
            {
                var m = GameMap.Generate(BiomeDef.Get(b), seed);
                Assert.True(m.Reachable(m.Spawn));
            }
    }

    [Fact]
    public void TowersCannotSealThePath()
    {
        var battle = NewBattle();
        var map = battle.Map;
        int x = 12;
        BuildResult last = BuildResult.Ok;
        for (int y = 0; y < GameMap.Height; y++)
        {
            map.Nodes[x, y] = null;
            last = battle.Build(TowerType.Wall, x, y);
            if (last != BuildResult.Ok) break;
        }
        Assert.Equal(BuildResult.Blocks, last);
        Assert.True(map.Reachable(map.Spawn));
    }

    [Fact]
    public void TowersDivertEnemies()
    {
        var battle = NewBattle();
        var map = battle.Map;
        float before = map.Field[map.Spawn.X, map.Spawn.Y];
        for (int y = 0; y < GameMap.Height - 2; y++)
        {
            map.Nodes[12, y] = null;
            battle.Build(TowerType.Wall, 12, y);
        }
        Assert.True(map.Field[map.Spawn.X, map.Spawn.Y] > before);
    }

    [Fact]
    public void BuildPreviewShowsNewRouteWithoutPlacingTower()
    {
        var battle = NewBattle();
        bool found = false;
        List<(int X, int Y)> route = null;
        int buildX = -1, buildY = -1;

        for (int x = 0; x < GameMap.Width && !found; x++)
            for (int y = 0; y < GameMap.Height && !found; y++)
                if (battle.PreviewBuild(TowerType.Wall, x, y, out route) == BuildResult.Ok)
                {
                    buildX = x;
                    buildY = y;
                    found = true;
                }

        Assert.True(found);
        Assert.Equal(battle.Map.Spawn, route[0]);
        Assert.Equal(battle.Map.Goal, route[^1]);
        Assert.Null(battle.Map.Towers[buildX, buildY]);
        Assert.True(battle.Map.Reachable(battle.Map.Spawn));
    }

    [Fact]
    public void UndefendedWavesLeakAndDefendedKill()
    {
        var undefended = NewBattle();
        undefended.StartWave();
        for (int i = 0; i < 60 * 60 && undefended.WaveInProgress; i++) undefended.Update(1f / 60);
        Assert.True(undefended.Lives < Battle.StartLives);

        var defended = NewBattle();
        for (int x = 3; x < 22; x += 2)
            for (int y = 1; y < GameMap.Height; y += 3)
            {
                defended.Map.Nodes[x, y] = null;
                defended.Build(TowerType.Arrow, x, y);
            }
        defended.StartWave();
        for (int i = 0; i < 60 * 90 && defended.WaveInProgress; i++) defended.Update(1f / 60);
        Assert.True(defended.Kills > 0);
        Assert.True(defended.Stock.Essence > 0);
        Assert.Equal(Battle.StartLives, defended.Lives);
    }

    [Theory]
    [InlineData(TowerType.Arrow)]
    [InlineData(TowerType.Cannon)]
    [InlineData(TowerType.Frost)]
    public void FiringEventIdentifiesAttackingTower(TowerType type)
    {
        var battle = NewBattle();
        var spawn = battle.Map.Spawn;
        battle.Towers.Add(new Tower { X = spawn.X + 1, Y = spawn.Y, Def = TowerDef.Get(type) });
        battle.Enemies.Add(new Enemy
        {
            Def = EnemyDef.Get(EnemyType.Grunt),
            Pos = new System.Numerics.Vector2(spawn.X + 0.5f, spawn.Y + 0.5f),
            Hp = 100, SpeedMul = 0,
        });
        var shots = new List<TowerType>();
        battle.TowerFired += shots.Add;

        battle.Update(0.01f);
        battle.Update(0.01f);

        Assert.Equal(new[] { type }, shots);
    }

    [Fact]
    public void ImpactEventsOnlyReportEnemiesActuallyHit()
    {
        var battle = NewBattle();
        var spawn = battle.Map.Spawn;
        var pos = new System.Numerics.Vector2(spawn.X + 0.5f, spawn.Y + 0.5f);
        for (int i = 0; i < 2; i++)
            battle.Enemies.Add(new Enemy { Def = EnemyDef.Get(EnemyType.Grunt), Pos = pos, Hp = 100, SpeedMul = 0 });
        battle.Projectiles.Add(new Projectile { Pos = pos, LastTarget = pos, Splash = 1, Damage = 10 });
        battle.Projectiles.Add(new Projectile { Pos = pos, LastTarget = pos, Damage = 10 });
        int hits = 0;
        battle.EnemyHit += () => hits++;

        battle.Update(0);
        battle.Update(0);

        Assert.Equal(2, hits);
        Assert.All(battle.Enemies, enemy => Assert.Equal(90, enemy.Hp));
    }

    [Fact]
    public void ReachingGoalReportsLeakOnce()
    {
        var battle = NewBattle();
        var goal = battle.Map.Goal;
        battle.Enemies.Add(new Enemy
        {
            Def = EnemyDef.Get(EnemyType.Tank),
            Pos = new System.Numerics.Vector2(goal.X + 0.5f, goal.Y + 0.5f),
            Hp = 100,
        });
        int leaks = 0;
        battle.EnemyReachedGoal += () => leaks++;

        battle.Update(0);
        battle.Update(0);

        Assert.Equal(1, leaks);
        Assert.Equal(Battle.StartLives - EnemyDef.Get(EnemyType.Tank).Leak, battle.Lives);
    }

    [Fact]
    public void HarvestGivesResourcesAndFreesCell()
    {
        var battle = NewBattle();
        var n = battle.Map.Nodes.Cast<ResourceNode>().First(r => r != null);
        int before = battle.Stock[n.Resource];
        while (battle.Map.Nodes[n.X, n.Y] != null) battle.Harvest(n.X, n.Y);
        Assert.True(battle.Stock[n.Resource] > before);
    }

    [Fact]
    public void HiredVillagerAutomaticallyHarvestsAssignedNode()
    {
        var battle = NewBattle();
        battle.Stock.Essence = Battle.VillagerEssenceCost;
        var node = battle.Map.Nodes.Cast<ResourceNode>().First(n => n != null);
        int before = battle.Stock[node.Resource];

        Assert.True(battle.HireVillager());
        Assert.Equal(0, battle.Stock.Essence);
        Assert.True(battle.AssignVillager(node));
        for (int i = 0; i < 60 * 6; i++) battle.Update(1f / 60);

        Assert.True(battle.Stock[node.Resource] > before);
        Assert.Null(battle.Villagers[0].Target);
        Assert.Equal(1, battle.AvailableVillagers);
        Assert.False(battle.CanHireVillager);
        var nextNode = battle.Map.Nodes.Cast<ResourceNode>().First(n => n != null);
        Assert.True(battle.AssignVillager(nextNode));
    }

    [Fact]
    public void VillagerCollectionQueueKeepsDragOrder()
    {
        var battle = NewBattle();
        battle.Stock.Essence = Battle.VillagerEssenceCost;
        var nodes = battle.Map.Nodes.Cast<ResourceNode>().Where(n => n != null).Take(3).ToArray();
        Assert.Equal(3, nodes.Length);
        Assert.True(battle.HireVillager());

        Assert.True(battle.QueueCollection(nodes[0].X, nodes[0].Y));
        Assert.True(battle.QueueCollection(nodes[1].X, nodes[1].Y));
        Assert.True(battle.QueueCollection(nodes[2].X, nodes[2].Y));
        Assert.False(battle.QueueCollection(nodes[1].X, nodes[1].Y));
        Assert.Same(nodes[0], battle.Villagers[0].Target);
        Assert.Equal(2, battle.QueuedCollectionCount);

        for (int i = 0; i < 60 * 6; i++) battle.Update(1f / 60);
        Assert.Same(nodes[1], battle.Villagers[0].Target);
        Assert.Equal(1, battle.QueuedCollectionCount);
    }

    [Fact]
    public void CityUpgradeUnlocksTowerAndSaves()
    {
        var city = new City();
        city.Stock = new Resources(5000, 500, 500, 500);
        Assert.DoesNotContain(TowerType.Cannon, city.Bonuses().Unlocked);
        Assert.True(city.Upgrade(BuildingType.TownHall));
        Assert.True(city.Upgrade(BuildingType.Blacksmith));
        Assert.Contains(TowerType.Cannon, city.Bonuses().Unlocked);
        Assert.True(city.Bonuses().Damage > 1f);

        var loaded = City.FromJson(city.ToJson());
        Assert.Equal(city.Levels, loaded.Levels);
        Assert.Equal(city.Stock.V, loaded.Stock.V);
    }

    [Fact]
    public void OldSavesLoadWithEssenceAndEssenceCarriesBetweenBattles()
    {
        var oldSave = """{"Levels":[1,1,0,0,0,0,0],"Stock":[200,60,40,10],"Citizens":5,"Completed":[false,false,false,false,false]}""";
        var city = City.FromJson(oldSave);
        Assert.Equal(0, city.Stock.Essence);
        Assert.Equal(0, city.Level(BuildingType.Farm));
        Assert.Equal(6, city.Stock.V.Length);

        city.Stock.Essence = 6;
        var bonuses = city.PrepareBattle(out _);
        Assert.Equal(6, bonuses.StartResources.Essence);
        Assert.Equal(0, city.Stock.Essence);
        city.ApplyResult(Biome.Forest, false, new Resources(0, 0, 0, 0, 4));
        Assert.Equal(2, city.Stock.Essence);
    }

    [Fact]
    public void FarmProducesFoodAndAddsGoldIncome()
    {
        var city = new City();
        Assert.True(city.Upgrade(BuildingType.Farm));
        float goldRate = city.GoldPerSecond;
        int goldBefore = city.Stock.Gold;

        city.Update(10f);

        Assert.True(city.Stock.Food > 0);
        Assert.True(goldRate > 1f);
        Assert.True(city.Stock.Gold > goldBefore);
    }

    [Theory]
    [InlineData(Biome.Forest, EnemyType.ForestScout, EnemyType.ForestTreant)]
    [InlineData(Biome.Cave, EnemyType.CaveCrawler, EnemyType.CaveBehemoth)]
    [InlineData(Biome.Tundra, EnemyType.TundraWarg, EnemyType.TundraYeti)]
    [InlineData(Biome.Desert, EnemyType.DesertRaider, EnemyType.DesertWyrm)]
    [InlineData(Biome.Caatinga, EnemyType.CaatingaStalker, EnemyType.CaatingaColossus)]
    [InlineData(Biome.Castle, EnemyType.CastleGuard, EnemyType.EvilMage)]
    [InlineData(Biome.Dungeon, EnemyType.DungeonPrisoner, EnemyType.PossessedExecutioner)]
    [InlineData(Biome.Volcano, EnemyType.MagmaImp, EnemyType.MagmaMonster)]
    public void WavesAddBiomeEnemiesAndRoundResources(Biome biome, EnemyType normal, EnemyType boss)
    {
        var battle = NewBattle(biome);
        int before = battle.Map.Nodes.Cast<ResourceNode>().Count(n => n != null);

        battle.StartWave();

        Assert.Contains(normal, battle.PendingEnemyTypes);
        Assert.DoesNotContain(boss, battle.PendingEnemyTypes);
        Assert.True(battle.Map.Nodes.Cast<ResourceNode>().Count(n => n != null) > before);
        Assert.True(battle.Map.Reachable(battle.Map.Spawn));

        battle.Wave = Battle.TotalWaves - 1;
        battle.StartWave();

        Assert.Contains(EnemyType.Boss, battle.PendingEnemyTypes);
        Assert.Contains(boss, battle.PendingEnemyTypes);
        Assert.True(battle.Map.Reachable(battle.Map.Spawn));
    }

    [Fact]
    public void ExpandingPhasesPreservesLegacyCompletionProgress()
    {
        var oldSave = """{"Levels":[1,1,0,0,0,0,0,0],"Stock":[200,60,40,10,0,3],"Citizens":5,"Completed":[true,false,true,false,true]}""";

        var city = City.FromJson(oldSave);

        Assert.Equal(8, city.Completed.Length);
        Assert.True(city.Completed[0]);
        Assert.True(city.Completed[2]);
        Assert.True(city.Completed[4]);
        Assert.False(city.Completed[5]);
        Assert.False(city.Completed[6]);
        Assert.False(city.Completed[7]);
        Assert.True(city.IsUnlocked(Biome.Castle));
        Assert.False(city.IsUnlocked(Biome.Dungeon));
    }

    [Fact]
    public void CitizensGenerateGoldAndWinUnlocksNextBiome()
    {
        var city = new City();
        int g = city.Stock.Gold;
        city.Update(30f);
        Assert.True(city.Stock.Gold > g);
        Assert.False(city.IsUnlocked(Biome.Cave));
        city.ApplyResult(Biome.Forest, true, new Resources(0, 5, 5, 5));
        Assert.True(city.IsUnlocked(Biome.Cave));
    }
}
