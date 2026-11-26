using System.Diagnostics;
using System.Text;

namespace SudokuPouet.Services;

/// <summary>
/// Journal léger : écrit dans la console de débogage ET dans un fichier (partageable depuis les Réglages).
/// Le fichier est limité à ~256 Ko pour ne jamais grossir indéfiniment.
/// </summary>
public static class AppLog
{
    private const long MaxBytes = 256 * 1024;
    private static readonly object Gate = new();

    public static string FilePath => Path.Combine(FileSystem.AppDataDirectory, "sudokupouet.log");

    public static void Info(string message) => Write("INFO", message);
    public static void Warn(string message) => Write("WARN", message);

    public static void Error(Exception ex, string context)
    {
        var sb = new StringBuilder();
        sb.Append(context).Append(" → ").Append(ex.GetType().Name).Append(": ").Append(ex.Message);
        if (ex.InnerException != null) sb.Append(" | inner: ").Append(ex.InnerException.Message);
        sb.AppendLine().Append(ex.StackTrace);
        Write("ERROR", sb.ToString());
    }

    private static void Write(string level, string message)
    {
        var line = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} [{level}] {message}";
        Debug.WriteLine(line);
        try
        {
            lock (Gate)
            {
                var file = new FileInfo(FilePath);
                if (file.Exists && file.Length > MaxBytes)
                {
                    var old = FilePath + ".old";
                    if (File.Exists(old)) File.Delete(old);
                    File.Move(FilePath, old);
                }
                File.AppendAllText(FilePath, line + Environment.NewLine);
            }
        }
        catch
        {
            // Le journal ne doit JAMAIS faire planter l'application.
        }
    }

    public static string ReadAll()
    {
        try
        {
            lock (Gate) return File.Exists(FilePath) ? File.ReadAllText(FilePath) : "";
        }
        catch (Exception ex)
        {
            return $"Lecture du journal impossible : {ex.Message}";
        }
    }

    public static void Clear()
    {
        try { lock (Gate) if (File.Exists(FilePath)) File.Delete(FilePath); }
        catch { /* ignoré */ }
    }
}
