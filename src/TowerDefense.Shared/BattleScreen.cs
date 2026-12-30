using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using TowerDefense.Core;

namespace TowerDefense;

public sealed class BattleScreen : Screen
{
    const int Cell = 40, MapX = 0, MapY = 60;
    static readonly Rectangle MapRect = new(MapX, MapY, GameMap.Width * Cell, GameMap.Height * Cell);

    readonly Battle _b;
    readonly Biome _biome;
    readonly BiomeDef _def;
    TowerType? _build = TowerType.Arrow;
    Tower _sel;
    bool _assigningVillager;
    (int X, int Y)? _pendingPlacement;
    (int X, int Y)? _lastCollectionCell;
    float _speed = 1f;
    string _msg = "TOQUE EM ARVORES/ROCHAS PARA COLETAR. TORRES DESVIAM OS INIMIGOS!";
    float _msgTtl = 6f;
    bool _finished;
    bool _paused;
    bool _ignoreDrag;
    float _time;

    public BattleScreen(TowerDefenseGame g, Biome biome, CityBonuses bonuses, int chest) : base(g)
    {
        _biome = biome;
        _def = BiomeDef.Get(biome);
        _b = new Battle(biome, bonuses, Environment.TickCount & 0xFFFF);
        _b.TowerFired += type => G.Feedback.Queue(type switch
        {
            TowerType.Arrow => BattleSound.Arrow,
            TowerType.Cannon => BattleSound.Cannon,
            TowerType.Frost => BattleSound.Frost,
            _ => throw new InvalidOperationException($"Unexpected attacking tower: {type}"),
        });
        _b.EnemyHit += () => G.Feedback.Queue(BattleSound.Hit);
        _b.EnemyReachedGoal += () => G.Feedback.Queue(BattleSound.Goal);
    }

    public override Color Background => Gfx.Hex(_def.Ground) * 0.6f;

    void Say(string s) { _msg = s; _msgTtl = 3f; }

    public override void Update(float dt)
    {
        if (_paused) return;
        _time += dt;
        if (_msgTtl > 0) _msgTtl -= dt;
        _b.Update(dt * _speed);
        G.Feedback.PlayQueued(G.IsActive);
        if (_sel != null && !_b.Towers.Contains(_sel)) _sel = null;
    }

    public override void Back()
    {
        if (_b.State == BattleState.Playing) SetPaused(!_paused);
        else Leave(false);
    }

    void Leave(bool won)
    {
        if (_finished) return;
        _finished = true;
        G.City.ApplyResult(_biome, won, _b.Stock);
        SaveStore.Save(G.City);
        G.Go(new CityScreen(G));
    }

    static Vector2 Px(Vector2 cell) => new(MapX + cell.X * Cell, MapY + cell.Y * Cell);
    static Vector2 Px(System.Numerics.Vector2 cell) => new(MapX + cell.X * Cell, MapY + cell.Y * Cell);

    static string ErrorText(BuildResult r) => r switch
    {
        BuildResult.Blocks => "NAO PODE BLOQUEAR O CAMINHO!",
        BuildResult.Occupied => "LOCAL OCUPADO",
        BuildResult.NoResources => "RECURSOS INSUFICIENTES",
        BuildResult.Locked => "TORRE BLOQUEADA (CONSTRUA NA CIDADE)",
        _ => "LOCAL INVALIDO",
    };

    public override void Frame(Ui ui)
    {
        var g = ui.G;
        var p = ui.P;
        bool over = _b.State != BattleState.Playing;

        if (_paused && !ui.Drawing)
        {
            DrawPause(ui);
            return;
        }

        if (ui.Drawing) DrawWorld(g, ui, p);

        DrawHud(ui);
        if (!over && (ui.Button(new Rectangle(1050, 8, 220, 44), "PAUSA", new Color(70, 90, 140))
            || !ui.Drawing && G.KeyPressed(Keys.P)))
        {
            SetPaused(true);
            return;
        }
        HandlePanel(ui, over);
        if (!over) HandleMap(ui);
        if (over) DrawResult(ui);
        if (_paused) DrawPause(ui);
    }

