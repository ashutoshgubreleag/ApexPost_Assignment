using System.Globalization;
using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using ApexPost.Branch.Models;
using ApexPost.Client;

namespace ApexPost.Branch.Services;

/// <summary>
/// Week 8: the live back end. Implements the same interface as the in-memory service, using the Week 4 typed client
/// (ApexPostClient) and ApexPostAuthClient for the two token endpoints. The JWT from sign-in is attached to every call.
/// Every failure leaves here as an <see cref="ApiProblem"/>, so no NSwag or HTTP type reaches a ViewModel.
/// </summary>
public sealed partial class ApiShipmentDataService : IShipmentDataService
{
    private readonly HttpClient _http;
    private readonly ApexPostClient _client;
    private readonly ApexPostAuthClient _auth;

    public ApiShipmentDataService(Uri baseAddress)
    {
        _http = new HttpClient(CreateHandler()) { BaseAddress = baseAddress, Timeout = TimeSpan.FromSeconds(20) };
        // ReadResponseAsString keeps the error body as text, so ProblemDetails messages are not lost.
        _client = new ApexPostClient(_http) { ReadResponseAsString = true };
        _auth = new ApexPostAuthClient(_http);
    }

    public UserSession? CurrentUser { get; private set; }
    public event Action? SessionExpired;

    public async Task<UserSession> SignInAsync(string userName, string password)
    {
        var token = await GuardAsync(() => _auth.SignInAsync(userName, password), signedInCall: false);
        return Start(token, new UserSession(userName, "Admin"));
    }

    public async Task<UserSession> SignInAsDevCourierAsync()
    {
        var token = await GuardAsync(() => _auth.GetDevTokenAsync("Courier", "branch-app"), signedInCall: false);
        return Start(token, new UserSession("Courier (dev token)", "Courier"));
    }

    /// <summary>Debug aid: makes the stored JWT invalid so the next call gets a real 401 from the API (shows the "Session expired" return to sign-in).</summary>
    public void CorruptTokenForTesting() =>
        _http.DefaultRequestHeaders.Authorization = new("Bearer", "expired.session.token");

    public void SignOut()
    {
        CurrentUser = null;
        _http.DefaultRequestHeaders.Authorization = null;
    }

    public async Task<ShipmentSummary> GetSummaryAsync()
    {
        // The API has no summary endpoint: the totals come from status-filtered list calls (pageSize 1, read TotalCount).
        var transit = CountAsync(TrackingStatus.InTransit);
        var delivered = CountAsync(TrackingStatus.Delivered);
        var failed = CountAsync(TrackingStatus.Failed);
        var latest = GuardAsync(() => _client.ListShipmentsAsync(1, 50, null, null!));
        await Task.WhenAll(transit, delivered, failed, latest);
        var today = DateTimeOffset.UtcNow.Date;
        return new ShipmentSummary(latest.Result.Items.Count(s => s.CreatedAtUtc.UtcDateTime.Date == today), transit.Result, delivered.Result, failed.Result);
    }

    public async Task<ShipmentPage> GetShipmentsAsync(string? search, ShipmentStatus? status, string? city, int page, int pageSize)
    {
        search = search?.Trim();
        if (!string.IsNullOrEmpty(search) && TrackingPattern().IsMatch(search.ToUpperInvariant()))
        {
            // The API can look up one tracking number but cannot search by text: an exact tracking number is a direct lookup.
            try
            {
                var one = Map(await GuardAsync(() => _client.GetShipmentAsync(search.ToUpperInvariant())));
                return new ShipmentPage([one], 1, pageSize, 1, 1);
            }
            catch (ApiProblem problem) when (problem.Status == 404)
            {
                return new ShipmentPage([], 1, pageSize, 0, 1);
            }
        }

        var result = await GuardAsync(() => _client.ListShipmentsAsync(page, pageSize, status is null ? null : Enum.Parse<TrackingStatus>(status.ToString()!), string.IsNullOrWhiteSpace(city) ? null! : city.Trim()));
        var items = result.Items.Select(Map).ToList();
        var totalCount = ToInt(result.TotalCount);
        if (!string.IsNullOrEmpty(search))
        {
            // Free-text search is not an API feature: it narrows the page already fetched. Recorded in MAUI-DESIGN.md.
            items = items.Where(s => s.RecipientName.Contains(search, StringComparison.OrdinalIgnoreCase)).ToList();
            totalCount = items.Count;
        }

        return new ShipmentPage(items, ToInt(result.Page), ToInt(result.PageSize), totalCount, Math.Max(1, ToInt(result.TotalPages)));
    }

    public async Task<Shipment> GetShipmentAsync(string trackingNumber) => Map(await GuardAsync(() => _client.GetShipmentAsync(trackingNumber)));

    public async Task<IReadOnlyList<Scan>> GetScansAsync(string trackingNumber)
    {
        var scans = await GuardAsync(() => _client.GetScansAsync(trackingNumber));
        return scans.OrderByDescending(s => s.ScannedAtUtc).Select(s => new Scan
        {
            ScanId = s.ScanId,
            ScanType = s.ScanType.ToString(),
            Location = s.Location,
            ScannedAtUtc = s.ScannedAtUtc,
            RecipientSignatureName = s.RecipientSignatureName,
        }).ToList();
    }

