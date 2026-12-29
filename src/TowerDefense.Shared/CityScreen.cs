using Microsoft.Xna.Framework;
using TowerDefense.Core;

namespace TowerDefense;

public sealed class CityScreen : Screen
{
    string _toast = "";
    float _toastTtl;

    public CityScreen(TowerDefenseGame g) : base(g) { }

    public override Color Background => new Color(34, 40, 52);

    public override void Update(float dt)
    {
        G.City.Update(dt);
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
                float x = 190 + i * 110;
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

        // Battles
        if (ui.Drawing) g.Text("BATALHAS", 780, 76, 3, Color.White, true);
        for (int i = 0; i < BiomeDef.All.Length; i++)
        {
            var b = BiomeDef.All[i];
            var r = new Rectangle(780, 110 + i * 100, 480, 90);
            bool unlocked = city.IsUnlocked(b.Id);
            if (ui.Button(r, "", unlocked ? Ui.PanelLight : new Color(40, 40, 46), unlocked))
            {
                var bonuses = city.PrepareBattle(out int chest);
                G.Go(new BattleScreen(G, b.Id, bonuses, chest));
                return;
            }
            if (ui.Drawing)
            {
                g.Rect(r.X + 6, r.Y + 6, 28, r.Height - 12, Gfx.Hex(b.Ground));
                g.Rect(r.X + 6, r.Y + 6, 28, 12, Gfx.Hex(b.TreeColor));
                g.Rect(r.X + 6, r.Y + 18, 28, 12, Gfx.Hex(b.RockColor));
                g.Rect(r.X + 6, r.Y + 30, 28, 12, Gfx.Hex(b.OreColor));
                g.Text(b.Name, r.X + 46, r.Y + 10, 3, unlocked ? Color.White : Color.Gray, true);
                if (city.Completed[i]) g.Text("CONCLUIDA", r.Right - 120, r.Y + 12, 2, new Color(120, 230, 120), true);
                if (unlocked)
                {
                    var lines = Gfx.Wrap(b.Description, 34);
                    for (int l = 0; l < Math.Min(2, lines.Count); l++)
                        g.Text(lines[l], r.X + 46, r.Y + 42 + l * 18, 2, new Color(190, 200, 210));
                }
                else g.Text("VENCA " + BiomeDef.All[i - 1].Name + " PARA LIBERAR", r.X + 46, r.Y + 46, 2, Color.Gray);
            }
        }

        if (ui.Drawing)
        {
            g.Text("COFRE DE GUERRA: ", 780, 624, 2, Color.White, true);
            ui.Icon(Res.Gold, 780 + Gfx.TextWidth("COFRE DE GUERRA: ", 2) + 6, 623, 16);
            g.Text($"{city.WarChest()} + 50 OURO", 780 + Gfx.TextWidth("COFRE DE GUERRA: ", 2) + 28, 624, 2, Ui.Gold, true);
            g.Text("CIDADAOS FINANCIAM O OURO DAS FASES.", 780, 650, 2, new Color(170, 180, 190));
            g.Text("COLETE MADEIRA, PEDRA E METAL NAS FASES", 780, 668, 2, new Color(170, 180, 190));
            g.Text("E USE-OS PARA EVOLUIR A CIDADE.", 780, 686, 2, new Color(170, 180, 190));
            if (_toastTtl > 0)
            {
                int w = Gfx.TextWidth(_toast, 3) + 40;
                var tr = new Rectangle((Gfx.W - w) / 2, 668, w, 40);
                g.Rect(tr, Color.Black * 0.8f);
                g.TextCentered(_toast, tr, 3, Ui.Gold);
            }
        }
    }
}
