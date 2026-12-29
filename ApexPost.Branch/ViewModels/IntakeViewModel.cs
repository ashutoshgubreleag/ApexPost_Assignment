using ApexPost.Branch.Messages;
using ApexPost.Branch.Models;
using ApexPost.Branch.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;

namespace ApexPost.Branch.ViewModels;

/// <summary>Receiving one parcel: photo, condition, notes and location, saved on this device.</summary>
public sealed partial class IntakeViewModel(
    IShipmentDataService data, IPermissionService permissions, PhotoService photos, LocationService locations, IntakeStore store)
    : ViewModelBase, IQueryAttributable
{
    private string? _photoFile;

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue(Routes.TrackingNumber, out var value))
        {
            LoadCommand.Execute(Uri.UnescapeDataString((string)value));
        }
        else if (query.TryGetValue(Routes.Scanned, out var scanned)
            && query.TryGetValue(Routes.Purpose, out var purpose) && (string)purpose == Routes.IntakePurpose)
        {
            // Scanning the parcel already on screen only confirms it: what has been entered stays.
            if ((string)scanned == TrackingNumber && HasShipment) ScanResult = $"Scanned label matches {TrackingNumber}.";
            else LoadCommand.Execute((string)scanned);
        }
    }

    [ObservableProperty]
    public partial string TrackingNumber { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial string ScanResult { get; private set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasShipment))]
    [NotifyPropertyChangedFor(nameof(CanTakePhoto))]
    [NotifyCanExecuteChangedFor(nameof(TakePhotoCommand))]
    [NotifyCanExecuteChangedFor(nameof(ChoosePhotoCommand))]
    [NotifyCanExecuteChangedFor(nameof(GetLocationCommand))]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    public partial Shipment? Shipment { get; private set; }

    public bool HasShipment => Shipment is not null;

    public IReadOnlyList<ParcelCondition> Conditions { get; } = Enum.GetValues<ParcelCondition>();

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    public partial ParcelCondition? Condition { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(NotesCount))]
    public partial string Notes { get; set; } = string.Empty;

    public int NotesMaxLength => AppSettings.NotesMaxLength;
    public string NotesCount => $"{Notes?.Length ?? 0} of {AppSettings.NotesMaxLength}";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasPhoto))]
    [NotifyPropertyChangedFor(nameof(TakePhotoText))]
    [NotifyCanExecuteChangedFor(nameof(RemovePhotoCommand))]
    public partial string? PhotoPath { get; private set; }

    public bool HasPhoto => PhotoPath is not null;
    public string TakePhotoText => HasPhoto ? "Retake photo" : "Take photo";
    public bool CanTakePhoto => HasShipment && photos.CanCapture;

    [ObservableProperty]
    public partial string PhotoInfo { get; private set; } = string.Empty;

    public IReadOnlyList<GeolocationAccuracy> Accuracies { get; } = [GeolocationAccuracy.Medium, GeolocationAccuracy.High];

    [ObservableProperty]
    public partial GeolocationAccuracy Accuracy { get; set; } = GeolocationAccuracy.Medium;

    [ObservableProperty]
    public partial GeoFix? Fix { get; private set; }

    [ObservableProperty]
    public partial string LocationInfo { get; private set; } = string.Empty;

    [RelayCommand]
    private Task LoadAsync(string trackingNumber)
    {
        TrackingNumber = trackingNumber;
        Shipment = null;
        Condition = null;
        Notes = string.Empty;
        SetPhoto(null);
        Fix = null;
        ScanResult = PhotoInfo = LocationInfo = string.Empty;

        return RunAsync(async () =>
        {
            var shipment = await data.GetShipmentAsync(trackingNumber);

            // An earlier intake of this parcel is shown so it can be corrected.
            var saved = store.Load(trackingNumber);
            store.DeleteUnusedPhotos(trackingNumber, saved?.PhotoFile);
            if (saved is not null)
            {
                Condition = saved.Condition;
                Notes = saved.Notes;
                SetPhoto(saved.PhotoFile);
                Fix = saved.Location;
            }

            Shipment = shipment;
        });
    }

    [RelayCommand(CanExecute = nameof(CanTakePhoto))]
    private async Task TakePhotoAsync()
    {
        if (!await permissions.EnsureAsync(AppPermission.Camera)) return;
        await AddPhotoAsync(photos.CaptureAsync);
    }

    // Picking goes through the system picker, which needs no camera permission.
    [RelayCommand(CanExecute = nameof(HasShipment))]
    private Task ChoosePhotoAsync() => AddPhotoAsync(photos.PickAsync);

    [RelayCommand(CanExecute = nameof(HasPhoto))]
    private void RemovePhoto()
    {
        SetPhoto(null);
        PhotoInfo = string.Empty;
    }

    [RelayCommand(CanExecute = nameof(HasShipment))]
    private async Task GetLocationAsync()
    {
        LocationInfo = string.Empty;
        if (!await permissions.EnsureAsync(AppPermission.Location))
        {
            LocationInfo = "Location access is off. You can save without it.";
            return;
        }

        LocationInfo = "Finding your position...";
        var (fix, message) = await locations.GetAsync(Accuracy);
        Fix = fix ?? Fix;
        LocationInfo = fix is null ? $"{message} You can save without it." : message;
    }

    [RelayCommand]
    private Task ScanAsync() => Nav.GoToAsync(Routes.Scanner, (Routes.Purpose, Routes.IntakePurpose));

    private bool CanSave => HasShipment && Condition is not null && !GetLocationCommand.IsRunning;

    [RelayCommand(CanExecute = nameof(CanSave))]
    private async Task SaveAsync()
    {
        try
        {
            store.Save(new IntakeRecord(TrackingNumber, Condition!.Value, Notes?.Trim() ?? string.Empty,
                _photoFile, Fix, DateTimeOffset.Now, data.CurrentUser?.UserName ?? string.Empty));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            ErrorMessage = "Could not save on this device. Check the free space and try again.";
            return;
        }

        WeakReferenceMessenger.Default.Send(new IntakeSavedMessage());
        await Nav.GoToAsync("..");
    }

    /// <summary>Save waits for a location request that is still running.</summary>
    public void WatchLocation() => GetLocationCommand.PropertyChanged += (_, e) =>
    {
        if (e.PropertyName == nameof(IAsyncRelayCommand.IsRunning)) SaveCommand.NotifyCanExecuteChanged();
    };

    private async Task AddPhotoAsync(Func<string, Task<SavedPhoto?>> take)
    {
        ErrorMessage = string.Empty;
        try
        {
            if (await take(TrackingNumber) is not { } photo) return;
            SetPhoto(photo.FileName);
            PhotoInfo = $"Full size {Size(photo.FullBytes)}, saved {Size(photo.SavedBytes)}.";
        }
        catch (Exception exception)
        {
            System.Diagnostics.Debug.WriteLine(exception);
            ErrorMessage = "Could not get a photo. Try again, or choose an existing one.";
        }
    }

    private void SetPhoto(string? fileName)
    {
        _photoFile = fileName;
        PhotoPath = fileName is null ? null : IntakeStore.PhotoPath(fileName);
    }

    private static string Size(long bytes) => bytes < 1024 * 1024 ? $"{bytes / 1024.0:0} KB" : $"{bytes / (1024.0 * 1024):0.0} MB";
}
