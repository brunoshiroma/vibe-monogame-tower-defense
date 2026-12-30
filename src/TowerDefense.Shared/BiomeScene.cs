using Microsoft.Xna.Framework;
using TowerDefense.Core;
using Vector2 = System.Numerics.Vector2;

namespace TowerDefense;

static class BiomeScene
{
    public static void DrawIsland(Gfx g, Rectangle area, City city, Biome selected, float time)
    {
        g.Rect(area, new Color(51, 123, 164));
        for (int i = 0; i < 9; i++)
        {
            int x = area.X + (i * 137 + 32) % area.Width;
            int y = area.Y + 24 + i % 4 * 112;
            if (i % 2 == 0) g.Line(new Vector2(x, y), new Vector2(x + 54, y), 2, new Color(104, 173, 202));
        }

        int cx = area.X + area.Width / 2;
        int cy = area.Y + area.Height / 2;
        int rx = area.Width / 2 - 35;
        int ry = area.Height / 2 - 12;
        DrawEllipse(g, cx, cy + 7, rx, ry, new Color(91, 67, 45));
        DrawEllipse(g, cx, cy, rx - 16, ry - 14, new Color(115, 145, 78));
        DrawEllipse(g, area.X + 72, area.Y + area.Height - 58, 42, 17, new Color(159, 142, 91));
        DrawEllipse(g, area.Right - 79, area.Y + 70, 32, 13, new Color(151, 139, 94));

        var regions = MapRegions(area);
        for (int i = 1; i < regions.Length; i++)
            g.Line(new Vector2(regions[i - 1].Bounds.Center.X, regions[i - 1].Bounds.Center.Y),
                new Vector2(regions[i].Bounds.Center.X, regions[i].Bounds.Center.Y),
                10, new Color(196, 171, 120));

        foreach (var (biomeId, region) in regions)
        {
            var biome = BiomeDef.Get(biomeId);
            DrawMapRegion(g, region, biome, city.IsUnlocked(biome.Id),
                city.Completed[(int)biome.Id], selected == biome.Id, time);
        }
    }

    public static (Biome Biome, Rectangle Bounds)[] MapRegions(Rectangle area)
    {
        var specs = new[]
        {
            (Biome.Forest, 0.17f, 0.30f), (Biome.Cave, 0.36f, 0.16f),
            (Biome.Tundra, 0.60f, 0.16f), (Biome.Desert, 0.82f, 0.36f),
            (Biome.Caatinga, 0.77f, 0.74f), (Biome.Castle, 0.55f, 0.82f),
            (Biome.Dungeon, 0.34f, 0.74f), (Biome.Volcano, 0.15f, 0.58f),
        };
        return specs.Select(spec =>
        {
            int x = area.X + (int)(area.Width * spec.Item2);
            int y = area.Y + (int)(area.Height * spec.Item3);
            return (spec.Item1, new Rectangle(x - 78, y - 58, 156, 116));
        }).ToArray();
    }

