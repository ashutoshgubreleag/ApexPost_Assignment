using ApexPost.Branch.Models;

namespace ApexPost.Branch.MarkupExtensions;

/// <summary>
/// Custom markup extension: <c>{ext:StatusColor Delivered}</c> evaluates to that status's badge colour.
/// Used by the filter chips so the chip colours can never drift from the badge colours.
/// </summary>
[ContentProperty(nameof(Status))]
[AcceptEmptyServiceProvider]
public sealed class StatusColorExtension : IMarkupExtension<Color>
{
    public ShipmentStatus Status { get; set; }

    public Color ProvideValue(IServiceProvider serviceProvider) => ShipmentStatusInfo.ColorFor(Status);

    object IMarkupExtension.ProvideValue(IServiceProvider serviceProvider) => ProvideValue(serviceProvider);
}
