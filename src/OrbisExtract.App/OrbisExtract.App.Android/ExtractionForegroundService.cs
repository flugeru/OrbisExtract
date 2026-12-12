using Android.App;
using Android.Content;
using Android.OS;

namespace OrbisExtract.App.Android;

/// <summary>
/// Mantém o processo do aplicativo em primeiro plano durante a extração.
/// O trabalho de extração continua no fluxo existente, enquanto este serviço
/// impede que o Android trate o aplicativo como um processo comum em segundo plano.
/// </summary>
[Service(
    Name = "com.flugel.orbisextract.ExtractionForegroundService",
    Exported = false,
    ForegroundServiceType = global::Android.Content.PM.ForegroundService.TypeDataSync)]
public sealed class ExtractionForegroundService : Service
{
    private PowerManager.WakeLock? _wakeLock;

    public override IBinder? OnBind(Intent? intent) => null;

    // Com a tela apagada e o aparelho na bateria, o Android suspende a CPU mesmo com serviço em primeiro plano.
    // Sem este bloqueio a extração só avança quando algo acorda o aparelho.
    private void AcquireWakeLock()
    {
        if (_wakeLock?.IsHeld == true) return;
        var power = (PowerManager?)GetSystemService(PowerService);
        _wakeLock = power?.NewWakeLock(WakeLockFlags.Partial, "OrbisExtract:extraction");
        _wakeLock?.SetReferenceCounted(false);
        _wakeLock?.Acquire(6 * 60 * 60 * 1000L);
    }

    private void ReleaseWakeLock()
    {
        try { if (_wakeLock?.IsHeld == true) _wakeLock.Release(); } catch { }
        _wakeLock = null;
    }

    public override void OnDestroy()
    {
        ReleaseWakeLock();
        base.OnDestroy();
    }

    public override StartCommandResult OnStartCommand(Intent? intent, StartCommandFlags flags, int startId)
    {
        switch (intent?.Action)
        {
            case AndroidNotificationHelper.ActionStart:
                StartForeground(AndroidNotificationHelper.NotificationId,
                    AndroidNotificationHelper.BuildNotification(ApplicationContext ?? this, true));
                AcquireWakeLock();
                break;
            case AndroidNotificationHelper.ActionTogglePause:
                AndroidNotificationHelper.RequestTogglePause();
                break;
            case AndroidNotificationHelper.ActionPause:
                AndroidNotificationHelper.RequestPause();
                break;
            case AndroidNotificationHelper.ActionResume:
                AndroidNotificationHelper.RequestResume();
                break;
            case AndroidNotificationHelper.ActionCancel:
                AndroidNotificationHelper.RequestCancellation();
                break;
            default:
                StopSelf(startId);
                break;
        }
        // A stale notification button must not leave an idle service running.
        if (intent?.Action != AndroidNotificationHelper.ActionStart && !AndroidNotificationHelper.IsActive)
            StopSelf(startId);
        return StartCommandResult.NotSticky;
    }

    public override void OnTimeout(int startId, global::Android.Content.PM.ForegroundService fgsType)
    {
        AndroidNotificationHelper.RequestCancellation();
        ReleaseWakeLock();
        StopSelf(startId);
    }
}
