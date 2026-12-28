using System.Diagnostics;
using ApexPost.Branch.Models;

namespace ApexPost.Branch.Services;

/// <summary>One location fix, timed. A failure comes back as a message rather than an exception.</summary>
public sealed class LocationService
{
    public async Task<(GeoFix? Fix, string Message)> GetAsync(GeolocationAccuracy accuracy)
    {
        var watch = Stopwatch.StartNew();
        try
        {
            var location = await Geolocation.Default.GetLocationAsync(
                new GeolocationRequest(accuracy, TimeSpan.FromSeconds(AppSettings.LocationTimeoutSeconds)));
            if (location is null) return (null, "No position found in time. You can save without it.");

            var fix = new GeoFix(location.Latitude, location.Longitude, location.Accuracy, watch.Elapsed.TotalSeconds);
            return (fix, $"Fix took {fix.FixSeconds:0.0} s ({accuracy} accuracy).");
        }
        catch (FeatureNotEnabledException)
        {
            return (null, "Location is switched off on this device. Turn it on, or save without it.");
        }
        catch (Exception exception)
        {
            Debug.WriteLine(exception);
            return (null, "Location is not available on this device. You can save without it.");
        }
    }
}
