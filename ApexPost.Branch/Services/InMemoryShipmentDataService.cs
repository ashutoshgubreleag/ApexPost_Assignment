using System.Text.RegularExpressions;
using ApexPost.Branch.Models;

namespace ApexPost.Branch.Services;

/// <summary>
/// Week 7 stand-in for the API: the same shapes, the same failure types, no network.
/// It fakes only the API's answers (400, 404, 409, 403) so screens can be built and shown; it holds no business rules of its own.
/// </summary>
public sealed partial class InMemoryShipmentDataService : IShipmentDataService
{
    private readonly List<Shipment> _shipments = [];
    private readonly Dictionary<string, List<Scan>> _scans = [];
    private readonly TimeSpan _latency = TimeSpan.FromMilliseconds(350);

    public InMemoryShipmentDataService() => Seed();

    public UserSession? CurrentUser { get; private set; }
    public event Action? SessionExpired;

    /// <summary>Set to true to see the "Can't reach the server" path.</summary>
    public bool SimulateOffline { get; set; }

    public async Task<UserSession> SignInAsync(string userName, string password)
    {
        await DelayAsync();
        if (password != "ApexPost123!")
        {
            throw new ApiProblem(401, "Unauthorized", "The email or password is incorrect.");
        }

        return CurrentUser = new UserSession(userName, "Admin");
    }

    public async Task<UserSession> SignInAsDevCourierAsync()
    {
        await DelayAsync();
        return CurrentUser = new UserSession("Courier (dev token)", "Courier");
    }

    public void SignOut() => CurrentUser = null;

    public async Task<ShipmentSummary> GetSummaryAsync()
    {
        await DelayAsync();
        var today = DateTimeOffset.UtcNow.Date;
        return new ShipmentSummary(
            _shipments.Count(s => s.CreatedAtUtc.UtcDateTime.Date == today),
            _shipments.Count(s => s.Status == ShipmentStatus.InTransit),
            _shipments.Count(s => s.Status == ShipmentStatus.Delivered),
            _shipments.Count(s => s.Status == ShipmentStatus.Failed));
    }

    public async Task<ShipmentPage> GetShipmentsAsync(string? search, ShipmentStatus? status, string? city, int page, int pageSize)
    {
        await DelayAsync();
        IEnumerable<Shipment> query = _shipments;
        if (status is not null) query = query.Where(s => s.Status == status);
        if (!string.IsNullOrWhiteSpace(city)) query = query.Where(s => s.City.Equals(city, StringComparison.OrdinalIgnoreCase));
        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(s => s.TrackingNumber.Contains(search, StringComparison.OrdinalIgnoreCase)
                                     || s.RecipientName.Contains(search, StringComparison.OrdinalIgnoreCase));
        }

