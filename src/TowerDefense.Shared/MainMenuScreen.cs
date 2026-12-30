using Microsoft.Xna.Framework;

namespace TowerDefense;

public sealed class MainMenuScreen : Screen
{
    public MainMenuScreen(TowerDefenseGame g) : base(g) { }

    public override Color Background => new Color(20, 24, 32);

    public override void Frame(Ui ui)
    {
        var g = ui.G;
        var preferences = G.Preferences;

        if (ui.Drawing)
        {
            g.Rect(220, 92, 840, 548, Ui.Panel);
            g.Frame(new Rectangle(220, 92, 840, 548), Ui.Gold, 3);
            g.TextCentered(preferences.Text("title"), new Rectangle(250, 122, 780, 56), 5, Ui.Gold, true);
            g.TextCentered(preferences.Text("options"), new Rectangle(280, 432, 720, 32), 3, Color.White, true);
        }

        var continueButton = new Rectangle(340, 220, 600, 64);
        if (ui.Button(continueButton, preferences.Text("continue"), Ui.Green, G.HasSave, scale: 3))
        {
            G.ContinueGame();
            return;
        }
        if (ui.Drawing)
            g.TextCentered(G.HasSave ? preferences.Text("continue_hint") : preferences.Text("no_save"),
                new Rectangle(340, 286, 600, 24), 2, G.HasSave ? Color.LightGray : Color.Gray);

        if (ui.Button(new Rectangle(340, 326, 600, 64), preferences.Text("new_game"), new Color(70, 90, 140), scale: 3))
        {
            G.StartNewGame();
            return;
        }
        if (ui.Drawing)
            g.TextCentered(preferences.Text("new_game_hint"), new Rectangle(340, 392, 600, 24), 2, Color.LightGray);

        string sound = $"{preferences.Text("sound")}: {preferences.Text(preferences.SoundEnabled ? "enabled" : "disabled")}";
        if (ui.Button(new Rectangle(300, 482, 320, 56), sound, preferences.SoundEnabled ? Ui.Green : Ui.PanelLight, scale: 2))
        {
            preferences.SoundEnabled = !preferences.SoundEnabled;
            G.SavePreferences();
        }

        string vibration = $"{preferences.Text("vibration")}: {preferences.Text(preferences.VibrationEnabled ? "enabled" : "disabled")}";
        if (ui.Button(new Rectangle(660, 482, 320, 56), vibration, preferences.VibrationEnabled ? Ui.Green : Ui.PanelLight, scale: 2))
        {
            preferences.VibrationEnabled = !preferences.VibrationEnabled;
            G.SavePreferences();
        }

        if (ui.Drawing)
            g.TextCentered(preferences.Text("language"), new Rectangle(350, 566, 260, 42), 2, Color.White);

        if (ui.Button(new Rectangle(624, 558, 64, 54), "<", Ui.PanelLight, scale: 3))
        {
            preferences.CycleLanguage(-1);
            G.SavePreferences();
        }
        if (ui.Drawing)
            g.TextCentered(preferences.Language.ToUpperInvariant(), new Rectangle(696, 558, 170, 54), 3, Ui.Gold, true);
        if (ui.Button(new Rectangle(874, 558, 64, 54), ">", Ui.PanelLight, scale: 3))
        {
            preferences.CycleLanguage(1);
            G.SavePreferences();
        }

        if (ui.Button(new Rectangle(948, 558, 100, 54), preferences.Text("about"), Ui.PanelLight, scale: 2))
            G.Go(new AboutScreen(G));

        if (ui.Drawing && preferences.Warning.Length > 0)
            g.TextCentered(preferences.Warning, new Rectangle(250, 612, 780, 20), 1, new Color(255, 130, 110));
    }
}
