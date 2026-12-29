namespace ApexPost.Branch.Services;

public enum AppPermission { Camera, Location }

public enum PermissionResult { Granted, Denied, DeniedPermanently }

/// <summary>Call only at the moment a feature needs the permission, never at start-up.</summary>
public interface IPermissionService
{
    /// <summary>Checks, then asks if needed. Shows no dialog of its own beyond the system one.</summary>
    Task<PermissionResult> RequestAsync(AppPermission permission);

    /// <summary>As <see cref="RequestAsync"/>, and on refusal explains why it matters and offers Open settings.</summary>
    Task<bool> EnsureAsync(AppPermission permission);
}
