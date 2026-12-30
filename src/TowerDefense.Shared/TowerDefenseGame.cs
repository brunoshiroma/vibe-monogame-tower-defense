using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Microsoft.Xna.Framework.Input.Touch;
using TowerDefense.Core;

namespace TowerDefense;

public abstract class Screen
{
    protected readonly TowerDefenseGame G;
    protected Screen(TowerDefenseGame g) { G = g; }
    public virtual void Update(float dt) { }
    public abstract void Frame(Ui ui);
    public virtual void Back() { }
    public virtual Color Background => new Color(20, 24, 32);
}

public class TowerDefenseGame : Game
{
    readonly GraphicsDeviceManager _gdm;
    Gfx _gfx;
    readonly Ui _ui = new();
    readonly Pointer _ptr = new();
    Screen _screen, _next;
    KeyboardState _kb, _prevKb;
    bool _prevPadBack;
    float _scale = 1f;
    Vector2 _offset;
    float _saveTimer;
    string _preferencesPath;
    readonly Action<int, int> _vibrate;
    readonly Func<string, bool> _openUrl;

    public City City;
    public GamePreferences Preferences { get; private set; } = new();
    public BattleFeedback Feedback { get; private set; }
    public bool HasSave { get; private set; }
    public bool KeyPressed(Keys k) => _kb.IsKeyDown(k) && _prevKb.IsKeyUp(k);

    public TowerDefenseGame(Action<int, int> vibrate = null, Func<string, bool> openUrl = null)
    {
        _vibrate = vibrate;
        _openUrl = openUrl;
        _gdm = new GraphicsDeviceManager(this)
        {
            PreferredBackBufferWidth = Gfx.W,
            PreferredBackBufferHeight = Gfx.H,
            SupportedOrientations = DisplayOrientation.LandscapeLeft | DisplayOrientation.LandscapeRight,
        };
        IsMouseVisible = true;
        Window.AllowUserResizing = true;
        Window.Title = "Tower Defense - Reino das Barreiras";
        Exiting += (_, _) => { if (HasSave) SaveStore.Save(City); };
    }

    public void Go(Screen s) => _next = s;

    protected override void Initialize()
    {
        TouchPanel.EnabledGestures = GestureType.None;
        base.Initialize();
    }

    protected override void LoadContent()
    {
        _gfx = new Gfx(GraphicsDevice);
        _ui.G = _gfx;
        _ui.P = _ptr;
        try
        {
            string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "TowerDefense");
            Directory.CreateDirectory(dir);
            SaveStore.Path = Path.Combine(dir, "save.json");
            _preferencesPath = Path.Combine(dir, "settings.json");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            SaveStore.Path = null;
            _preferencesPath = null;
        }
        Preferences = GamePreferences.Load(_preferencesPath);
        Feedback = new BattleFeedback(Preferences, _vibrate);
        HasSave = SaveStore.Path != null && File.Exists(SaveStore.Path);
        City = SaveStore.Load();
        _screen = new MainMenuScreen(this);
    }

    public void SavePreferences() => Preferences.Save(_preferencesPath);

    public bool OpenUrl(string url) => _openUrl?.Invoke(url) ?? false;

    public void StartNewGame()
    {
        City = new City();
        SaveStore.Save(City);
        HasSave = SaveStore.Path != null && File.Exists(SaveStore.Path);
        Go(new CityScreen(this));
    }

    public void ContinueGame() => Go(new CityScreen(this));

    Vector2 ToVirtual(Vector2 p) => (p - _offset) / _scale;

    void UpdateView()
    {
        var vp = GraphicsDevice.Viewport;
        _scale = Math.Min(vp.Width / (float)Gfx.W, vp.Height / (float)Gfx.H);
        _offset = new Vector2((vp.Width - Gfx.W * _scale) / 2f, (vp.Height - Gfx.H * _scale) / 2f);
    }

    protected override void Update(GameTime gameTime)
    {
        float dt = Math.Min((float)gameTime.ElapsedGameTime.TotalSeconds, 0.05f);
        Feedback.Update(dt, IsActive);
        if (_next != null) { _screen = _next; _next = null; }

        _prevKb = _kb;
        _kb = Keyboard.GetState();
        UpdateView();
        _ptr.Update(ToVirtual);

        bool padBack = GamePad.GetState(PlayerIndex.One).Buttons.Back == ButtonState.Pressed;
        if (KeyPressed(Keys.Escape) || padBack && !_prevPadBack)
            _screen.Back();
        _prevPadBack = padBack;

        _ui.Drawing = false;
        _ui.Consumed = false;
        _screen.Update(dt);
        _screen.Frame(_ui);

        _saveTimer += dt;
        if (HasSave && _saveTimer > 10f) { _saveTimer = 0; SaveStore.Save(City); }
        base.Update(gameTime);
    }

    protected override void UnloadContent()
    {
        Feedback?.Dispose();
        base.UnloadContent();
    }

    protected override void Draw(GameTime gameTime)
    {
        GraphicsDevice.Clear(Color.Black);
        var m = Matrix.CreateScale(_scale, _scale, 1f) * Matrix.CreateTranslation(_offset.X, _offset.Y, 0f);
        _gfx.Sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp, null, null, null, m);
        _gfx.Rect(0, 0, Gfx.W, Gfx.H, _screen.Background);
        _ui.Drawing = true;
        _screen.Frame(_ui);
        _gfx.Sb.End();
        base.Draw(gameTime);
    }
}
