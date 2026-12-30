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
    Theme = "@android:style/Theme.Material.NoActionBar",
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
        _game = new TowerDefenseGame(Vibrate, OpenUrl);
        SetContentView((View)_game.Services.GetService(typeof(View)));
        HideSystemBars();
        _game.Run();
    }

    public override void OnWindowFocusChanged(bool hasFocus)
    {
        base.OnWindowFocusChanged(hasFocus);
        if (hasFocus) HideSystemBars();
    }

    void HideSystemBars()
    {
        if (OperatingSystem.IsAndroidVersionAtLeast(30))
        {
            var controller = Window.InsetsController;
            if (controller != null)
            {
                controller.SystemBarsBehavior = (int)WindowInsetsControllerBehavior.ShowTransientBarsBySwipe;
                controller.Hide(WindowInsets.Type.SystemBars());
            }
        }
        else
        {
#pragma warning disable CS0618
            Window.DecorView.SystemUiVisibility = (StatusBarVisibility)(
                SystemUiFlags.Fullscreen | SystemUiFlags.HideNavigation | SystemUiFlags.ImmersiveSticky
                | SystemUiFlags.LayoutFullscreen | SystemUiFlags.LayoutHideNavigation | SystemUiFlags.LayoutStable);
#pragma warning restore CS0618
        }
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

    bool OpenUrl(string url)
    {
        try
        {
            StartActivity(new Intent(Intent.ActionView, global::Android.Net.Uri.Parse(url)));
            return true;
        }
        catch (ActivityNotFoundException)
        {
            return false;
        }
    }
}
