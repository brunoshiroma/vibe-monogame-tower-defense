using System.ComponentModel;
using System.Diagnostics;
using TowerDefense;

using var game = new TowerDefenseGame(openUrl: OpenUrl);
game.Run();

static bool OpenUrl(string url)
{
    try
    {
        Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        return true;
    }
    catch (Exception ex) when (ex is Win32Exception or InvalidOperationException or PlatformNotSupportedException)
    {
        return false;
    }
}