    void SetPaused(bool paused)
    {
        _paused = paused;
        _lastCollectionCell = null;
        // A press that resumes the battle must not turn into a collection drag.
        _ignoreDrag = true;
    }

    void DrawPause(Ui ui)
    {
        var g = ui.G;
        var panel = new Rectangle(390, 220, 500, 270);
        if (ui.Drawing)
        {
            g.Rect(0, 0, Gfx.W, Gfx.H, Color.Black * 0.6f);
            g.Rect(panel, Ui.Panel);
            g.Frame(panel, Ui.Gold, 4);
            g.TextCentered("PAUSADO", new Rectangle(panel.X, panel.Y + 24, panel.Width, 40), 5, Ui.Gold, true);
        }
        if (ui.Button(new Rectangle(panel.X + 100, panel.Y + 100, 300, 50), "CONTINUAR", Ui.Green)
            || !ui.Drawing && G.KeyPressed(Keys.P))
            SetPaused(false);
        if (ui.Button(new Rectangle(panel.X + 100, panel.Y + 170, 300, 50), "SAIR DA BATALHA", new Color(150, 60, 50)))
            Leave(false);
    }

    // ---------------- Input ----------------

    void HandleMap(Ui ui)
    {
        var p = ui.P;
        if (!ui.Drawing)
        {
            if (G.KeyPressed(Keys.Space)) StartWave();
            if (G.KeyPressed(Keys.D1)) SelectBuild(TowerType.Wall);
            if (G.KeyPressed(Keys.D2)) SelectBuild(TowerType.Arrow);
            if (G.KeyPressed(Keys.D3)) SelectBuild(TowerType.Cannon);
            if (G.KeyPressed(Keys.D4)) SelectBuild(TowerType.Frost);
        }

        if (!ui.Drawing && p.RightPressed)
        {
            _build = null;
            _sel = null;
            _assigningVillager = false;
            _pendingPlacement = null;
            _lastCollectionCell = null;
        }
        if (_assigningVillager)
        {
            if (!ui.Drawing) TrackCollectionDrag(p);
            return;
        }
        if (!ui.Clicked(MapRect)) return;
        int cx = (int)((p.Pos.X - MapX) / Cell), cy = (int)((p.Pos.Y - MapY) / Cell);
        if (!GameMap.InBounds(cx, cy)) return;

        if (_b.Map.Nodes[cx, cy] != null) { _b.Harvest(cx, cy); return; }
        var t = _b.Map.Towers[cx, cy];
        if (t != null) { _sel = t; _build = null; _pendingPlacement = null; return; }
        if (_build != null)
        {
            if (_pendingPlacement.HasValue && _pendingPlacement.Value.X == cx && _pendingPlacement.Value.Y == cy)
            {
                var result = _b.Build(_build.Value, cx, cy);
                _pendingPlacement = null;
                if (result != BuildResult.Ok) Say(ErrorText(result));
            }
            else
            {
                _pendingPlacement = (cx, cy);
                var result = _b.PreviewBuild(_build.Value, cx, cy, out _);
                Say(result == BuildResult.Ok ? "TOQUE NOVAMENTE NO LOCAL PARA CONSTRUIR" : ErrorText(result));
            }
        }
        else { _sel = null; _pendingPlacement = null; }
    }

    void TrackCollectionDrag(Pointer p)
    {
        if (!p.Down) _ignoreDrag = false;
        if (_ignoreDrag || !p.Down || !MapRect.Contains(p.Pos))
        {
            _lastCollectionCell = null;
            return;
        }

        var cell = ((int)((p.Pos.X - MapX) / Cell), (int)((p.Pos.Y - MapY) / Cell));
        if (!GameMap.InBounds(cell.Item1, cell.Item2)) return;
        if (_lastCollectionCell.HasValue)
        {
            var start = _lastCollectionCell.Value;
            int steps = Math.Max(Math.Abs(cell.Item1 - start.X), Math.Abs(cell.Item2 - start.Y));
            for (int i = 1; i <= steps; i++)
            {
                int x = (int)MathF.Round(start.X + (cell.Item1 - start.X) * (i / (float)steps));
                int y = (int)MathF.Round(start.Y + (cell.Item2 - start.Y) * (i / (float)steps));
                if (_b.QueueCollection(x, y)) Say("RECURSO ADICIONADO A FILA DE COLETA");
            }
        }
        else if (_b.QueueCollection(cell.Item1, cell.Item2))
            Say("RECURSO ADICIONADO A FILA DE COLETA");
        _lastCollectionCell = cell;
    }

