using System.Text.Json;
using System.Text.Json.Serialization;
using ApexPost.Branch.Models;

namespace ApexPost.Branch.Services;

/// <summary>The branch list shipped inside the app.</summary>
public sealed class BranchCatalog
{
    private IReadOnlyList<BranchInfo>? _branches;

    public async Task<IReadOnlyList<BranchInfo>> LoadAsync()
    {
        if (_branches is not null) return _branches;

        using var stream = await FileSystem.Current.OpenAppPackageFileAsync("branches.json");
        return _branches = await JsonSerializer.DeserializeAsync(stream, BranchJson.Default.ListBranchInfo) ?? [];
    }
}

[JsonSourceGenerationOptions(PropertyNameCaseInsensitive = true)]
[JsonSerializable(typeof(List<BranchInfo>))]
internal sealed partial class BranchJson : JsonSerializerContext;
