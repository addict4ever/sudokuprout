using Android.App;
using Android.Content.PM;
using Android.OS;
using AndroidX.Core.View;

namespace SudokuPouet;

[Activity(Theme = "@style/Maui.SplashTheme",
    MainLauncher = true,
    ScreenOrientation = ScreenOrientation.Portrait,
    ConfigurationChanges = ConfigChanges.ScreenSize
                          | ConfigChanges.Orientation
                          | ConfigChanges.UiMode
                          | ConfigChanges.ScreenLayout
                          | ConfigChanges.SmallestScreenSize
                          | ConfigChanges.Density)]
public class MainActivity : MauiAppCompatActivity
{
    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
        SetFullScreen();
    }

    public override void OnWindowFocusChanged(bool hasFocus)
    {
        base.OnWindowFocusChanged(hasFocus);
        if (hasFocus) SetFullScreen(); // ré-applique le plein écran après une boîte de dialogue
    }

    private void SetFullScreen()
    {
        try
        {
            if (Window == null) return;
            var controller = WindowCompat.GetInsetsController(Window, Window.DecorView);
            if (controller == null) return;
            controller.Hide(WindowInsetsCompat.Type.StatusBars() | WindowInsetsCompat.Type.NavigationBars());
            controller.SystemBarsBehavior = WindowInsetsControllerCompat.BehaviorShowTransientBarsBySwipe;
        }
        catch (Exception ex)
        {
            SudokuPouet.Services.AppLog.Warn("Plein écran indisponible : " + ex.Message);
        }
    }

    // Pause / reprise : gérées par Window.Stopped / Window.Resumed (App.xaml.cs → AppEvents),
    // l'ancien MessagingCenter étant obsolète.
}