    void SelectBuild(TowerType t)
    {
        if (!_b.Bonuses.Unlocked.Contains(t)) { Say(ErrorText(BuildResult.Locked)); return; }
        _build = _build == t ? null : t;
        _pendingPlacement = null;
        _assigningVillager = false;
        _lastCollectionCell = null;
        _sel = null;
    }

    void StartWave()
    {
        if (_b.CanStartWave) _b.StartWave();
    }

    void HandlePanel(Ui ui, bool over)
    {
        var g = ui.G;
        var stock = _b.Stock;
        if (ui.Drawing) g.Rect(1040, 60, 240, 660, Ui.Panel);

        for (int i = 0; i < TowerDef.All.Length; i++)
        {
            var d = TowerDef.All[i];
            var r = new Rectangle(1050, 70 + i * 76, 220, 70);
            bool unlocked = _b.Bonuses.Unlocked.Contains(d.Type);
            if (!over && ui.Button(r, "", unlocked ? Ui.PanelLight : new Color(40, 40, 46), true, _build == d.Type))
                SelectBuild(d.Type);
            if (!ui.Drawing) continue;
            DrawTowerSprite(g, d.Type, new Vector2(r.X + 8, r.Y + 8), 40, 1, 0f, d.Color);
            g.Text($"{i + 1} {d.Name}", r.X + 56, r.Y + 8, 2, unlocked ? Color.White : Color.Gray, true);
            if (unlocked) ui.Cost(d.Cost, stock, r.X + 56, r.Y + 30, 2);
            else g.Text(TowerDef.RequirementText(d.Type), r.X + 56, r.Y + 32, 1, new Color(255, 160, 120));
            if (unlocked && d.Damage > 0) g.Text($"DANO {d.Damage * _b.Bonuses.Damage:0}", r.X + 56, r.Y + 54, 1, new Color(190, 200, 210));
            if (unlocked && d.Damage <= 0) g.Text("BARREIRA BARATA", r.X + 56, r.Y + 54, 1, new Color(190, 200, 210));
        }

        // Selected tower panel
        if (_sel != null)
        {
            var t = _sel;
            var box = new Rectangle(1050, 382, 220, 150);
            if (ui.Drawing)
            {
                g.Rect(box, Ui.PanelLight);
                g.Text($"{t.Def.Name} NV{t.Level}", box.X + 8, box.Y + 8, 2, Ui.Gold, true);
                if (t.Def.Damage > 0)
                {
                    g.Text($"DANO {_b.TowerDamage(t):0}  ALC {_b.TowerRange(t):0.0}", box.X + 8, box.Y + 30, 1, Color.White);
                    g.Text($"CADENCIA {_b.TowerRate(t):0.0}/S", box.X + 8, box.Y + 42, 1, Color.White);
                }
                else g.Text("DESVIA OS INIMIGOS", box.X + 8, box.Y + 30, 1, Color.White);
            }
            if (t.Level < t.Def.MaxLevel)
            {
                var ur = new Rectangle(box.X + 8, box.Y + 58, 204, 38);
                bool can = _b.CanUpgrade(t);
                if (!over && ui.Button(ur, "", can ? Ui.Green : new Color(90, 50, 50), true) && !_b.Upgrade(t)) Say(ErrorText(BuildResult.NoResources));
                if (ui.Drawing) { g.Text("EVOLUIR", ur.X + 4, ur.Y + 2, 1, Color.White); ui.CostCentered(_b.UpgradeCost(t), stock, new Rectangle(ur.X, ur.Y + 6, ur.Width, ur.Height - 6), 2); }
            }
            else if (ui.Drawing) g.Text("NIVEL MAXIMO", box.X + 8, box.Y + 70, 2, Color.Gray);
            var sr = new Rectangle(box.X + 8, box.Y + 104, 204, 38);
            if (!over && ui.Button(sr, "VENDER", new Color(150, 60, 50), true))
            {
                _b.Sell(t);
                _sel = null;
            }
        }

        var hireButton = new Rectangle(1050, 538, 105, 44);
        var queueButton = new Rectangle(1165, 538, 105, 44);
        bool canHire = _b.CanHireVillager;
        if (!over && ui.Button(hireButton, "", canHire ? Ui.Green : new Color(90, 50, 50), true))
        {
            if (_b.HireVillager())
            {
                _assigningVillager = true;
                _lastCollectionCell = null;
                Say("CLIQUE E ARRASTE SOBRE OS RECURSOS PARA ENFILEIRAR");
            }
            else Say("PRECISA DE 3 ESSENCIAS POR ALDEAO");
        }
        if (!over && ui.Button(queueButton, "", _b.Villagers.Count > 0 ? Ui.Green : Color.DimGray, _b.Villagers.Count > 0))
        {
            _assigningVillager = !_assigningVillager;
            _lastCollectionCell = null;
            if (_assigningVillager) Say("CLIQUE E ARRASTE SOBRE OS RECURSOS PARA ENFILEIRAR");
        }
        if (ui.Drawing)
        {
            g.Text("NOVO", hireButton.X + 5, hireButton.Y + 4, 1, Color.White, true);
            ui.Icon(Res.Essence, hireButton.X + 5, hireButton.Y + 23, 14);
            g.Text(Battle.VillagerEssenceCost.ToString(), hireButton.X + 24, hireButton.Y + 25, 1, Color.White, true);
            g.Text($"ALD {_b.Villagers.Count}", queueButton.X + 5, queueButton.Y + 4, 1, Color.White, true);
            g.Text(_assigningVillager ? "ARRASTE" : $"FILA {_b.QueuedCollectionCount}", queueButton.X + 5, queueButton.Y + 25, 1, Color.White, true);
        }

        // Wave / speed / exit
        string waveLabel = _b.Wave >= Battle.TotalWaves ? "ULTIMA ONDA" : _b.Wave == 0 ? "INICIAR ONDA 1" : $"PROXIMA ONDA {_b.Wave + 1}";
        if (!over && ui.Button(new Rectangle(1050, 590, 220, 46), waveLabel, _b.CanStartWave ? Ui.Green : Color.DimGray, _b.CanStartWave))
            StartWave();
        if (!over && ui.Button(new Rectangle(1050, 646, 105, 40), _speed > 1f ? "x2" : "x1", new Color(70, 90, 140), true, scale: 3))
            _speed = _speed > 1f ? 1f : 2f;
        if (!over && ui.Button(new Rectangle(1165, 646, 105, 40), "SAIR", new Color(150, 60, 50), true))
            Leave(false);
        if (ui.Drawing)
            g.Text(_pendingPlacement.HasValue ? "TOQUE DE NOVO: CONSTRUIR" : "ESPACO: ONDA   P: PAUSA", 1050, 694, 1, Color.Gray);
    }

