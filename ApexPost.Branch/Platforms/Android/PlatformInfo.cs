namespace ApexPost.Branch.Services;

/// <summary>Android emulator: the PC is 10.0.2.2, and the emulator does not trust the development certificate, so plain http (Development only).</summary>
public sealed class PlatformInfo : IPlatformInfo
{
    public string PlatformName => "Android";
    public Uri ApiBaseAddress { get; } = new("http://10.0.2.2:5253/");
}
