using Android.App;

namespace PacMan;

[Activity(Theme = "@style/Maui.SplashTheme",
          MainLauncher = true,
          ConfigurationChanges = Android.Content.PM.ConfigChanges.Orientation |
                                 Android.Content.PM.ConfigChanges.ScreenSize)]
public class MainActivity : MauiAppCompatActivity
{
}
