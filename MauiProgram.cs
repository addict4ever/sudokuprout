using Microsoft.Extensions.Logging;
using SudokuPouet.Services;

namespace SudokuPouet;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        RegisterGlobalExceptionHandlers();

        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
            });

        // --- Services (injection de dépendances) : chaque brique est remplaçable via son interface
        builder.Services.AddSingleton<AppDatabase>();
        builder.Services.AddSingleton<ISettingsService, SettingsService>();
        builder.Services.AddSingleton<IThemeService, ThemeService>();
        builder.Services.AddSingleton<IGameRepository, GameRepository>();
        builder.Services.AddSingleton<IStatsService, StatsService>();
        builder.Services.AddSingleton<IAchievementService, AchievementService>();
        builder.Services.AddSingleton<IFeedbackService, FeedbackService>();

#if DEBUG
        builder.Logging.AddDebug();
#endif

        var app = builder.Build();
        ServiceHelper.Initialize(app.Services);
        AppLog.Info("Application démarrée");
        return app;
    }

    private static void RegisterGlobalExceptionHandlers()
    {
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
        {
            if (e.ExceptionObject is Exception ex) AppLog.Error(ex, "Exception non gérée");
        };
        TaskScheduler.UnobservedTaskException += (_, e) =>
        {
            AppLog.Error(e.Exception, "Tâche non observée");
            e.SetObserved();
        };
    }
}