    // ---------------- Rendering ----------------

    void DrawHud(Ui ui)
    {
        if (!ui.Drawing) return;
        var g = ui.G;
        g.Rect(0, 0, Gfx.W, 60, Ui.Panel);
        for (int i = 0; i < (int)Res.Food; i++)
        {
            float x = 16 + i * 96;
            ui.Icon((Res)i, x, 18, 24);
            g.Text(_b.Stock.V[i].ToString(), x + 32, 22, 2, Color.White, true);
        }
        g.Text(_def.Name, 640, 10, 2, Color.White, true);
        g.Text($"ONDA {_b.Wave}/{Battle.TotalWaves}", 640, 34, 2, Ui.Gold, true);
        g.Text($"VIDAS {_b.Lives}", 820, 10, 2, new Color(255, 120, 110), true);
        g.Text($"ABATES {_b.Kills}", 820, 34, 2, Color.White, true);
        if (_msgTtl > 0)
        {
            int w = Gfx.TextWidth(_msg, 2) + 24;
            var r = new Rectangle(MapX + (MapRect.Width - w) / 2, MapRect.Bottom - 36, w, 28);
            g.Rect(r, Color.Black * 0.75f);
            g.TextCentered(_msg, r, 2, Color.White);
        }
    }

    void DrawResult(Ui ui)
    {
        var g = ui.G;
        bool won = _b.State == BattleState.Won;
        var panel = new Rectangle(390, 200, 500, 300);
        if (ui.Drawing)
        {
            g.Rect(0, 0, Gfx.W, Gfx.H, Color.Black * 0.6f);
            g.Rect(panel, Ui.Panel);
            g.Frame(panel, won ? Ui.Gold : new Color(200, 70, 60), 4);
            g.TextCentered(won ? "VITORIA!" : "DERROTA", new Rectangle(panel.X, panel.Y + 16, panel.Width, 40), 5, won ? Ui.Gold : new Color(255, 110, 100), true);
            g.TextCentered($"ONDAS {_b.Wave}/{Battle.TotalWaves}   ABATES {_b.Kills}", new Rectangle(panel.X, panel.Y + 76, panel.Width, 24), 2, Color.White);
            g.TextCentered(won ? "RECURSOS ENVIADOS PARA A CIDADE:" : "METADE DOS RECURSOS SALVOS:", new Rectangle(panel.X, panel.Y + 116, panel.Width, 20), 2, new Color(190, 200, 210));
            float k = won ? 1f : 0.5f;
            var rs = new Resources((int)(_b.Stock.Gold * (won ? 0.5f : 0.25f)), (int)(_b.Stock.Wood * k), (int)(_b.Stock.Stone * k), (int)(_b.Stock.Metal * k), (int)(_b.Stock.Essence * k));
            ui.CostCentered(rs, null, new Rectangle(panel.X, panel.Y + 146, panel.Width, 28), 2);
            if (won && !G.City.Completed[(int)_biome]) g.TextCentered("NOVA FASE LIBERADA!", new Rectangle(panel.X, panel.Y + 186, panel.Width, 20), 2, new Color(120, 230, 120), true);
        }
        if (ui.Button(new Rectangle(panel.X + 100, panel.Bottom - 70, 300, 50), "VOLTAR A CIDADE", Ui.Green, true))
            Leave(won);
    }

