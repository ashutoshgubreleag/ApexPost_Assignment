namespace ApexPost.Branch.Models;

/// <summary>One ApexPost branch, as listed in Resources/Raw/branches.json. The sample addresses and numbers are made up.</summary>
public sealed record BranchInfo(string Name, string City, double Latitude, double Longitude, string Address, string Phone, string Hours);

/// <summary>A branch and how far it is from here; no distance until a position is known.</summary>
public sealed record BranchDistance(BranchInfo Branch, double? Metres);
