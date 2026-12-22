namespace ApexPost.Branch.Services;

/// <summary>Windows: the API's https launch profile on localhost.</summary>
public sealed class PlatformInfo : IPlatformInfo
{
    public string PlatformName => "Windows";
    public Uri ApiBaseAddress { get; } = new("https://localhost:7153/");
}
