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
        Assert.Equal(Battle.StartLives, defended.Lives);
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