    static void DrawMapRegion(Gfx g, Rectangle r, BiomeDef biome, bool unlocked, bool completed, bool selected, float time)
    {
        int cx = r.X + r.Width / 2, cy = r.Y + r.Height / 2;
        var ground = Gfx.Hex(biome.Ground) * (unlocked ? 1f : 0.5f);
        DrawEllipse(g, cx, cy, 79, 58, selected ? new Color(255, 232, 153) : new Color(104, 88, 59));
        DrawEllipse(g, cx, cy - 2, 73, 52, ground);
        DrawEllipse(g, cx, cy + 14, 64, 24, Gfx.Hex(biome.GroundAlt) * (unlocked ? 1f : 0.5f));

        switch (biome.Id)
        {
            case Biome.Forest:
                DrawPine(g, cx - 22, cy + 16, 43, Gfx.Hex(biome.TreeColor));
                DrawPine(g, cx + 23, cy + 16, 35, Gfx.Hex(biome.TreeColor));
                break;
            case Biome.Cave:
                DrawEllipse(g, cx, cy + 5, 27, 24, new Color(29, 27, 33));
                DrawEllipse(g, cx, cy + 10, 15, 17, new Color(83, 75, 80));
                g.Rect(cx - 29, cy + 4, 8, 24, Gfx.Hex(biome.RockColor));
                g.Rect(cx + 21, cy + 4, 8, 24, Gfx.Hex(biome.RockColor));
                break;
            case Biome.Tundra:
                DrawPeak(g, cx - 6, cy - 28, 62, 49, Gfx.Hex(biome.RockColor));
                DrawPeak(g, cx - 6, cy - 28, 29, 23, new Color(237, 248, 252));
                break;
            case Biome.Desert:
                DrawCactus(g, cx, cy + 21, 0.42f, Gfx.Hex(biome.TreeColor));
                DrawPeak(g, cx + 28, cy + 14, 53, 24, Gfx.Hex(biome.RockColor));
                break;
            case Biome.Caatinga:
                DrawCactus(g, cx - 15, cy + 20, 0.53f, Gfx.Hex(biome.TreeColor));
                g.Line(new Vector2(cx + 16, cy + 20), new Vector2(cx + 18, cy - 18), 4, new Color(89, 66, 47));
                g.Line(new Vector2(cx + 18, cy - 6), new Vector2(cx + 32, cy - 21), 3, new Color(89, 66, 47));
                break;
            case Biome.Castle:
                g.Rect(cx - 31, cy - 8, 62, 34, new Color(120, 123, 130));
                g.Rect(cx - 39, cy - 25, 16, 51, new Color(144, 146, 151));
                g.Rect(cx + 23, cy - 25, 16, 51, new Color(144, 146, 151));
                g.Rect(cx - 8, cy + 7, 16, 19, new Color(53, 47, 49));
                break;
            case Biome.Dungeon:
                DrawEllipse(g, cx, cy + 1, 28, 30, new Color(26, 24, 30));
                for (int x = cx - 20; x <= cx + 20; x += 10)
                    g.Rect(x, cy - 21, 3, 43, new Color(143, 132, 117));
                break;
            case Biome.Volcano:
                DrawPeak(g, cx, cy + 20, 68, 51, new Color(57, 42, 44));
                DrawPeak(g, cx, cy - 30, 21, 10, new Color(37, 31, 35));
                g.Line(new Vector2(cx - 23, cy + 14), new Vector2(cx - 7, cy + 19), 4, new Color(255, 87, 36));
                g.Line(new Vector2(cx - 7, cy + 19), new Vector2(cx + 9, cy + 14), 4, new Color(255, 177, 52));
                g.Circle(new Vector2(cx + 34, cy - 17 - MathF.Sin(time * 2) * 2), 3, new Color(255, 143, 49));
                break;
        }

        var label = new Rectangle(r.X + 2, r.Bottom - 26, r.Width - 4, 19);
        g.Rect(label, Color.Black * 0.68f);
        g.TextCentered(biome.Name, label, 1, unlocked ? Color.White : new Color(165, 165, 165), true);
        g.Circle(new Vector2(r.Right - 13, r.Y + 13), 5,
            completed ? new Color(107, 230, 129) : unlocked ? new Color(255, 213, 79) : Color.DimGray);
    }

    public static void Draw(Gfx g, Rectangle area, BiomeDef biome, float time)
    {
        g.Rect(area, Gfx.Hex(biome.Ground));
        switch (biome.Id)
        {
            case Biome.Forest: DrawForest(g, area, time); break;
            case Biome.Cave: DrawCave(g, area); break;
            case Biome.Tundra: DrawTundra(g, area); break;
            case Biome.Desert: DrawDesert(g, area); break;
            case Biome.Caatinga: DrawCaatinga(g, area); break;
            case Biome.Castle: DrawCastle(g, area); break;
            case Biome.Dungeon: DrawDungeon(g, area); break;
            case Biome.Volcano: DrawVolcano(g, area, time); break;
        }
        g.Frame(area, Color.Black * 0.6f, 3);
    }

    static void DrawForest(Gfx g, Rectangle a, float time)
    {
        g.Rect(a.X, a.Y, a.Width, a.Height * 0.72f, new Color(112, 174, 202));
        g.Circle(new Vector2(a.Right - 115, a.Y + 65), 28, new Color(255, 220, 125));
        DrawPeak(g, a.X + a.Width / 2, a.Y + 80, a.Width + 40, a.Height / 2, new Color(73, 123, 86));
        g.Rect(a.X, a.Y + a.Height * 0.62f, a.Width, a.Height * 0.38f, new Color(61, 110, 53));
        for (int i = 0; i < 10; i++)
            DrawPine(g, a.X + 28 + i * (a.Width - 56) / 9, a.Y + 110 + (i % 3) * 24, 50 + (i % 2) * 14, new Color(28, 76, 43));
        g.Rect(a.X, a.Bottom - 42, a.Width, 42, new Color(52, 94, 43));
        g.Rect(a.X + 90, a.Bottom - 30, a.Width - 180, 7, new Color(132, 157, 75));
        g.Circle(new Vector2(a.X + 105 + MathF.Sin(time) * 5, a.Y + 170), 4, new Color(255, 235, 120));
    }

