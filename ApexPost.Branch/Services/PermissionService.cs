namespace ApexPost.Branch.Services;

public sealed class PermissionService : IPermissionService
{
    public Task<PermissionResult> RequestAsync(AppPermission permission) => permission switch
    {
        AppPermission.Camera => RequestAsync<Permissions.Camera>(),
        AppPermission.Location => RequestAsync<Permissions.LocationWhenInUse>(),
        _ => throw new ArgumentOutOfRangeException(nameof(permission)),
    };

    public async Task<bool> EnsureAsync(AppPermission permission)
    {
        var result = await RequestAsync(permission);
        if (result == PermissionResult.Granted) return true;

        var (name, use) = permission == AppPermission.Camera
            ? ("Camera", "to scan codes and photograph parcels")
            : ("Location", "to record where a parcel was taken in and to find the nearest branch");
        var next = result == PermissionResult.DeniedPermanently
            ? "It can now only be turned on in Settings."
            : "You can allow it next time, or turn it on in Settings.";

        if (await Nav.ConfirmAsync($"{name} access is off", $"ApexPost needs it {use}. {next}", "Open settings", "Not now"))
            AppInfo.Current.ShowSettingsUI();
        return false;
    }

    private static async Task<PermissionResult> RequestAsync<TPermission>() where TPermission : Permissions.BasePermission, new()
    {
        var status = await Permissions.CheckStatusAsync<TPermission>();
        if (!IsUsable(status)) status = await Permissions.RequestAsync<TPermission>();
        if (IsUsable(status)) return PermissionResult.Granted;

        // Windows never prompts again from inside the app.
        if (DeviceInfo.Current.Platform == DevicePlatform.WinUI) return PermissionResult.DeniedPermanently;

        // Android: after a refusal, no rationale means the system will not ask again. Closing the first
        // prompt without answering looks the same, and only changes the wording of our message.
        return Permissions.ShouldShowRationale<TPermission>() ? PermissionResult.Denied : PermissionResult.DeniedPermanently;
    }

    // Restricted on Android means approximate location only, which is still a location.
    private static bool IsUsable(PermissionStatus status) =>
        status is PermissionStatus.Granted or PermissionStatus.Limited ||
        (status == PermissionStatus.Restricted && DeviceInfo.Current.Platform == DevicePlatform.Android);
}
