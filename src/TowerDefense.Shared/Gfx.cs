using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace TowerDefense;

/// <summary>Tiny 2D drawing toolkit: rectangles, circles, lines and a built-in 5x7 bitmap font (no content pipeline needed).</summary>
public sealed class Gfx
{
    public const int W = 1280, H = 720;

    public SpriteBatch Sb;
    readonly Texture2D _px, _circle, _font;
    static readonly Dictionary<char, string> Map = BuildMap();

    static Dictionary<char, string> BuildMap()
    {
        var d = new Dictionary<char, string>();
        void Add(char c, params string[] rows) => d[c] = string.Concat(rows);
        Add('A', ".###.", "#...#", "#...#", "#####", "#...#", "#...#", "#...#");
        Add('B', "####.", "#...#", "#...#", "####.", "#...#", "#...#", "####.");
        Add('C', ".####", "#....", "#....", "#....", "#....", "#....", ".####");
        Add('D', "####.", "#...#", "#...#", "#...#", "#...#", "#...#", "####.");
        Add('E', "#####", "#....", "#....", "####.", "#....", "#....", "#####");
        Add('F', "#####", "#....", "#....", "####.", "#....", "#....", "#....");
        Add('G', ".####", "#....", "#....", "#.###", "#...#", "#...#", ".###.");
        Add('H', "#...#", "#...#", "#...#", "#####", "#...#", "#...#", "#...#");
        Add('I', ".###.", "..#..", "..#..", "..#..", "..#..", "..#..", ".###.");
        Add('J', "..###", "...#.", "...#.", "...#.", "...#.", "#..#.", ".##..");
        Add('K', "#...#", "#..#.", "#.#..", "##...", "#.#..", "#..#.", "#...#");
        Add('L', "#....", "#....", "#....", "#....", "#....", "#....", "#####");
        Add('M', "#...#", "##.##", "#.#.#", "#.#.#", "#...#", "#...#", "#...#");
        Add('N', "#...#", "##..#", "#.#.#", "#..##", "#...#", "#...#", "#...#");
        Add('O', ".###.", "#...#", "#...#", "#...#", "#...#", "#...#", ".###.");
        Add('P', "####.", "#...#", "#...#", "####.", "#....", "#....", "#....");
        Add('Q', ".###.", "#...#", "#...#", "#...#", "#.#.#", "#..#.", ".##.#");
        Add('R', "####.", "#...#", "#...#", "####.", "#.#..", "#..#.", "#...#");
        Add('S', ".####", "#....", "#....", ".###.", "....#", "....#", "####.");
        Add('T', "#####", "..#..", "..#..", "..#..", "..#..", "..#..", "..#..");
        Add('U', "#...#", "#...#", "#...#", "#...#", "#...#", "#...#", ".###.");
        Add('V', "#...#", "#...#", "#...#", "#...#", "#...#", ".#.#.", "..#..");
        Add('W', "#...#", "#...#", "#...#", "#.#.#", "#.#.#", "##.##", "#...#");
        Add('X', "#...#", "#...#", ".#.#.", "..#..", ".#.#.", "#...#", "#...#");
        Add('Y', "#...#", "#...#", ".#.#.", "..#..", "..#..", "..#..", "..#..");
        Add('Z', "#####", "....#", "...#.", "..#..", ".#...", "#....", "#####");
        Add('0', ".###.", "#...#", "#..##", "#.#.#", "##..#", "#...#", ".###.");
        Add('1', "..#..", ".##..", "..#..", "..#..", "..#..", "..#..", ".###.");
        Add('2', ".###.", "#...#", "....#", "...#.", "..#..", ".#...", "#####");
        Add('3', ".###.", "#...#", "....#", "..##.", "....#", "#...#", ".###.");
        Add('4', "...#.", "..##.", ".#.#.", "#..#.", "#####", "...#.", "...#.");
        Add('5', "#####", "#....", "####.", "....#", "....#", "#...#", ".###.");
        Add('6', ".###.", "#....", "#....", "####.", "#...#", "#...#", ".###.");
        Add('7', "#####", "....#", "...#.", "..#..", ".#...", ".#...", ".#...");
        Add('8', ".###.", "#...#", "#...#", ".###.", "#...#", "#...#", ".###.");
        Add('9', ".###.", "#...#", "#...#", ".####", "....#", "....#", ".###.");
        Add('.', ".....", ".....", ".....", ".....", ".....", ".##..", ".##..");
        Add(',', ".....", ".....", ".....", ".....", "..#..", "..#..", ".#...");
        Add(':', ".....", "..#..", "..#..", ".....", "..#..", "..#..", ".....");
        Add('+', ".....", "..#..", "..#..", "#####", "..#..", "..#..", ".....");
        Add('-', ".....", ".....", ".....", "#####", ".....", ".....", ".....");
        Add('%', "##..#", "##..#", "...#.", "..#..", ".#...", "#..##", "#..##");
        Add('/', "....#", "....#", "...#.", "..#..", ".#...", "#....", "#....");
        Add('!', "..#..", "..#..", "..#..", "..#..", "..#..", ".....", "..#..");
        Add('?', ".###.", "#...#", "....#", "...#.", "..#..", ".....", "..#..");
        Add('(', "...#.", "..#..", ".#...", ".#...", ".#...", "..#..", "...#.");
        Add(')', ".#...", "..#..", "...#.", "...#.", "...#.", "..#..", ".#...");
        Add('<', "...#.", "..#..", ".#...", "#....", ".#...", "..#..", "...#.");
        Add('>', ".#...", "..#..", "...#.", "....#", "...#.", "..#..", ".#...");
        Add('x', ".....", ".....", "#...#", ".#.#.", "..#..", ".#.#.", "#...#");
        Add(' ', ".....", ".....", ".....", ".....", ".....", ".....", ".....");
        return d;
    }

