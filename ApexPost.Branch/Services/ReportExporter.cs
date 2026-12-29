using System.Globalization;
using System.Text;
using ApexPost.Branch.Models;

namespace ApexPost.Branch.Services;

/// <summary>Turns intake records into the day report's CSV.</summary>
public static class ReportExporter
{
    public static string FileName(DateTime day) => string.Create(CultureInfo.InvariantCulture, $"apexpost-intake-{day:yyyy-MM-dd}.csv");

    /// <summary>
    /// One line per parcel, earliest first. Numbers use a dot whatever the device's region, and no column holds
    /// free text, so nothing needs quoting and nothing can be read by a spreadsheet as a formula.
    /// </summary>
    public static string ToCsv(IEnumerable<IntakeRecord> records)
    {
        var csv = new StringBuilder("Time,TrackingNumber,Condition,Latitude,Longitude,Photo\r\n");
        foreach (var record in records.OrderBy(r => r.ReceivedAt))
        {
            csv.Append(CultureInfo.InvariantCulture, $"{record.ReceivedLocal:yyyy-MM-dd HH:mm},{record.TrackingNumber},{record.Condition},");
            csv.Append(CultureInfo.InvariantCulture, $"{record.Location?.Latitude:0.000000},{record.Location?.Longitude:0.000000},");
            csv.Append(record.PhotoFile is null ? "No" : "Yes").Append("\r\n");
        }

        return csv.ToString();
    }
}
