using ApexPost.Branch.Models;
using ApexPost.Branch.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ApexPost.Branch.ViewModels;

public enum ScanFlash { None, Accepted, Rejected }

/// <summary>
/// One scanner page for every purpose. It reads a tracking number and returns it to the page that opened it.
/// For a dispatch bag it stays open instead, adding each parcel to the bag it was given until Done.
/// </summary>
public sealed partial class ScannerViewModel(IPermissionService permissions, BagPacker packer) : ViewModelBase, IQueryAttributable
{
    private string _purpose = Routes.FindPurpose;
    private string _lastRejected = string.Empty;
    private bool _finished;
    private DispatchBag? _bag;
    private bool _adding;
    private string _lastInBag = string.Empty;
    private DateTime _lastInBagAt;

    public bool IsBagMode => _bag is not null;

    public string BagCountText => _bag is null ? string.Empty : $"{_bag.Items.Count} of {_bag.Limit} in the bag";

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue(Routes.Purpose, out var purpose)) _purpose = (string)purpose;
        if (query.TryGetValue(Routes.Bag, out var bag))
        {
            _bag = (DispatchBag)bag;
            OnPropertyChanged(nameof(IsBagMode));
            OnPropertyChanged(nameof(BagCountText));
        }
    }

    /// <summary>The camera preview runs only while this is true.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ToggleTorchCommand))]
    public partial bool IsCameraOn { get; private set; }

    /// <summary>True when the camera could work but is off, for example after a refused permission.</summary>
    [ObservableProperty]
    public partial bool CanStartCamera { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TorchText))]
    public partial bool IsTorchOn { get; private set; }

    public string TorchText => IsTorchOn ? "Torch off" : "Torch on";

    public bool HasCameraScanning => DeviceInfo.Current.Platform == DevicePlatform.Android;

    [ObservableProperty]
    public partial string StatusText { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial ScanFlash Flash { get; private set; }

    [ObservableProperty]
    public partial string ManualText { get; set; } = TrackingNumbers.Prefix;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(UseManualCommand))]
    public partial bool IsManualValid { get; set; }

    [RelayCommand]
    private async Task StartCameraAsync()
    {
        if (_finished) return;
        if (!HasCameraScanning)
        {
            StatusText = "Camera scanning is not available on this device. Type the tracking number below.";
            return;
        }

        IsCameraOn = await permissions.EnsureAsync(AppPermission.Camera);
        CanStartCamera = !IsCameraOn;
        StatusText = IsCameraOn ? "Point the camera at a label." : "The camera is off. Type the tracking number below.";
    }

    [RelayCommand]
    private void StopCamera() => IsCameraOn = IsTorchOn = false;

    [RelayCommand(CanExecute = nameof(IsCameraOn))]
    private void ToggleTorch() => IsTorchOn = !IsTorchOn;

    [RelayCommand]
    private async Task DetectedAsync(string? value)
    {
        if (_finished || string.IsNullOrWhiteSpace(value)) return;
        var text = value.Trim();

        if (TrackingNumbers.IsValid(text))
        {
            await UseAsync(text, fromCamera: true);
            return;
        }

        // Any other code is shown as read, and scanning goes on. The camera reports it many times: react once.
        if (text == _lastRejected) return;
        _lastRejected = text;
        StatusText = $"Read: {text}\nNot an ApexPost tracking number.";
        Vibrate();
        Flash = ScanFlash.Rejected;
        await Task.Delay(800);
        if (!_finished) Flash = ScanFlash.None;
    }

    [RelayCommand(CanExecute = nameof(IsManualValid))]
    private Task UseManualAsync() => _finished ? Task.CompletedTask : UseAsync(ManualText, fromCamera: false);

    [RelayCommand]
    private Task DoneAsync()
    {
        _finished = true;
        StopCamera();
        return Nav.GoToAsync("..");
    }

    private Task UseAsync(string trackingNumber, bool fromCamera) =>
        _bag is null ? AcceptAsync(trackingNumber) : AddToBagAsync(_bag, trackingNumber, fromCamera);

    private async Task AddToBagAsync(DispatchBag bag, string trackingNumber, bool fromCamera)
    {
        // The camera keeps reporting the label in front of it: ignore it until it has been away for two seconds.
        if (fromCamera && trackingNumber == _lastInBag && DateTime.UtcNow - _lastInBagAt < TimeSpan.FromSeconds(2))
        {
            _lastInBagAt = DateTime.UtcNow;
            return;
        }

        if (_adding) return;
        _adding = true;
        try
        {
            _lastInBag = trackingNumber;
            _lastRejected = string.Empty;
            var (added, message) = await packer.AddAsync(bag, trackingNumber);
            _lastInBagAt = DateTime.UtcNow;
            StatusText = message;
            OnPropertyChanged(nameof(BagCountText));
            Flash = added ? ScanFlash.Accepted : ScanFlash.Rejected;
            Vibrate(added ? 120 : 400);
            if (added && !fromCamera) ManualText = TrackingNumbers.Prefix;
            await Task.Delay(800);
            Flash = ScanFlash.None;
        }
        finally
        {
            _adding = false;
        }
    }

    private async Task AcceptAsync(string trackingNumber)
    {
        _finished = true;
        StatusText = $"Read: {trackingNumber}";
        Flash = ScanFlash.Accepted;
        Vibrate();
        await Task.Delay(500); // Long enough to see what was read.
        StopCamera();
        await Nav.GoToAsync("..", (Routes.Scanned, trackingNumber), (Routes.Purpose, _purpose));
    }

    private static void Vibrate(int milliseconds = 120)
    {
        if (DeviceInfo.Current.Platform == DevicePlatform.Android && Vibration.Default.IsSupported)
            Vibration.Default.Vibrate(TimeSpan.FromMilliseconds(milliseconds));
    }
}
