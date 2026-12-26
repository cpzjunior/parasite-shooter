using Android.App;
using Android.Content.PM;
using Android.OS;
using Android.Views;
using Microsoft.Xna.Framework;

namespace ParasiteShooter.Droid;

/// <summary>Entry point on Android: creates the game and shows its view.</summary>
/// <remarks>
/// <c>ConfigurationChanges</c> lists what the game handles by itself; for anything else Android
/// would restart the activity, and the match with it.
/// </remarks>
[Activity(
    Label = "@string/app_name",
    MainLauncher = true,
    Icon = "@drawable/icon",
    Theme = "@android:style/Theme.Black.NoTitleBar.Fullscreen",
    AlwaysRetainTaskState = true,
    LaunchMode = LaunchMode.SingleInstance,
    ScreenOrientation = ScreenOrientation.SensorLandscape,
    ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.SmallestScreenSize
        | ConfigChanges.ScreenLayout | ConfigChanges.Keyboard | ConfigChanges.KeyboardHidden | ConfigChanges.UiMode)]
public class MainActivity : AndroidGameActivity
{
    /// <summary>Starts the game when Android opens the app.</summary>
    /// <param name="savedInstanceState">Unused: the game saves its own progress.</param>
    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);

        var game = new ParasiteGame(new AndroidPlatform());
        SetContentView((View?)game.Services.GetService(typeof(View)));
        game.Run();
    }
}
