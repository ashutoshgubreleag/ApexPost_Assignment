using System.Windows.Input;
using ZXing.Net.Maui;
using ZXing.Net.Maui.Controls;

namespace ApexPost.Branch.Controls;

/// <summary>
/// The camera preview that reads QR and Code 128. The only place that reads barcodes, so the library stays replaceable.
/// The camera exists only while <see cref="IsScanning"/> is true.
/// </summary>
public sealed class ScannerView : ContentView
{
    public static readonly BindableProperty IsScanningProperty = BindableProperty.Create(
        nameof(IsScanning), typeof(bool), typeof(ScannerView), false,
        propertyChanged: (bindable, _, value) => ((ScannerView)bindable).Run((bool)value));

    public static readonly BindableProperty IsTorchOnProperty = BindableProperty.Create(
        nameof(IsTorchOn), typeof(bool), typeof(ScannerView), false,
        propertyChanged: (bindable, _, value) =>
        {
            if (((ScannerView)bindable)._camera is { } camera) camera.IsTorchOn = (bool)value;
        });

    /// <summary>Receives the text of each code read, on the UI thread. The same code arrives repeatedly while it is in view.</summary>
    public static readonly BindableProperty DetectedCommandProperty = BindableProperty.Create(
        nameof(DetectedCommand), typeof(ICommand), typeof(ScannerView));

    private CameraBarcodeReaderView? _camera;

    public bool IsScanning
    {
        get => (bool)GetValue(IsScanningProperty);
        set => SetValue(IsScanningProperty, value);
    }

    public bool IsTorchOn
    {
        get => (bool)GetValue(IsTorchOnProperty);
        set => SetValue(IsTorchOnProperty, value);
    }

    public ICommand? DetectedCommand
    {
        get => (ICommand?)GetValue(DetectedCommandProperty);
        set => SetValue(DetectedCommandProperty, value);
    }

    private void Run(bool scanning)
    {
        if (scanning && _camera is null)
        {
            _camera = new CameraBarcodeReaderView
            {
                Options = new BarcodeReaderOptions { Formats = BarcodeFormat.QrCode | BarcodeFormat.Code128, AutoRotate = true },
                IsDetecting = true,
            };
            _camera.BarcodesDetected += OnDetected;
            Content = _camera;
        }
        else if (!scanning && _camera is not null)
        {
            _camera.BarcodesDetected -= OnDetected;
            _camera.IsDetecting = false;
            Content = null;
            _camera.Handler?.DisconnectHandler();
            _camera = null;
        }
    }

    private void OnDetected(object? sender, BarcodeDetectionEventArgs e)
    {
        var value = e.Results.FirstOrDefault()?.Value;
        if (value is null) return;
        Dispatcher.Dispatch(() =>
        {
            if (DetectedCommand?.CanExecute(value) == true) DetectedCommand.Execute(value);
        });
    }
}
