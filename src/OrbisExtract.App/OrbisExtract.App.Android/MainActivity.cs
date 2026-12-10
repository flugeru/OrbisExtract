using Android.App;
using Android.Content.PM;
using Android.Content;
using Android.OS;
using AndroidX.Core.App;
using Avalonia;
using Avalonia.Android;
using OrbisExtract.App.Shared;
using OrbisExtract.App.Updates;

namespace OrbisExtract.App.Android;

[Activity(
    Label = "OrbisExtract",
    Theme = "@style/MyTheme.NoActionBar",
    Icon = "@drawable/icon",
    MainLauncher = true,
    ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.UiMode)]
public class MainActivity : AvaloniaMainActivity
{
    protected override void OnCreate(Bundle? savedInstanceState)
    {
        UpdateChecker.IsPlayInstall = IsInstalledFromPlayStore;
        UpdateChecker.GetInstalledVersion = () => PackageManager?.GetPackageInfo(PackageName ?? "", 0)?.VersionName ?? "1.0.6";
        UpdateChecker.OpenAndroidUrl = url => StartActivity(new Intent(Intent.ActionView, global::Android.Net.Uri.Parse(url)));
        base.OnCreate(savedInstanceState);

        // O helper cria o único canal de notificação (importância baixa, nome traduzido).
        AppNotificationHelper.Initialize();

        // Android 13+ exige consentimento em tempo de execução para exibir notificações
        if (Build.VERSION.SdkInt >= BuildVersionCodes.Tiramisu)
            RequestNotificationPermission();
    }

    private bool IsPlayInstall30(string packageName)
    {
#pragma warning disable CA1416 // Called only when SDK >= 30.
        return PackageManager?.GetInstallSourceInfo(packageName)?.InstallingPackageName == "com.android.vending";
#pragma warning restore CA1416
    }

    private bool IsInstalledFromPlayStore()
    {
        var packageName = PackageName;
        if (string.IsNullOrEmpty(packageName) || PackageManager is null) return false;
        if (Build.VERSION.SdkInt >= BuildVersionCodes.R)
            return IsPlayInstall30(packageName);
#pragma warning disable CA1422 // Only reached on Android 29 or earlier.
        return PackageManager.GetInstallerPackageName(packageName) == "com.android.vending";
#pragma warning restore CA1422
    }

    private void RequestNotificationPermission()
    {
#pragma warning disable CA1416 // Called only when SDK >= 33.
        RequestPermissions(new[] { global::Android.Manifest.Permission.PostNotifications }, 1001);
#pragma warning restore CA1416
    }

}
