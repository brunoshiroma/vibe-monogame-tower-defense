using Microsoft.Xna.Framework;
using TowerDefense.Core;

namespace TowerDefense;

public sealed class PhaseSelectScreen : Screen
{
    Biome _selected = Biome.Forest;
    float _time;

    public PhaseSelectScreen(TowerDefenseGame g) : base(g)
    {
        foreach (var biome in BiomeDef.All)
            if (G.City.IsUnlocked(biome.Id)) _selected = biome.Id;
    }

    public override Color Background => new Color(21, 28, 38);

    public override void Update(float dt) => _time += dt;

    public override void Back() => G.Go(new CityScreen(G));

    public override void Frame(Ui ui)
    {
        var g = ui.G;
        var city = G.City;
        var selected = BiomeDef.Get(_selected);
        var island = new Rectangle(20, 72, 1240, 494);

        if (ui.Drawing)
        {
            g.Rect(0, 0, Gfx.W, 62, Ui.Panel);
            g.Text("SELECAO DE FASE", 24, 18, 3, Ui.Gold, true);
            g.Text("ESC: CIDADE", 1110, 24, 2, Color.Gray);
            BiomeScene.DrawIsland(g, island, city, _selected, _time);
        }

        foreach (var (biome, bounds) in BiomeScene.MapRegions(island))
        {
            if (!ui.Drawing && ui.Clicked(bounds))
            {
                _selected = biome;
                ui.Consumed = true;
            }
        }

        selected = BiomeDef.Get(_selected);
        if (ui.Drawing)
        {
            var details = new Rectangle(20, 574, 1240, 44);
            g.Rect(details, Ui.PanelLight);
            g.Frame(details, Color.Black * 0.55f);
            g.Text(selected.Name, details.X + 14, details.Y + 6, 2, Color.White, true);
            g.Text("CHEFE: " + EnemyDef.Get(selected.ScenarioBoss).Name,
                details.X + 235, details.Y + 6, 2, Ui.Gold, true);
            g.Text(selected.Description, details.X + 235, details.Y + 27, 1, new Color(196, 207, 220));
            g.Text("INIMIGO: " + EnemyDef.Get(selected.ScenarioEnemy).Name,
                details.X + 690, details.Y + 27, 1, new Color(196, 207, 220));
        }

        var backButton = new Rectangle(20, 630, 270, 56);
        if (ui.Button(backButton, "VOLTAR A CIDADE", new Color(70, 78, 93), true))
        {
            Back();
            return;
        }

        bool canStart = city.IsUnlocked(_selected);
        var startButton = new Rectangle(990, 630, 270, 56);
        if (ui.Button(startButton, canStart ? "INICIAR BATALHA" : "FASE BLOQUEADA",
                canStart ? Ui.Green : Color.DimGray, canStart, scale: 2))
        {
            var bonuses = city.PrepareBattle(out int chest);
            G.Go(new BattleScreen(G, _selected, bonuses, chest));
        }

        if (ui.Drawing)
        {
            string status = canStart ? "SELECIONE UMA REGIAO DA ILHA" : "VENCA A FASE ANTERIOR PARA DESTRAVAR";
            g.TextCentered(status, new Rectangle(310, 630, 650, 56), 2, canStart ? Color.LightGray : Color.Gray);
        }
    }
}
