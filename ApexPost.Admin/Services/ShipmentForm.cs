using System.ComponentModel.DataAnnotations;
using System.Globalization;
using ApexPost.Client;

namespace ApexPost.Admin.Services;

/// <summary>
/// Form model for create and edit. Only presence is checked here; format and range rules stay in the API,
/// whose ValidationProblemDetails are shown field by field.
/// </summary>
public sealed class ShipmentForm
{
    [Required] public string TrackingNumber { get; set; } = string.Empty;
    [Required] public string RecipientName { get; set; } = string.Empty;
    [Required] public string RecipientPhone { get; set; } = string.Empty;
    [Required] public string Address { get; set; } = string.Empty;
    [Required] public string City { get; set; } = string.Empty;
    public decimal WeightKg { get; set; } = 1;

    /// <summary>The NSwag client types OpenAPI numbers as <see cref="object"/>.</summary>
    public static decimal ToDecimal(object? number) =>
        decimal.TryParse(Convert.ToString(number, CultureInfo.InvariantCulture), NumberStyles.Number, CultureInfo.InvariantCulture, out var value) ? value : 0;

    public static ShipmentForm From(ShipmentResponse shipment)
    {
        ArgumentNullException.ThrowIfNull(shipment);
        return new()
        {
            TrackingNumber = shipment.TrackingNumber,
            RecipientName = shipment.Recipient.Name,
            RecipientPhone = shipment.Recipient.Phone,
            Address = shipment.Recipient.Address,
            City = shipment.Recipient.City,
            WeightKg = ToDecimal(shipment.WeightKg),
        };
    }

    public CreateShipmentRequest ToCreate() => new()
    {
        TrackingNumber = TrackingNumber.Trim(), RecipientName = RecipientName, RecipientPhone = RecipientPhone,
        Address = Address, City = City, WeightKg = WeightKg,
    };

    public UpdateShipmentRequest ToUpdate() => new()
    {
        RecipientName = RecipientName, RecipientPhone = RecipientPhone, Address = Address, City = City, WeightKg = WeightKg,
    };
}