    Vector2 Center(int x, int y) => Px(new Vector2(x + 0.5f, y + 0.5f));

    void DrawWorld(Gfx g, Ui ui, Pointer p)
    {
        var ground = Gfx.Hex(_def.Ground);
        var alt = Gfx.Hex(_def.GroundAlt);
        for (int x = 0; x < GameMap.Width; x++)
            for (int y = 0; y < GameMap.Height; y++)
                g.Rect(MapX + x * Cell, MapY + y * Cell, Cell, Cell, (x + y) % 2 == 0 ? ground : alt);

        var m = _b.Map;
        // Flow path preview
        {
            var c = m.Spawn;
            for (int i = 0; i < 200 && c != m.Goal; i++)
            {
                var n = m.NextCell(c.X, c.Y);
                if (n == c) break;
                var a = Center(c.X, c.Y); var bb = Center(n.X, n.Y);
                g.Circle((a + bb) / 2f, 3f, Color.White * 0.35f);
                c = n;
            }
        }

        if (_pendingPlacement is { } placement && _build is { } build)
        {
            var result = _b.PreviewBuild(build, placement.X, placement.Y, out var route);
            var color = result == BuildResult.Ok ? new Color(80, 255, 170) : new Color(255, 80, 80);
            g.Rect(MapX + placement.X * Cell, MapY + placement.Y * Cell, Cell, Cell, color * 0.35f);
            for (int i = 1; i < route.Count; i++)
            {
                var a = Center(route[i - 1].X, route[i - 1].Y);
                var b = Center(route[i].X, route[i].Y);
                g.Line(a, b, 5, color * 0.85f);
                g.Circle(b, 4, color);
            }
        }

        // Spawn & goal
        var sc = Center(m.Spawn.X, m.Spawn.Y);
        g.Circle(sc, 17, new Color(120, 20, 20));
        g.Circle(sc, 11, new Color(230, 60, 50));
        var gc = Center(m.Goal.X, m.Goal.Y);
        g.Circle(gc, 17, new Color(30, 70, 140));
        g.Circle(gc, 11, new Color(255, 213, 79));

        for (int x = 0; x < GameMap.Width; x++)
            for (int y = 0; y < GameMap.Height; y++)
                if (m.Nodes[x, y] != null) DrawNode(g, m.Nodes[x, y]);

        foreach (var villager in _b.Villagers)
        {
            if (villager.Target == null) continue;
            var c = Center(villager.Target.X, villager.Target.Y) + new Vector2(11, -11);
            g.Circle(c, 5, new Color(255, 224, 178));
            g.Rect(c.X - 4, c.Y + 4, 8, 8, new Color(121, 85, 72));
            g.Rect(c.X - 6, c.Y + 11, 5, 3, Color.Black * 0.75f);
            g.Rect(c.X + 1, c.Y + 11, 5, 3, Color.Black * 0.75f);
        }

        int queueIndex = 0;
        foreach (var node in _b.QueuedCollection)
        {
            var c = Center(node.X, node.Y) + new Vector2(-12, -12);
            g.Circle(c, 7, Ui.Panel);
            g.Text((++queueIndex).ToString(), c.X - 3, c.Y - 4, 1, Color.White, true);
        }

        foreach (var t in _b.Towers)
        {
            DrawTowerSprite(g, t.Def.Type, new Vector2(MapX + t.X * Cell + 2, MapY + t.Y * Cell + 2), Cell - 4, t.Level, t.Angle, t.Def.Color);
        }

        if (_sel != null)
        {
            var c = Center(_sel.X, _sel.Y);
            g.Ring(c, _b.TowerRange(_sel) * Cell, Color.White * 0.8f);
            g.Frame(new Rectangle(MapX + _sel.X * Cell, MapY + _sel.Y * Cell, Cell, Cell), Color.White, 2);
        }

        if (_pendingPlacement is { } pending && _build is { } pendingType)
        {
            var d = TowerDef.Get(pendingType);
            var col = _b.CheckBuild(pendingType, pending.X, pending.Y) == BuildResult.Ok
                ? new Color(80, 255, 170) : new Color(255, 80, 80);
            if (d.Range > 0) g.Ring(Center(pending.X, pending.Y), d.Range * _b.Bonuses.Range * Cell, col * 0.8f);
        }

        // Hover / build preview
        if (_pendingPlacement == null && _build != null && !p.IsTouch && MapRect.Contains(p.Pos) && _b.State == BattleState.Playing)
        {
            int cx = (int)((p.Pos.X - MapX) / Cell), cy = (int)((p.Pos.Y - MapY) / Cell);
            if (GameMap.InBounds(cx, cy) && m.Nodes[cx, cy] == null && m.Towers[cx, cy] == null)
            {
                var res = _b.CheckBuild(_build.Value, cx, cy);
                var d = TowerDef.Get(_build.Value);
                var col = res == BuildResult.Ok ? new Color(120, 255, 120) : new Color(255, 90, 80);
                g.Rect(MapX + cx * Cell, MapY + cy * Cell, Cell, Cell, col * 0.35f);
                if (d.Range > 0) g.Ring(Center(cx, cy), d.Range * _b.Bonuses.Range * Cell, col * 0.8f);
            }
        }

        foreach (var e in _b.Enemies)
        {
            var c = Px(e.Pos);
            float r = e.Def.Radius * Cell;
            g.Circle(c + new Vector2(2, 3), r, Color.Black * 0.3f);
            var col = Gfx.Hex(e.Def.Color);
            if (e.SlowTime > 0) col = Color.Lerp(col, new Color(100, 200, 255), 0.6f);
            g.Circle(c, r, col);
            if (e.Def.Type is EnemyType.Boss or EnemyType.ForestTreant or EnemyType.CaveBehemoth
                or EnemyType.TundraYeti or EnemyType.DesertWyrm or EnemyType.CaatingaColossus
                or EnemyType.EvilMage or EnemyType.PossessedExecutioner or EnemyType.MagmaMonster)
                g.Ring(c, r + 4, Ui.Gold, 2);
            g.Circle(c + new Vector2(e.Heading.X, e.Heading.Y) * r * 0.45f, r * 0.35f, Color.White * 0.9f);
            float w = Math.Max(16, r * 2);
            g.Rect(c.X - w / 2, c.Y - r - 7, w, 4, Color.Black * 0.7f);
            g.Rect(c.X - w / 2, c.Y - r - 7, w * Math.Clamp(e.Hp / e.MaxHp, 0, 1), 4, new Color(90, 230, 90));
        }

        foreach (var pr in _b.Projectiles)
            g.Circle(Px(pr.Pos), pr.Splash > 0 ? 5 : 3, Gfx.Hex(pr.Color) * 1f);

        foreach (var t in _b.Texts)
        {
            var c = Px(t.Pos);
            g.Text(t.Text, c.X - 8, c.Y - 6, 2, Gfx.Hex(t.Color) * Math.Min(1f, t.Ttl * 2f), true);
        }
    }

