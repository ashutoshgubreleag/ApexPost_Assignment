namespace ApexPost.Branch.Messages;

/// <summary>Sent after any create, edit or delete, so screens that show shipments reload from the API.</summary>
public sealed record ShipmentsChangedMessage;