    public Gfx(GraphicsDevice device)
    {
        Sb = new SpriteBatch(device);
        _px = new Texture2D(device, 1, 1);
        _px.SetData(new[] { Color.White });

        const int cs = 128;
        _circle = new Texture2D(device, cs, cs);
        var cd = new Color[cs * cs];
        for (int y = 0; y < cs; y++)
            for (int x = 0; x < cs; x++)
            {
                float dx = x + 0.5f - cs / 2f, dy = y + 0.5f - cs / 2f;
                float d = MathF.Sqrt(dx * dx + dy * dy);
                float a = Math.Clamp(cs / 2f - d, 0f, 1f);
                cd[y * cs + x] = Color.White * a;
            }
        _circle.SetData(cd);

        // Font atlas: each glyph is 5x7, 6px apart.
        var keys = Map.Keys.ToArray();
        _font = new Texture2D(device, keys.Length * 6, 7);
        var fd = new Color[keys.Length * 6 * 7];
        for (int i = 0; i < keys.Length; i++)
        {
            var g = Map[keys[i]];
            for (int y = 0; y < 7; y++)
                for (int x = 0; x < 5; x++)
                    if (g[y * 5 + x] == '#') fd[y * keys.Length * 6 + i * 6 + x] = Color.White;
            _index[keys[i]] = i;
        }
        _font.SetData(fd);
    }

    readonly Dictionary<char, int> _index = new();

    public void Rect(float x, float y, float w, float h, Color c) =>
        Sb.Draw(_px, new Rectangle((int)MathF.Round(x), (int)MathF.Round(y), (int)MathF.Round(w), (int)MathF.Round(h)), c);

    public void Rect(Rectangle r, Color c) => Sb.Draw(_px, r, c);

    public void Frame(Rectangle r, Color c, int t = 2)
    {
        Rect(r.X, r.Y, r.Width, t, c);
        Rect(r.X, r.Bottom - t, r.Width, t, c);
        Rect(r.X, r.Y, t, r.Height, c);
        Rect(r.Right - t, r.Y, t, r.Height, c);
    }

