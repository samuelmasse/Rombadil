namespace Rombadil;

/// <summary>Holds transient on-screen status notifications and dismissible error banners.</summary>
[Root]
public class RombadilOsd
{
    private const double InfoDurationSeconds = 2.4;
    private const double WarningDurationSeconds = 3.2;
    private const double ErrorDurationSeconds = 4.5;

    private string toastMessage = string.Empty;
    private RombadilOsdKind toastKind;
    private double toastRemaining;
    private string errorBanner = string.Empty;

    public string ToastMessage => toastMessage;
    public RombadilOsdKind ToastKind => toastKind;
    public bool HasToast => toastRemaining > 0 && toastMessage.Length > 0;
    public string ErrorBanner => errorBanner;
    public bool HasErrorBanner => errorBanner.Length > 0;

    public void ShowInfo(string message) => Show(message, RombadilOsdKind.Info, InfoDurationSeconds);

    public void ShowWarning(string message) => Show(message, RombadilOsdKind.Warning, WarningDurationSeconds);

    public void ShowError(string message) => Show(message, RombadilOsdKind.Error, ErrorDurationSeconds);

    public void SetErrorBanner(string message) => errorBanner = message;

    public void ClearErrorBanner() => errorBanner = string.Empty;

    public void ClearToast()
    {
        toastRemaining = 0;
        toastMessage = string.Empty;
    }

    public void Update(double delta)
    {
        if (toastRemaining <= 0)
            return;

        toastRemaining -= delta;

        if (toastRemaining <= 0)
            ClearToast();
    }

    private void Show(string message, RombadilOsdKind kind, double duration)
    {
        toastMessage = message;
        toastKind = kind;
        toastRemaining = duration;
    }
}
