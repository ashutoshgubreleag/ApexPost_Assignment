using ApexPost.Branch.Models;

namespace ApexPost.Branch.Services;

/// <summary>
/// Everything the app needs from the back end. Two implementations: <see cref="InMemoryShipmentDataService"/> (Week 7)
/// and ApiShipmentDataService (Week 8). Pages and ViewModels only ever see this interface.
/// Every method throws <see cref="ApiProblem"/> on failure.
/// </summary>
public interface IShipmentDataService
{
    UserSession? CurrentUser { get; }

    /// <summary>Raised when the server answers 401 to a signed-in call: the session has ended.</summary>
    event Action? SessionExpired;

    Task<UserSession> SignInAsync(string userName, string password);
    Task<UserSession> SignInAsDevCourierAsync();
    void SignOut();

    Task<ShipmentSummary> GetSummaryAsync();
    Task<ShipmentPage> GetShipmentsAsync(string? search, ShipmentStatus? status, string? city, int page, int pageSize);
    Task<Shipment> GetShipmentAsync(string trackingNumber);
    Task<IReadOnlyList<Scan>> GetScansAsync(string trackingNumber);
    Task<Shipment> CreateShipmentAsync(Shipment shipment, CancellationToken cancellationToken = default);
    Task<Shipment> UpdateShipmentAsync(Shipment shipment);
    Task<Shipment> UpdateStatusAsync(string trackingNumber, ShipmentStatus status);
    Task DeleteShipmentAsync(string trackingNumber);
}
