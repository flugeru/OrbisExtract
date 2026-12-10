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
    public override IBinder? OnBind(Intent? intent) => null;

    public override StartCommandResult OnStartCommand(Intent? intent, StartCommandFlags flags, int startId)
    {
        switch (intent?.Action)
        {
            case AndroidNotificationHelper.ActionStart:
                StartForeground(AndroidNotificationHelper.NotificationId,
                    AndroidNotificationHelper.BuildNotification(ApplicationContext ?? this, true));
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
        StopSelf(startId);
    }
}
