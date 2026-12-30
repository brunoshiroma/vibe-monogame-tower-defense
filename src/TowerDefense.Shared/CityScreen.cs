using Microsoft.Xna.Framework;
using TowerDefense.Core;

namespace TowerDefense;

public sealed class CityScreen : Screen
{
    string _toast = "";
    float _toastTtl;
    float _sceneTime;

    public CityScreen(TowerDefenseGame g) : base(g) { }

    public override Color Background => new Color(34, 40, 52);

    public override void Update(float dt)
    {
        G.City.Update(dt);
        _sceneTime += dt;
        if (_toastTtl > 0) _toastTtl -= dt;
    }

    public override void Back() { }

    static void DrawHouse(Gfx g, Rectangle r, Color body)
    {
        int roofH = r.Height * 2 / 5;
        for (int i = 0; i < roofH; i++)
        {
            float t = (i + 1f) / roofH;
            int w = (int)(r.Width * (0.35f + 0.65f * t));
            g.Rect(r.X + (r.Width - w) / 2f, r.Y + i, w, 1, new Color(140, 60, 50));
        }
        g.Rect(r.X + r.Width * 0.12f, r.Y + roofH, r.Width * 0.76f, r.Height - roofH, body);
        g.Rect(r.X + r.Width * 0.42f, r.Y + r.Height * 0.62f, r.Width * 0.18f, r.Height * 0.38f, new Color(60, 40, 30));
    }