    void DrawNode(Gfx g, ResourceNode n)
    {
        var c = Center(n.X, n.Y);
        float damaged = 1f - n.Hits / 3f;
        switch (n.Kind)
        {
            case NodeKind.Tree:
                g.Rect(c.X - 3, c.Y + 2, 6, 14, new Color(94, 62, 40));
                g.Circle(c + new Vector2(0, -4), 15 - damaged * 3, Gfx.Hex(_def.TreeColor));
                g.Circle(c + new Vector2(-4, -8), 7, Color.Lerp(Gfx.Hex(_def.TreeColor), Color.White, 0.2f));
                break;
            case NodeKind.Rock:
                g.Circle(c + new Vector2(0, 3), 15 - damaged * 3, Gfx.Hex(_def.RockColor));
                g.Circle(c + new Vector2(-4, -1), 7, Color.Lerp(Gfx.Hex(_def.RockColor), Color.White, 0.3f));
                break;
            default:
                g.Circle(c + new Vector2(0, 3), 15 - damaged * 3, Color.Lerp(Gfx.Hex(_def.RockColor), Color.Black, 0.35f));
                var oc = Gfx.Hex(_def.OreColor);
                g.Circle(c + new Vector2(-5, 0), 4, oc);
                g.Circle(c + new Vector2(5, 4), 4, oc);
                g.Circle(c + new Vector2(0, -6), 4, oc);
                break;
        }
    }

