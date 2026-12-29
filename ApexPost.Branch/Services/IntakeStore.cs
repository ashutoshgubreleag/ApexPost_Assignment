using System.Text.Json;
using System.Text.Json.Serialization;
using ApexPost.Branch.Models;

namespace ApexPost.Branch.Services;

/// <summary>
/// One JSON file per shipment under AppDataDirectory/intake, photos under AppDataDirectory/photos.
/// Saving again replaces the record. A photo file starts with its tracking number, so photos that no record
/// uses (retaken, removed or abandoned) can be found and deleted.
/// </summary>
public sealed class IntakeStore
{
    private static string RecordFolder => Path.Combine(FileSystem.AppDataDirectory, "intake");
    public static string PhotoFolder => Path.Combine(FileSystem.AppDataDirectory, "photos");

    public static string PhotoPath(string fileName) => Path.Combine(PhotoFolder, fileName);

    public IntakeRecord? Load(string trackingNumber)
    {
        var path = RecordPath(trackingNumber);
        if (!File.Exists(path)) return null;
        try
        {
            return JsonSerializer.Deserialize(File.ReadAllText(path), IntakeJson.Default.IntakeRecord);
        }
        catch (Exception exception) when (exception is JsonException or IOException)
        {
            System.Diagnostics.Debug.WriteLine(exception);
            return null;
        }
    }

    /// <summary>The records received on one local day, earliest first. An unreadable file is left out.</summary>
    public IReadOnlyList<IntakeRecord> LoadDay(DateTime day)
    {
        if (!Directory.Exists(RecordFolder)) return [];
        return Directory.GetFiles(RecordFolder, "*.json")
            .Select(path => Load(Path.GetFileNameWithoutExtension(path)))
            .OfType<IntakeRecord>()
            .Where(record => record.ReceivedLocal.Date == day.Date)
            .OrderBy(record => record.ReceivedAt)
            .ToList();
    }

    public void Save(IntakeRecord record)
    {
        Directory.CreateDirectory(RecordFolder);
        // Write beside, then swap, so a failure half way cannot destroy the earlier record.
        var path = RecordPath(record.TrackingNumber);
        File.WriteAllText(path + ".tmp", JsonSerializer.Serialize(record, IntakeJson.Default.IntakeRecord));
        File.Move(path + ".tmp", path, overwrite: true);
        DeleteUnusedPhotos(record.TrackingNumber, record.PhotoFile);
    }

    public void DeleteUnusedPhotos(string trackingNumber, string? keep)
    {
        if (!TrackingNumbers.IsValid(trackingNumber) || !Directory.Exists(PhotoFolder)) return;
        foreach (var path in Directory.GetFiles(PhotoFolder, trackingNumber + "_*"))
        {
            if (Path.GetFileName(path) != keep) File.Delete(path);
        }
    }

    private static string RecordPath(string trackingNumber) => Path.Combine(RecordFolder, Path.GetFileName(trackingNumber) + ".json");
}

[JsonSourceGenerationOptions(WriteIndented = true, UseStringEnumConverter = true)]
[JsonSerializable(typeof(IntakeRecord))]
internal sealed partial class IntakeJson : JsonSerializerContext;