    public override void Frame(Ui ui)
    {
        var g = ui.G;
        var city = G.City;
        var stock = city.Stock;

        // Top bar
        if (ui.Drawing)
        {
            g.Rect(0, 0, Gfx.W, 60, Ui.Panel);
            g.Text("CIDADE", 16, 18, 3, Ui.Gold, true);
            for (int i = 0; i < stock.V.Length; i++)
            {
                float x = 150 + i * 95;
                ui.Icon((Res)i, x, 18, 24);
                g.Text(stock.V[i].ToString(), x + 32, 22, 2, Color.White, true);
            }
            g.Text($"CIDADAOS {(int)city.Citizens}/{city.Capacity}", 770, 14, 2, Color.White, true);
            g.Text($"+{city.GoldPerSecond:0.0} OURO/S", 770, 34, 2, Ui.Gold, true);
            g.Text("ESC: SAIR", 1130, 24, 2, Color.Gray);
        }

        // Building cards
        for (int i = 0; i < City.BuildingCount; i++)
        {
            var def = BuildingDef.All[i];
            var type = def.Type;
            var card = new Rectangle(20 + (i % 2) * 372, 76 + (i / 2) * 150, 360, 140);
            int level = city.Level(type);
            if (ui.Drawing)
            {
                g.Rect(card, Ui.PanelLight);
                g.Frame(card, Color.Black * 0.5f);
                var icon = new Rectangle(card.X + 10, card.Y + 10, 56, 56);
                g.Rect(icon, Color.Black * 0.25f);
                DrawHouse(g, icon, Gfx.Hex(def.Color));
                g.TextCentered("NV" + level, new Rectangle(icon.X, icon.Bottom + 2, icon.Width, 18), 2, Ui.Gold, true);
                g.Text(def.Name, card.X + 76, card.Y + 12, 2, Color.White, true);
                var lines = Gfx.Wrap(def.Description, 22);
                for (int l = 0; l < Math.Min(3, lines.Count); l++)
                    g.Text(lines[l], card.X + 76, card.Y + 34 + l * 18, 2, new Color(190, 200, 210));
            }

            var btn = new Rectangle(card.X + 76, card.Bottom - 44, 274, 34);
            if (level >= def.MaxLevel)
                ui.Button(btn, "NIVEL MAXIMO", Color.DimGray, false);
            else if (level >= city.MaxLevelFor(type))
                ui.Button(btn, "PREFEITURA NV" + level, Color.DimGray, false, scale: 2);
            else
            {
                var cost = city.UpgradeCost(type);
                bool can = city.CanUpgrade(type);
                if (ui.Button(btn, "", can ? Ui.Green : new Color(90, 50, 50), true))
                {
                    if (city.Upgrade(type))
                    {
                        SaveStore.Save(city);
                        _toast = def.Name + " EVOLUIDO!";
                        _toastTtl = 2f;
                    }
                    else { _toast = "RECURSOS INSUFICIENTES"; _toastTtl = 2f; }
                }
                if (ui.Drawing) ui.CostCentered(cost, stock, btn, 2);
            }
        }

        if (ui.Drawing) g.Text("CENARIOS", 780, 76, 3, Color.White, true);
        if (ui.Button(new Rectangle(780, 110, 480, 86), "ESCOLHER FASE", new Color(65, 103, 151), true, scale: 3))
        {
            G.Go(new PhaseSelectScreen(G));
            return;
        }

        if (ui.Drawing)
        {
            var phases = BiomeDef.All.Where(b => city.IsUnlocked(b.Id)).ToArray();
            g.Rect(780, 210, 480, 160, Ui.PanelLight);
            g.Frame(new Rectangle(780, 210, 480, 160), Color.Black * 0.5f);
            g.Text($"FASES LIBERADAS {phases.Length}/{BiomeDef.All.Length}", 798, 228, 2, Color.White, true);
            if (phases.Length < BiomeDef.All.Length)
            {
                var next = BiomeDef.All[phases.Length];
                g.Text("PROXIMO CENARIO", 798, 264, 2, new Color(190, 200, 210));
                g.Text(next.Name, 798, 290, 3, Gfx.Hex(next.OreColor), true);
                g.Text("VENCER A FASE ATUAL LIBERA O PROXIMO BIOMA.", 798, 334, 1, Color.LightGray);
            }
            else g.Text("TODOS OS CENARIOS ESTAO LIBERADOS.", 798, 282, 2, Ui.Gold, true);

            for (int i = 0; i < BiomeDef.All.Length; i++)
            {
                var biome = BiomeDef.All[i];
                var swatch = new Rectangle(798 + i * 54, 350, 44, 8);
                g.Rect(swatch, city.IsUnlocked(biome.Id) ? Gfx.Hex(biome.Ground) : Color.Black * 0.4f);
                if (city.Completed[i]) g.Rect(swatch.X, swatch.Y + 9, swatch.Width, 3, new Color(116, 218, 132));
            }
        }

        if (ui.Drawing)
        {
            DrawCityPreview(ui, city);
            if (_toastTtl > 0)
            {
                int w = Gfx.TextWidth(_toast, 3) + 40;
                var tr = new Rectangle((Gfx.W - w) / 2, 668, w, 40);
                g.Rect(tr, Color.Black * 0.8f);
                g.TextCentered(_toast, tr, 3, Ui.Gold);
            }
        }

        void DrawCityPreview(Ui ui, City city)
        {
            var g = ui.G;
            var panel = new Rectangle(780, 608, 480, 102);
            g.Rect(panel, Ui.Panel);
            g.Frame(panel, Color.Black * 0.45f);
            g.Text("VILA", panel.X + 10, panel.Y + 7, 2, Ui.Gold, true);
            ui.Icon(Res.Food, panel.X + 84, panel.Y + 5, 16);
            g.Text($"{city.Stock.Food}  +{city.FoodPerSecond:0.0}/S", panel.X + 104, panel.Y + 8, 2, Color.White);
            g.Text($"ALDEOES {(int)city.Citizens}", panel.X + 260, panel.Y + 8, 2, Color.White);

            int groundY = panel.Y + 70;
            g.Rect(panel.X + 4, panel.Y + 28, panel.Width - 8, 68, new Color(70, 105, 61));
            g.Rect(panel.X + 4, groundY, panel.Width - 8, 22, new Color(154, 126, 87));
            for (int i = 0; i < City.BuildingCount; i++)
            {
                var type = (BuildingType)i;
                if (city.Level(type) <= 0) continue;
                int x = panel.X + 12 + i * 56;
                var def = BuildingDef.Get(type);
                DrawHouse(g, new Rectangle(x, panel.Y + 30, 36, 40), Gfx.Hex(def.Color));
                if (type == BuildingType.Farm)
                {
                    for (int row = 0; row < 3; row++)
                        g.Rect(x + 2, panel.Y + 62 + row * 3, 10, 2, new Color(105, 170, 65));
                }
            }

            uint[] clothes = { 0x42A5F5, 0xEF5350, 0xFFCA28 };
            for (int i = 0; i < clothes.Length; i++)
            {
                float travel = (_sceneTime * (34 + i * 9) + i * 143) % (panel.Width - 28);
                float x = panel.X + 8 + travel;
                float y = groundY + 2 + (i % 2) * 5;
                float step = MathF.Sin(_sceneTime * 8 + i * 2) * 2;
                g.Circle(new Microsoft.Xna.Framework.Vector2(x + 5, y), 4, new Color(255, 224, 178));
                g.Rect(x + 2, y + 4, 6, 9, Gfx.Hex(clothes[i]));
                g.Rect(x + 2, y + 12, 2, 5 + step, Color.Black * 0.8f);
                g.Rect(x + 6, y + 12, 2, 5 - step, Color.Black * 0.8f);
            }
        }
    }
}
