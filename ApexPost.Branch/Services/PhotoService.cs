using Microsoft.Maui.Graphics.Platform;

namespace ApexPost.Branch.Services;

public sealed record SavedPhoto(string FileName, long FullBytes, long SavedBytes);

/// <summary>Takes or picks a photo and keeps a reduced copy. Both sizes are reported so the choice can be measured.</summary>
public sealed class PhotoService
{
    public bool CanCapture => MediaPicker.Default.IsCaptureSupported;

    /// <summary>Null when the user backs out.</summary>
    public async Task<SavedPhoto?> CaptureAsync(string trackingNumber) =>
        await KeepAsync(await MediaPicker.Default.CapturePhotoAsync(new MediaPickerOptions { RotateImage = true }), trackingNumber);

    public async Task<SavedPhoto?> PickAsync(string trackingNumber)
    {
        var picked = await MediaPicker.Default.PickPhotosAsync(new MediaPickerOptions { SelectionLimit = 1, RotateImage = true });
        return await KeepAsync(picked?.FirstOrDefault(), trackingNumber);
    }

    private static async Task<SavedPhoto?> KeepAsync(FileResult? photo, string trackingNumber)
    {
        if (photo is null) return null;

        using var full = new MemoryStream();
        await using (var source = await photo.OpenReadAsync()) await source.CopyToAsync(full);

        Directory.CreateDirectory(IntakeStore.PhotoFolder);
        var fileName = $"{trackingNumber}_{Guid.NewGuid():N}.jpg";
        var path = IntakeStore.PhotoPath(fileName);
        try
        {
            full.Position = 0;
            using var image = PlatformImage.FromStream(full);
            using var reduced = image.Downsize(AppSettings.PhotoMaxDimension);
            await using var target = File.Create(path);
            await reduced.SaveAsync(target, Microsoft.Maui.Graphics.ImageFormat.Jpeg, AppSettings.PhotoJpegQuality);
        }
        catch (Exception exception)
        {
            // Better the full photo than none, for example where resizing is not supported.
            System.Diagnostics.Debug.WriteLine(exception);
            await File.WriteAllBytesAsync(path, full.ToArray());
        }

        return new SavedPhoto(fileName, full.Length, new FileInfo(path).Length);
    }
}
