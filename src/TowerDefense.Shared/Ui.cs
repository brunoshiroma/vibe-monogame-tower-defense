using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Microsoft.Xna.Framework.Input.Touch;
using TowerDefense.Core;

namespace TowerDefense;

/// <summary>Unified mouse + touch pointer in virtual (1280x720) coordinates.</summary>
public sealed class Pointer
{
    public Vector2 Pos;
    public bool Down, Pressed, RightPressed, IsTouch;
    MouseState _prev;

    public void Update(Func<Vector2, Vector2> toVirtual)
    {
        var ms = Mouse.GetState();
        Pressed = false; RightPressed = false;
        var touches = TouchPanel.GetState();
        if (touches.Count > 0)
        {
            var t = touches[0];
            IsTouch = true;
            Pos = toVirtual(t.Position);
            Pressed = t.State == TouchLocationState.Pressed;
            Down = t.State == TouchLocationState.Pressed || t.State == TouchLocationState.Moved;
        }
        else
        {
            IsTouch = false;
            Pos = toVirtual(new Vector2(ms.X, ms.Y));
            Down = ms.LeftButton == ButtonState.Pressed;
            Pressed = Down && _prev.LeftButton == ButtonState.Released;
            RightPressed = ms.RightButton == ButtonState.Pressed && _prev.RightButton == ButtonState.Released;
        }
        _prev = ms;
    }
}

/// <summary>
/// Immediate-mode UI. Each screen's Frame() runs twice per tick: once with Drawing=false
/// (returns clicks) and once with Drawing=true (renders), so layout lives in a single place.
/// </summary>
public sealed class Ui
{
    public Gfx G;
    public Pointer P;
    public bool Drawing;
    public bool Consumed;

    public static readonly Color Panel = new Color(30, 34, 44);
    public static readonly Color PanelLight = new Color(48, 54, 68);
    public static readonly Color Green = new Color(46, 125, 50);
    public static readonly Color Gold = Gfx.Hex(0xFFD54F);

    public static readonly uint[] ResColors = { 0xFFD54F, 0x8D6E43, 0xB0B0B0, 0x81D4FA, 0xCE93D8, 0x8BC34A };
    public static readonly string[] ResNames = { "OURO", "MADEIRA", "PEDRA", "METAL", "ESSENCIA", "COMIDA" };

    public bool Clicked(Rectangle r) => !Drawing && !Consumed && P.Pressed && r.Contains(P.Pos);

    public bool Button(Rectangle r, string label, Color color, bool enabled = true, bool selected = false, int scale = 2)
    {
        if (Drawing)
        {
            bool hover = enabled && !P.IsTouch && r.Contains(P.Pos);
            var c = enabled ? color : color * 0.45f;
            if (hover) c = Color.Lerp(c, Color.White, 0.15f);
            G.Rect(r, c);
            G.Frame(r, selected ? Color.White : Color.Black * 0.5f, selected ? 3 : 2);
            if (label.Length > 0) G.TextCentered(label, r, scale, enabled ? Color.White : Color.Gray, true);
            return false;
        }
        if (!enabled || !Clicked(r)) return false;
        Consumed = true;
        return true;
    }

    public void Icon(Res res, float x, float y, int size)
    {
        var c = Gfx.Hex(ResColors[(int)res]);
        switch (res)
        {
            case Res.Gold:
                G.Circle(new Vector2(x + size / 2f, y + size / 2f), size / 2f, c);
                G.Circle(new Vector2(x + size / 2f, y + size / 2f), size / 3f, Color.Lerp(c, Color.White, 0.4f));
                break;
            case Res.Wood:
                G.Rect(x, y + size * 0.15f, size, size * 0.7f, c);
                G.Rect(x, y + size * 0.15f, size, size * 0.18f, Color.Lerp(c, Color.Black, 0.3f));
                G.Rect(x, y + size * 0.67f, size, size * 0.18f, Color.Lerp(c, Color.Black, 0.3f));
                break;
            case Res.Stone:
                G.Circle(new Vector2(x + size / 2f, y + size / 2f), size / 2f, c);
                G.Circle(new Vector2(x + size * 0.4f, y + size * 0.4f), size / 5f, Color.Lerp(c, Color.White, 0.4f));
                break;
            case Res.Essence:
                G.Line(new Vector2(x + size / 2f, y), new Vector2(x + size, y + size / 2f), size / 4f, c);
                G.Line(new Vector2(x + size, y + size / 2f), new Vector2(x + size / 2f, y + size), size / 4f, c);
                G.Line(new Vector2(x + size / 2f, y + size), new Vector2(x, y + size / 2f), size / 4f, c);
                G.Line(new Vector2(x, y + size / 2f), new Vector2(x + size / 2f, y), size / 4f, c);
                G.Circle(new Vector2(x + size / 2f, y + size / 2f), size / 4f, Color.Lerp(c, Color.White, 0.4f));
                break;
            case Res.Food:
                G.Line(new Vector2(x + size / 2f, y + size), new Vector2(x + size / 2f, y), size / 4f, c);
                G.Line(new Vector2(x + size / 2f, y + size * 0.65f), new Vector2(x + size * 0.18f, y + size * 0.35f), size / 4f, c);
                G.Line(new Vector2(x + size / 2f, y + size * 0.45f), new Vector2(x + size * 0.82f, y + size * 0.15f), size / 4f, c);
                break;
            default:
                G.Rect(x + size * 0.1f, y + size * 0.1f, size * 0.8f, size * 0.8f, c);
                G.Rect(x + size * 0.1f, y + size * 0.1f, size * 0.8f, size * 0.2f, Color.Lerp(c, Color.White, 0.5f));
                break;
        }
    }

    public static int CostWidth(Resources cost, int scale)
    {
        int w = 0;
        for (int i = 0; i < cost.V.Length; i++)
            if (cost.V[i] > 0) w += 7 * scale + 2 + Gfx.TextWidth(cost.V[i].ToString(), scale) + 8;
        return w > 0 ? w - 8 : 0;
    }

    /// <summary>Draws "[icon]n" entries; amounts the player cannot afford are red.</summary>
    public void Cost(Resources cost, Resources have, float x, float y, int scale)
    {
        for (int i = 0; i < cost.V.Length; i++)
        {
            if (cost.V[i] <= 0) continue;
            Icon((Res)i, x, y, 7 * scale);
            x += 7 * scale + 2;
            string s = cost.V[i].ToString();
            bool ok = have == null || have.V[i] >= cost.V[i];
            G.Text(s, x, y, scale, ok ? Color.White : new Color(255, 110, 100), true);
            x += Gfx.TextWidth(s, scale) + 8;
        }
    }

    public void CostCentered(Resources cost, Resources have, Rectangle r, int scale)
    {
        int w = CostWidth(cost, scale);
        Cost(cost, have, r.X + (r.Width - w) / 2f, r.Y + (r.Height - 7 * scale) / 2f, scale);
    }
}
