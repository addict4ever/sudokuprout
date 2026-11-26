namespace SudokuPouet.Services;

/// <summary>
/// Gestion d'erreurs centralisée : toute action de l'interface passe par <see cref="RunAsync"/>.
/// L'exception est journalisée et un message clair est affiché, au lieu de faire planter l'appli.
/// </summary>
public static class ErrorHandler
{
    public static async Task RunAsync(Page? page, Func<Task> action, string userMessage, string context)
    {
        try
        {
            await action();
        }
        catch (OperationCanceledException)
        {
            // annulation volontaire : rien à signaler
        }
        catch (Exception ex)
        {
            AppLog.Error(ex, context);
            await ShowAsync(page, userMessage, ex);
        }
    }

    public static async Task<T?> RunAsync<T>(Page? page, Func<Task<T>> action, string userMessage, string context)
    {
        try
        {
            return await action();
        }
        catch (OperationCanceledException)
        {
            return default;
        }
        catch (Exception ex)
        {
            AppLog.Error(ex, context);
            await ShowAsync(page, userMessage, ex);
            return default;
        }
    }

    /// <summary>Exécute en tâche de fond sans attendre (sauvegardes…), en journalisant toute erreur.</summary>
    public static void FireAndForget(Func<Task> action, string context)
    {
        _ = Task.Run(async () =>
        {
            try { await action(); }
            catch (Exception ex) { AppLog.Error(ex, context); }
        });
    }

    private static async Task ShowAsync(Page? page, string userMessage, Exception ex)
    {
        try
        {
            page ??= Application.Current?.Windows.FirstOrDefault()?.Page;
            if (page == null) return;
            await MainThread.InvokeOnMainThreadAsync(() =>
                page.DisplayAlert("Oups 😕", $"{userMessage}\n\nDétail : {ex.Message}", "OK"));
        }
        catch (Exception inner)
        {
            AppLog.Error(inner, "Affichage d'une erreur");
        }
    }
}