    public async Task<Shipment> CreateShipmentAsync(Shipment shipment, CancellationToken cancellationToken = default) =>
        Map(await GuardAsync(() => _client.CreateShipmentAsync(new CreateShipmentRequest
        {
            TrackingNumber = shipment.TrackingNumber,
            RecipientName = shipment.RecipientName,
            RecipientPhone = shipment.RecipientPhone,
            Address = shipment.Address,
            City = shipment.City,
            WeightKg = shipment.WeightKg,
        }, cancellationToken), cancellationToken: cancellationToken));

    public async Task<Shipment> UpdateShipmentAsync(Shipment shipment) =>
        Map(await GuardAsync(() => _client.UpdateShipmentAsync(shipment.TrackingNumber, new UpdateShipmentRequest
        {
            RecipientName = shipment.RecipientName,
            RecipientPhone = shipment.RecipientPhone,
            Address = shipment.Address,
            City = shipment.City,
            WeightKg = shipment.WeightKg,
        })));

    public async Task<Shipment> UpdateStatusAsync(string trackingNumber, ShipmentStatus status) =>
        Map(await GuardAsync(() => _client.UpdateShipmentStatusAsync(trackingNumber, new UpdateStatusRequest { Status = Enum.Parse<TrackingStatus>(status.ToString()) })));

    public async Task DeleteShipmentAsync(string trackingNumber) =>
        await GuardAsync(async () =>
        {
            await _client.DeleteShipmentAsync(trackingNumber);
            return true;
        });

    private UserSession Start(AuthToken token, UserSession session)
    {
        _http.DefaultRequestHeaders.Authorization = new("Bearer", token.AccessToken);
        return CurrentUser = session;
    }

    private async Task<int> CountAsync(TrackingStatus status) =>
        ToInt((await GuardAsync(() => _client.ListShipmentsAsync(1, 1, status, null!))).TotalCount);

    /// <summary>Runs one API call and turns every failure into an <see cref="ApiProblem"/>. A 401 on a signed-in call ends the session.</summary>
    private async Task<T> GuardAsync<T>(Func<Task<T>> call, bool signedInCall = true, CancellationToken cancellationToken = default)
    {
        try
        {
            return await call().ConfigureAwait(false);
        }
        catch (ApiException exception)
        {
            var problem = ToProblem(exception);
            if (problem.Status == 401 && signedInCall && CurrentUser is not null)
            {
                SessionExpired?.Invoke();
            }

            throw problem;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw; // The user cancelled: that is not an unreachable server.
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or IOException)
        {
            throw ApiProblem.Unreachable();
        }
    }

    /// <summary>Reads a ProblemDetails / ValidationProblemDetails body. Never shows the raw body: a proxy's HTML page is ignored.</summary>
    private static ApiProblem ToProblem(ApiException exception)
    {
        string? title = null, detail = null;
        var fields = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
        if (!string.IsNullOrWhiteSpace(exception.Response))
        {
            try
            {
                using var json = JsonDocument.Parse(exception.Response);
                var root = json.RootElement;
                if (root.ValueKind == JsonValueKind.Object)
                {
                    title = Text(root, "title");
                    detail = Text(root, "detail");
                    if (root.TryGetProperty("errors", out var errors) && errors.ValueKind == JsonValueKind.Object)
                    {
                        foreach (var field in errors.EnumerateObject().Where(f => f.Value.ValueKind == JsonValueKind.Array))
                        {
                            // Field names can arrive as "recipientName" or "$.weightKg": keep the last segment.
                            var name = field.Name[(field.Name.LastIndexOf('.') + 1)..];
                            fields[name] = field.Value.EnumerateArray().Select(m => m.GetString() ?? string.Empty).ToArray();
                        }
                    }
                }
            }
            catch (JsonException)
            {
                // Not JSON: fall through to the generic message for the status.
            }
        }

        return new ApiProblem(exception.StatusCode, title ?? "Request failed", detail, fields);
    }

    private static string? Text(JsonElement root, string name) =>
        root.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    private static Shipment Map(ShipmentResponse s) => new()
    {
        TrackingNumber = s.TrackingNumber,
        RecipientName = s.Recipient.Name,
        RecipientPhone = s.Recipient.Phone,
        Address = s.Recipient.Address,
        City = s.Recipient.City,
        WeightKg = ToDecimal(s.WeightKg),
        Status = Enum.Parse<ShipmentStatus>((s.Status ?? TrackingStatus.Created).ToString()),
        CreatedAtUtc = s.CreatedAtUtc,
    };

    /// <summary>The NSwag client types OpenAPI numbers as <see cref="object"/>.</summary>
    private static decimal ToDecimal(object? number) =>
        decimal.TryParse(Convert.ToString(number, CultureInfo.InvariantCulture), NumberStyles.Number, CultureInfo.InvariantCulture, out var v) ? v : 0;

    private static int ToInt(object? number) => (int)ToDecimal(number);

    private static HttpMessageHandler CreateHandler()
    {
        var handler = new SocketsHttpHandler { ConnectTimeout = TimeSpan.FromSeconds(8) };
#if DEBUG
        // Development only, and only for the local development host: accept the ASP.NET Core dev certificate
        // (the Android emulator does not trust it; Windows normally does). Release builds validate certificates normally.
        handler.SslOptions.RemoteCertificateValidationCallback = (sender, _, _, errors) =>
            errors == System.Net.Security.SslPolicyErrors.None || sender is HttpRequestMessage { RequestUri.IsLoopback: true };
#endif
        return handler;
    }

    [GeneratedRegex(@"^APX-\d{8}$")] private static partial Regex TrackingPattern();
}