    static void DrawCave(Gfx g, Rectangle a)
    {
        g.Rect(a, new Color(39, 36, 45));
        g.Rect(a.X, a.Y + a.Height * 0.68f, a.Width, a.Height * 0.32f, new Color(68, 61, 67));
        DrawPeak(g, a.X + 70, a.Y + 20, 160, 105, new Color(72, 65, 76));
        DrawPeak(g, a.Right - 85, a.Y + 8, 185, 125, new Color(54, 49, 60));
        for (int i = 0; i < 7; i++)
        {
            int x = a.X + 35 + i * 112;
            int w = 12 + i % 3 * 5;
            DrawPeak(g, x, a.Y + 2, w, 36 + i % 3 * 16, new Color(102, 94, 105));
        }
        g.Circle(new Vector2(a.X + a.Width * 0.52f, a.Y + a.Height * 0.74f), 38, new Color(206, 145, 22) * 0.35f);
        g.Rect(a.X + 85, a.Y + a.Height * 0.72f, a.Width - 170, 8, new Color(142, 113, 62));
        g.Line(new Vector2(a.X + 100, a.Bottom - 24), new Vector2(a.Right - 70, a.Bottom - 24), 4, new Color(168, 130, 69));
    }

    static void DrawTundra(Gfx g, Rectangle a)
    {
        g.Rect(a, new Color(137, 190, 218));
        g.Circle(new Vector2(a.Right - 120, a.Y + 55), 24, new Color(221, 245, 255));
        DrawPeak(g, a.X + 210, a.Y + 76, 330, 190, new Color(115, 163, 187));
        DrawPeak(g, a.X + 210, a.Y + 76, 150, 88, new Color(230, 245, 250));
        DrawPeak(g, a.Right - 165, a.Y + 50, 350, 215, new Color(106, 154, 183));
        DrawPeak(g, a.Right - 165, a.Y + 50, 180, 111, new Color(236, 248, 252));
        g.Rect(a.X, a.Y + a.Height * 0.72f, a.Width, a.Height * 0.28f, new Color(205, 230, 239));
        DrawPeak(g, a.X + 210, (int)(a.Y + a.Height * 0.78f), 430, 42, new Color(235, 247, 250));
        DrawPeak(g, a.Right - 120, (int)(a.Y + a.Height * 0.78f), 360, 48, new Color(242, 250, 252));
        DrawPine(g, a.X + 82, (int)(a.Y + a.Height * 0.62f), 63, new Color(50, 92, 94));
        DrawPine(g, a.Right - 74, (int)(a.Y + a.Height * 0.64f), 55, new Color(61, 102, 107));
        g.Line(new Vector2(a.X + 12, a.Bottom - 38), new Vector2(a.Right - 12, a.Bottom - 38), 2, new Color(173, 211, 224));
    }

    static void DrawDesert(Gfx g, Rectangle a)
    {
        g.Rect(a, new Color(236, 188, 110));
        g.Circle(new Vector2(a.Right - 132, a.Y + 63), 36, new Color(255, 223, 134));
        DrawPeak(g, a.X + a.Width / 2, a.Y + 160, a.Width + 40, 100, new Color(187, 139, 73));
        DrawPeak(g, a.X + a.Width / 2, a.Y + 190, a.Width + 40, 82, new Color(218, 164, 83));
        DrawCactus(g, a.X + 145, a.Y + 170, 1.1f, new Color(75, 111, 58));
        DrawCactus(g, a.Right - 185, a.Y + 196, 0.8f, new Color(89, 119, 62));
        DrawRock(g, a.X + 345, a.Y + 220, 45, new Color(153, 113, 75));
    }

