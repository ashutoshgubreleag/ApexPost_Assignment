namespace ApexPost.Branch.Services;

/// <summary>
/// Plain http, Development only: Android does not trust the development certificate. The emulator reaches the PC at
/// 10.0.2.2. A phone on USB reaches it at its own localhost, once "adb reverse tcp:5253 tcp:5253" has been run.
/// </summary>
public sealed class PlatformInfo : IPlatformInfo
{
    public string PlatformName => "Android";
    public Uri ApiBaseAddress { get; } = new(DeviceInfo.Current.DeviceType == DeviceType.Virtual
        ? "http://10.0.2.2:5253/"
        : "http://localhost:5253/");
}