    static void DrawTowerSprite(Gfx g, TowerType type, Vector2 pos, float size, int level, float angle, uint color)
    {
        var c = pos + new Vector2(size / 2f);
        var col = Gfx.Hex(color);
        var dark = Color.Lerp(col, Color.Black, 0.4f);
        g.Rect(pos.X, pos.Y, size, size, dark);
        switch (type)
        {
            case TowerType.Wall:
                g.Rect(pos.X + 2, pos.Y + 2, size - 4, size - 4, col);
                g.Rect(pos.X + 2, pos.Y + size / 2f - 1, size - 4, 2, dark);
                g.Rect(pos.X + size / 2f - 1, pos.Y + 2, 2, size / 2f - 2, dark);
                break;
            case TowerType.Arrow:
                g.Rect(pos.X + 3, pos.Y + 3, size - 6, size - 6, col);
                g.Circle(c, size * 0.28f, dark);
                g.Line(c, c + new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * size * 0.45f, 3, Color.White);
                break;
            case TowerType.Cannon:
                g.Rect(pos.X + 3, pos.Y + 3, size - 6, size - 6, col);
                g.Circle(c, size * 0.32f, Color.Black * 0.8f);
                g.Line(c, c + new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * size * 0.5f, 7, Color.Black);
                break;
            default:
                g.Rect(pos.X + 3, pos.Y + 3, size - 6, size - 6, dark);
                var up = new Vector2(0, -size * 0.38f); var rt = new Vector2(size * 0.3f, 0);
                g.Line(c + up, c + rt, 4, col); g.Line(c + rt, c - up, 4, col);
                g.Line(c - up, c - rt, 4, col); g.Line(c - rt, c + up, 4, col);
                g.Circle(c, size * 0.14f, Color.White);
                break;
        }
        for (int i = 0; i < level - 1; i++) g.Circle(new Vector2(pos.X + 6 + i * 8, pos.Y + size - 5), 3, Gfx.Hex(0xFFD54F));
    }
}