    static void DrawCaatinga(Gfx g, Rectangle a)
    {
        g.Rect(a, new Color(114, 181, 207));
        g.Circle(new Vector2(a.Right - 120, a.Y + 58), 34, new Color(255, 207, 108));
        DrawPeak(g, a.X + a.Width / 2, a.Y + 176, a.Width + 50, 95, new Color(142, 114, 74));
        g.Rect(a.X, a.Y + a.Height * 0.68f, a.Width, a.Height * 0.32f, new Color(181, 145, 91));
        DrawCactus(g, a.X + 155, a.Y + 120, 1.35f, new Color(47, 105, 65));
        DrawCactus(g, a.X + 375, a.Y + 182, 0.82f, new Color(61, 117, 69));
        DrawCactus(g, a.Right - 155, a.Y + 145, 1.08f, new Color(49, 100, 61));
        DrawDryTree(g, a.X + 570, a.Y + 178);
        DrawShrub(g, a.X + 260, a.Y + 240);
        DrawShrub(g, a.Right - 290, a.Y + 230);
        g.Line(new Vector2(a.X + 15, a.Bottom - 25), new Vector2(a.X + 130, a.Bottom - 31), 2, new Color(123, 91, 56));
        g.Line(new Vector2(a.Right - 230, a.Bottom - 22), new Vector2(a.Right - 55, a.Bottom - 35), 2, new Color(123, 91, 56));
    }

    static void DrawCastle(Gfx g, Rectangle a)
    {
        g.Rect(a, new Color(110, 155, 181));
        g.Circle(new Vector2(a.Right - 122, a.Y + 61), 26, new Color(255, 224, 153));
        DrawPeak(g, a.X + a.Width / 2, a.Y + 200, a.Width + 40, 64, new Color(75, 102, 98));
        g.Rect(a.X + 150, a.Y + 88, a.Width - 300, 180, new Color(103, 105, 111));
        g.Rect(a.X + 95, a.Y + 55, 78, 213, new Color(129, 131, 137));
        g.Rect(a.Right - 173, a.Y + 55, 78, 213, new Color(129, 131, 137));
        DrawPeak(g, a.X + 134, a.Y + 20, 90, 43, new Color(87, 67, 69));
        DrawPeak(g, a.Right - 134, a.Y + 20, 90, 43, new Color(87, 67, 69));
        g.Rect(a.X + 183, a.Y + 134, a.Width - 366, 15, new Color(167, 168, 170));
        g.Rect(a.X + a.Width / 2 - 25, a.Y + 197, 50, 71, new Color(47, 42, 48));
        for (int i = 0; i < 6; i++)
            g.Rect(a.X + 190 + i * 75, a.Y + 105, 25, 30, new Color(219, 194, 126));
        g.Rect(a.X, a.Bottom - 26, a.Width, 26, new Color(77, 89, 66));
    }

    static void DrawDungeon(Gfx g, Rectangle a)
    {
        g.Rect(a, new Color(35, 31, 40));
        g.Rect(a.X, a.Y + a.Height * 0.74f, a.Width, a.Height * 0.26f, new Color(67, 59, 66));
        g.Rect(a.X + 70, a.Y + 48, a.Width - 140, 188, new Color(79, 70, 77));
        g.Rect(a.X + 105, a.Y + 83, a.Width - 210, 153, new Color(29, 27, 35));
        DrawPeak(g, a.X + a.Width / 2, a.Y + 31, a.Width - 130, 90, new Color(79, 70, 77));
        for (int i = 0; i < 9; i++)
        {
            int x = a.X + 125 + i * 73;
            g.Rect(x, a.Y + 90, 8, 145, new Color(104, 96, 105));
            g.Rect(x - 5, a.Y + 88, 18, 8, new Color(142, 128, 112));
            g.Rect(x - 5, a.Y + 226, 18, 8, new Color(142, 128, 112));
        }
        for (int i = 0; i < 4; i++)
        {
            int x = a.X + 180 + i * 160;
            g.Line(new Vector2(x, a.Y + 132), new Vector2(x, a.Y + 174), 5, new Color(105, 76, 49));
            g.Circle(new Vector2(x, a.Y + 125), 13 + (i % 2) * 3, new Color(255, 119, 38) * 0.82f);
        }
    }

