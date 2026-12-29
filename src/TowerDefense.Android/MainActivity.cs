using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.OS;
using Android.Views;
using Microsoft.Xna.Framework;

[assembly: UsesPermission(Android.Manifest.Permission.Vibrate)]

namespace TowerDefense.Android;

[Activity(
    Label = "Tower Defense",
    MainLauncher = true,
    AlwaysRetainTaskState = true,
    LaunchMode = LaunchMode.SingleInstance,
    ScreenOrientation = ScreenOrientation.SensorLandscape,
    ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.Keyboard | ConfigChanges.KeyboardHidden | ConfigChanges.ScreenSize)]
public class MainActivity : AndroidGameActivity
{
    TowerDefenseGame _game;

    protected override void OnCreate(Bundle bundle)
    {
        base.OnCreate(bundle);
        _game = new TowerDefenseGame(Vibrate);
        SetContentView((View)_game.Services.GetService(typeof(View)));
        _game.Run();
    }

    void Vibrate(int duration, int amplitude)
    {
        Vibrator vibrator;
        if (OperatingSystem.IsAndroidVersionAtLeast(31))
            vibrator = ((VibratorManager)GetSystemService(Context.VibratorManagerService))?.DefaultVibrator;
        else
            vibrator = (Vibrator)GetSystemService(Context.VibratorService);
        if (vibrator == null || !vibrator.HasVibrator) return;
        if (OperatingSystem.IsAndroidVersionAtLeast(26))
            vibrator.Vibrate(VibrationEffect.CreateOneShot(duration, amplitude));
        else
            vibrator.Vibrate(duration);
    }
}
