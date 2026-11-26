namespace SudokuPouet.Services;

public interface IFeedbackService
{
    void Tap();
    void Error();
    void Success();
}

/// <summary>Retour haptique (vibrations courtes), désactivable dans les réglages.</summary>
public sealed class FeedbackService : IFeedbackService
{
    private readonly ISettingsService _settings;

    public FeedbackService(ISettingsService settings) => _settings = settings;

    public void Tap() => Haptic(HapticFeedbackType.Click);
    public void Success() => Haptic(HapticFeedbackType.LongPress);

    public void Error()
    {
        if (!_settings.Haptics) return;
        try
        {
            if (Vibration.Default.IsSupported) Vibration.Default.Vibrate(TimeSpan.FromMilliseconds(90));
        }
        catch (Exception ex)
        {
            AppLog.Warn("Vibration indisponible : " + ex.Message);
        }
    }

    private void Haptic(HapticFeedbackType type)
    {
        if (!_settings.Haptics) return;
        try
        {
            if (HapticFeedback.Default.IsSupported) HapticFeedback.Default.Perform(type);
        }
        catch (Exception ex)
        {
            AppLog.Warn("Retour haptique indisponible : " + ex.Message);
        }
    }
}