    static void DrawVolcano(Gfx g, Rectangle a, float time)
    {
        g.Rect(a, new Color(73, 47, 54));
        g.Circle(new Vector2(a.Right - 125, a.Y + 54), 25, new Color(227, 103, 53));
        DrawPeak(g, a.X + a.Width / 2, a.Y + 196, 500, 220, new Color(63, 48, 52));
        DrawPeak(g, a.X + a.Width / 2, a.Y + 193, 145, 57, new Color(36, 31, 37));
        g.Rect(a.X, a.Y + a.Height * 0.79f, a.Width, a.Height * 0.21f, new Color(66, 42, 42));
        g.Line(new Vector2(a.X + 110, a.Bottom - 42), new Vector2(a.X + 230, a.Bottom - 55), 8, new Color(255, 82, 35));
        g.Line(new Vector2(a.X + 230, a.Bottom - 55), new Vector2(a.X + 355, a.Bottom - 44), 8, new Color(255, 151, 43));
        g.Line(new Vector2(a.Right - 115, a.Bottom - 52), new Vector2(a.Right - 260, a.Bottom - 40), 7, new Color(244, 77, 31));
        for (int i = 0; i < 12; i++)
        {
            float x = a.X + 90 + (i * 67) % (a.Width - 180);
            float y = a.Y + 35 + (i * 41 + (int)(time * 18)) % 135;
            g.Circle(new Vector2(x, y), 2 + i % 3, new Color(255, 139, 48) * 0.8f);
        }
    }

    static void DrawPeak(Gfx g, int centerX, int topY, int width, int height, Color color)
    {
        for (int row = 0; row < height; row++)
        {
            int rowWidth = Math.Max(1, width * row / height);
            g.Rect(centerX - rowWidth / 2, topY + row, rowWidth, 1, color);
        }
    }

    static void DrawEllipse(Gfx g, int centerX, int centerY, int radiusX, int radiusY, Color color)
        => g.Ellipse(new Vector2(centerX, centerY), radiusX, radiusY, color);

    static void DrawPine(Gfx g, int x, int baseY, int height, Color color)
    {
        g.Rect(x - 4, baseY - height / 3, 8, height / 3, new Color(88, 67, 48));
        DrawPeak(g, x, baseY - height / 2, height * 3 / 4, height / 2, color);
        DrawPeak(g, x, baseY - height * 3 / 4, height * 2 / 3, height / 2, color);
        DrawPeak(g, x, baseY - height, height / 2, height / 2, color);
    }

    static void DrawCactus(Gfx g, int x, int baseY, float scale, Color color)
    {
        int stem = (int)(72 * scale), thick = (int)(13 * scale);
        g.Rect(x - thick / 2, baseY - stem, thick, stem, color);
        g.Rect(x - (int)(29 * scale), baseY - (int)(48 * scale), thick, (int)(28 * scale), color);
        g.Rect(x - (int)(29 * scale), baseY - (int)(48 * scale), (int)(19 * scale), thick, color);
        g.Rect(x + (int)(17 * scale), baseY - (int)(60 * scale), thick, (int)(29 * scale), color);
        g.Rect(x + (int)(5 * scale), baseY - (int)(60 * scale), (int)(20 * scale), thick, color);
    }

    static void DrawDryTree(Gfx g, int x, int baseY)
    {
        g.Line(new Vector2(x, baseY), new Vector2(x + 3, baseY - 94), 9, new Color(91, 68, 48));
        g.Line(new Vector2(x + 2, baseY - 54), new Vector2(x - 31, baseY - 82), 6, new Color(91, 68, 48));
        g.Line(new Vector2(x + 2, baseY - 70), new Vector2(x + 34, baseY - 102), 6, new Color(91, 68, 48));
        g.Line(new Vector2(x - 31, baseY - 82), new Vector2(x - 38, baseY - 98), 4, new Color(91, 68, 48));
        g.Line(new Vector2(x + 34, baseY - 102), new Vector2(x + 42, baseY - 116), 4, new Color(91, 68, 48));
    }

    static void DrawShrub(Gfx g, int x, int y)
    {
        g.Circle(new Vector2(x, y), 12, new Color(107, 111, 53));
        g.Circle(new Vector2(x + 13, y + 3), 9, new Color(125, 117, 55));
        g.Circle(new Vector2(x - 11, y + 5), 8, new Color(92, 107, 54));
    }

    static void DrawRock(Gfx g, int x, int y, int size, Color color)
    {
        g.Circle(new Vector2(x, y), size / 2, color);
        g.Rect(x - size / 2, y, size, size / 3, color);
    }
}