        var all = query.OrderByDescending(s => s.CreatedAtUtc).ToList();
        var totalPages = Math.Max(1, (int)Math.Ceiling(all.Count / (double)pageSize));
        page = Math.Clamp(page, 1, totalPages);
        return new ShipmentPage(all.Skip((page - 1) * pageSize).Take(pageSize).Select(s => s.Clone()).ToList(), page, pageSize, all.Count, totalPages);
    }

    public async Task<Shipment> GetShipmentAsync(string trackingNumber)
    {
        await DelayAsync();
        return Find(trackingNumber).Clone();
    }

    public async Task<IReadOnlyList<Scan>> GetScansAsync(string trackingNumber)
    {
        await DelayAsync();
        Find(trackingNumber);
        RequireRole("Admin");
        return _scans.TryGetValue(trackingNumber, out var list) ? list.OrderByDescending(s => s.ScannedAtUtc).ToList() : [];
    }

    public async Task<Shipment> CreateShipmentAsync(Shipment shipment, CancellationToken cancellationToken = default)
    {
        await DelayAsync();
        cancellationToken.ThrowIfCancellationRequested();
        var errors = Validate(shipment, includeTracking: true);
        if (errors.Count > 0) throw new ApiProblem(400, "One or more validation errors occurred.", null, errors);
        if (_shipments.Any(s => s.TrackingNumber.Equals(shipment.TrackingNumber, StringComparison.OrdinalIgnoreCase)))
        {
            throw new ApiProblem(409, "Conflict", $"Shipment {shipment.TrackingNumber} already exists.");
        }

        var created = shipment.Clone();
        created.Status = ShipmentStatus.Created;
        created.CreatedAtUtc = DateTimeOffset.UtcNow;
        _shipments.Add(created);
        return created.Clone();
    }

    public async Task<Shipment> UpdateShipmentAsync(Shipment shipment)
    {
        await DelayAsync();
        var existing = Find(shipment.TrackingNumber);
        var errors = Validate(shipment, includeTracking: false);
        if (errors.Count > 0) throw new ApiProblem(400, "One or more validation errors occurred.", null, errors);
        existing.RecipientName = shipment.RecipientName;
        existing.RecipientPhone = shipment.RecipientPhone;
        existing.Address = shipment.Address;
        existing.City = shipment.City;
        existing.WeightKg = shipment.WeightKg;
        return existing.Clone();
    }

    public async Task<Shipment> UpdateStatusAsync(string trackingNumber, ShipmentStatus status)
    {
        await DelayAsync();
        var existing = Find(trackingNumber);
        RequireRole("Courier");
        if (existing.Status == ShipmentStatus.Delivered)
        {
            throw new ApiProblem(409, "Conflict", $"Shipment {trackingNumber} is already delivered and cannot change status.");
        }

        existing.Status = status;
        return existing.Clone();
    }

    public async Task DeleteShipmentAsync(string trackingNumber)
    {
        await DelayAsync();
        var existing = Find(trackingNumber);
        RequireRole("Admin");
        if (existing.Status is ShipmentStatus.InTransit or ShipmentStatus.OutForDelivery)
        {
            throw new ApiProblem(409, "Conflict", $"Shipment {trackingNumber} is on its way and cannot be deleted.");
        }

        _shipments.Remove(existing);
    }

    private Task DelayAsync() => SimulateOffline ? throw ApiProblem.Unreachable() : Task.Delay(_latency);

    private Shipment Find(string trackingNumber) =>
        _shipments.FirstOrDefault(s => s.TrackingNumber.Equals(trackingNumber, StringComparison.OrdinalIgnoreCase))
        ?? throw new ApiProblem(404, "Not Found", $"Shipment {trackingNumber} was not found.");

    private void RequireRole(string role)
    {
        if (CurrentUser?.Role != role) throw new ApiProblem(403, "Forbidden", "Your role may not perform this action.");
    }

    [GeneratedRegex(@"^APX-\d{8}$")] private static partial Regex TrackingPattern();
    [GeneratedRegex(@"^\+?[0-9 \-]{7,15}$")] private static partial Regex PhonePattern();

    /// <summary>Mimics the shape of the API's 400 body (camelCase field names) so the form code is the same in Week 8.</summary>
    private static Dictionary<string, string[]> Validate(Shipment s, bool includeTracking)
    {
        var errors = new Dictionary<string, string[]>();
        if (includeTracking && !TrackingPattern().IsMatch(s.TrackingNumber)) errors["trackingNumber"] = ["Tracking number must look like APX-12345678."];
        if (string.IsNullOrWhiteSpace(s.RecipientName)) errors["recipientName"] = ["The RecipientName field is required."];
        if (!PhonePattern().IsMatch(s.RecipientPhone ?? string.Empty)) errors["recipientPhone"] = ["Phone number is not in a valid format."];
        if (string.IsNullOrWhiteSpace(s.Address)) errors["address"] = ["The Address field is required."];
        if (string.IsNullOrWhiteSpace(s.City)) errors["city"] = ["The City field is required."];
        if (s.WeightKg is < 0.1m or > 70m) errors["weightKg"] = ["Weight must be between 0.1 and 70 kg."];
        return errors;
    }

    private void Seed()
    {
        string[] names = ["Asha Rao", "Vikram Shah", "Meera Iyer", "Rohan Gupta", "Neha Kulkarni", "Arjun Nair", "Priya Menon", "Karan Singh", "Sana Khan"];
        string[] streets = ["12 MG Road", "4 Lake View", "88 Station Road", "21 Park Street", "7 Temple Lane", "63 Ring Road"];
        var cities = AppConstants.Cities;
        var statuses = ShipmentStatusInfo.All;
        var now = DateTimeOffset.UtcNow;
        for (var i = 0; i < 27; i++)
        {
            var status = statuses[(i * 5 + i / 3) % statuses.Count];
            var created = i < 5 ? now.AddHours(-i - 1) : now.AddDays(-(i / 3) - 1).AddHours(-i);
            var shipment = new Shipment
            {
                TrackingNumber = $"APX-{10000001 + i}",
                RecipientName = names[i % names.Length],
                RecipientPhone = $"+91 98{(10000000 + i * 7919) % 100000000:D8}",
                Address = streets[i % streets.Length],
                City = cities[i % cities.Length],
                WeightKg = Math.Round(0.4m + (i * 1.37m % 24m), 2),
                Status = status,
                CreatedAtUtc = created,
            };
            _shipments.Add(shipment);
            _scans[shipment.TrackingNumber] = BuildScans(shipment);
        }
    }

    private static List<Scan> BuildScans(Shipment s)
    {
        string[] steps = ["PickedUp", "Arrived", "Departed", "OutForDelivery", "Delivered"];
        var count = s.Status switch
        {
            ShipmentStatus.Created => 0,
            ShipmentStatus.PickedUp => 1,
            ShipmentStatus.InTransit => 3,
            ShipmentStatus.OutForDelivery => 4,
            ShipmentStatus.Delivered => 5,
            _ => 4,
        };
        var list = new List<Scan>();
        for (var i = 0; i < count; i++)
        {
            list.Add(new Scan
            {
                ScanId = Guid.NewGuid(),
                ScanType = steps[i],
                Location = i < 2 ? $"{s.City} depot" : i == 2 ? "Regional hub" : $"{s.City} delivery",
                ScannedAtUtc = s.CreatedAtUtc.AddHours(3 + i * 6),
                RecipientSignatureName = steps[i] == "Delivered" ? s.RecipientName : null,
            });
        }

        if (s.Status == ShipmentStatus.Failed)
        {
            list.Add(new Scan { ScanId = Guid.NewGuid(), ScanType = "DeliveryFailed", Location = $"{s.City} delivery", ScannedAtUtc = s.CreatedAtUtc.AddHours(40) });
        }

        return list;
    }
}
