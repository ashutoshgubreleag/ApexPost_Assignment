namespace ApexPost.Branch.Services;

/// <summary>
/// The one place the app asks "where am I running?". Each target compiles its own <c>PlatformInfo</c> from
/// <c>Platforms/Android</c> or <c>Platforms/Windows</c>, so no <c>#if</c> is needed in shared code.
/// </summary>
public interface IPlatformInfo
{
    string PlatformName { get; }

    /// <summary>API root for this platform (see README: Windows uses https on localhost, the Android emulator reaches the PC at 10.0.2.2).</summary>
    Uri ApiBaseAddress { get; }
}
