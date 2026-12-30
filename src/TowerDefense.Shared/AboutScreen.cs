using Microsoft.Xna.Framework;

namespace TowerDefense;

public sealed class AboutScreen : Screen
{
    const string RepositoryUrl = "https://github.com/brunoshiroma/vibe-monogame-tower-defense";

    static readonly (string Label, string Url)[] Licenses =
    {
        ("PROJECT SOURCE - AGPL-3.0", "https://www.gnu.org/licenses/agpl-3.0.html"),
        ("MONOGAME 3.8.4 - MS-PL", "https://licenses.nuget.org/MS-PL"),
        ("OPENAL PACKAGE 1.25.2.2 - BSD-3-CLAUSE", "https://github.com/MonoGame/MonoGame.Library.OpenAL/blob/6f90d0de793acd0451fe1790f1fb8b56967d3d7e/LICENSE"),
#if !ANDROID
        ("SDL 2.32.10.3 - ZLIB", "https://www.libsdl.org/license.php"),
        ("NVORBIS 0.10.4 - MIT", "https://licenses.nuget.org/MIT"),
#endif
    };

    string _message = "";

    public AboutScreen(TowerDefenseGame g) : base(g) { }

    public override Color Background => new Color(20, 24, 32);

    public override void Back() => G.Go(new MainMenuScreen(G));

    public override void Frame(Ui ui)
    {
        var g = ui.G;
        var preferences = G.Preferences;
        var panel = new Rectangle(140, 24, 1000, 672);

        if (ui.Drawing)
        {
            g.Rect(panel, Ui.Panel);
            g.Frame(panel, Ui.Gold, 3);
            g.TextCentered(preferences.Text("about_title"), new Rectangle(180, 44, 920, 48), 4, Ui.Gold, true);
        }

        if (ui.Button(new Rectangle(220, 108, 840, 54), RepositoryUrl, Ui.PanelLight, scale: 2))
            OpenLink(RepositoryUrl, preferences);

        if (ui.Drawing)
        {
            g.TextCentered($"{preferences.Text("version")}: {BuildInfo.Version}",
                new Rectangle(220, 184, 840, 30), 2, Color.White);
            g.TextCentered($"{preferences.Text("built")}: {BuildInfo.BuildDateUtc}",
                new Rectangle(220, 222, 840, 30), 2, Color.LightGray);
            g.TextCentered(preferences.Text("licenses"),
                new Rectangle(220, 276, 840, 30), 2, Ui.Gold, true);
        }

        for (int i = 0; i < Licenses.Length; i++)
        {
            var license = Licenses[i];
            if (ui.Button(new Rectangle(220, 316 + i * 56, 840, 48), license.Label, Ui.PanelLight, scale: 2))
                OpenLink(license.Url, preferences);
        }

        if (ui.Drawing && _message.Length > 0)
            g.TextCentered(_message, new Rectangle(220, 598, 840, 24), 1, new Color(255, 130, 110));

        if (ui.Button(new Rectangle(500, 634, 280, 46), preferences.Text("back"), Ui.Green, scale: 2))
            Back();
    }

    void OpenLink(string url, GamePreferences preferences) =>
        _message = G.OpenUrl(url) ? "" : preferences.Text("open_link_error");
}