    public void Circle(Vector2 center, float radius, Color c) =>
        Sb.Draw(_circle, new Rectangle((int)(center.X - radius), (int)(center.Y - radius), (int)(radius * 2), (int)(radius * 2)), c);

    public void Ellipse(Vector2 center, float radiusX, float radiusY, Color c) =>
        Sb.Draw(_circle, new Rectangle((int)(center.X - radiusX), (int)(center.Y - radiusY),
            (int)(radiusX * 2), (int)(radiusY * 2)), c);

    public void Ring(Vector2 center, float radius, Color c, float thickness = 2f)
    {
        const int seg = 48;
        for (int i = 0; i < seg; i++)
        {
            float a0 = MathF.Tau * i / seg, a1 = MathF.Tau * (i + 1) / seg;
            Line(center + new Vector2(MathF.Cos(a0), MathF.Sin(a0)) * radius, center + new Vector2(MathF.Cos(a1), MathF.Sin(a1)) * radius, thickness, c);
        }
    }

    public void Line(Vector2 a, Vector2 b, float thickness, Color c)
    {
        var d = b - a;
        float len = d.Length();
        if (len < 0.01f) return;
        Sb.Draw(_px, a, null, c, MathF.Atan2(d.Y, d.X), new Vector2(0, 0.5f), new Vector2(len, thickness), SpriteEffects.None, 0);
    }

    public static string Normalize(string s)
    {
        var sb = new System.Text.StringBuilder(s.Length);
        foreach (char ch in s)
        {
            char c = char.ToUpperInvariant(ch);
            switch (c)
            {
                case 'Á': case 'À': case 'Â': case 'Ã': c = 'A'; break;
                case 'É': case 'Ê': c = 'E'; break;
                case 'Í': c = 'I'; break;
                case 'Ó': case 'Ô': case 'Õ': c = 'O'; break;
                case 'Ú': c = 'U'; break;
                case 'Ç': c = 'C'; break;
            }
            sb.Append(c == 'X' && ch == 'x' ? 'x' : c);
        }
        return sb.ToString();
    }

    public static int TextWidth(string s, int scale) => s.Length * 6 * scale - scale;

    public void Text(string s, float x, float y, int scale, Color c, bool shadow = false)
    {
        s = Normalize(s);
        if (shadow) DrawText(s, x + scale, y + scale, scale, Color.Black * 0.6f);
        DrawText(s, x, y, scale, c);
    }

    public void TextCentered(string s, Rectangle r, int scale, Color c, bool shadow = false)
    {
        int w = TextWidth(s, scale);
        Text(s, r.X + (r.Width - w) / 2f, r.Y + (r.Height - 7 * scale) / 2f, scale, c, shadow);
    }

    void DrawText(string s, float x, float y, int scale, Color c)
    {
        int ix = (int)x, iy = (int)y;
        foreach (char ch in s)
        {
            if (ch != ' ' && _index.TryGetValue(ch, out int i))
                Sb.Draw(_font, new Rectangle(ix, iy, 5 * scale, 7 * scale), new Rectangle(i * 6, 0, 5, 7), c);
            ix += 6 * scale;
        }
    }

    public static List<string> Wrap(string s, int maxChars)
    {
        var lines = new List<string>();
        var cur = "";
        foreach (var w in s.Split(' '))
        {
            if (cur.Length > 0 && cur.Length + 1 + w.Length > maxChars) { lines.Add(cur); cur = w; }
            else cur = cur.Length == 0 ? w : cur + " " + w;
        }
        if (cur.Length > 0) lines.Add(cur);
        return lines;
    }

    public static Color Hex(uint rgb, float alpha = 1f) =>
        new Color((int)((rgb >> 16) & 0xFF), (int)((rgb >> 8) & 0xFF), (int)(rgb & 0xFF)) * alpha;
}
