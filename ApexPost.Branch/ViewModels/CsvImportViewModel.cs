using System.Collections.ObjectModel;
using ApexPost.Branch.Messages;
using ApexPost.Branch.Models;
using ApexPost.Branch.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;

namespace ApexPost.Branch.ViewModels;

/// <summary>Pick a file, preview its rows, then create the valid ones one at a time with progress and Cancel.</summary>
public sealed partial class CsvImportViewModel(IShipmentDataService data) : ViewModelBase
{
    private static readonly FilePickerFileType CsvFiles = new(new Dictionary<DevicePlatform, IEnumerable<string>>
    {
        // Android goes by MIME type, and file apps do not agree on the one for CSV.
        [DevicePlatform.Android] = ["text/csv", "text/comma-separated-values", "application/csv"],
        [DevicePlatform.WinUI] = [".csv"],
    });

    private List<CsvRow> _rows = [];

    public ObservableCollection<CsvRowGroup> Groups { get; } = [];

    [ObservableProperty]
    public partial string FileName { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial string ProgressText { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial double Progress { get; private set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(PickCommand))]
    public partial bool IsImporting { get; private set; }

    private bool CanPick() => !IsImporting;
    private bool CanImport() => _rows.Any(r => r.State == CsvRowState.Ready);

    [RelayCommand(CanExecute = nameof(CanPick))]
    private async Task PickAsync()
    {
        ErrorMessage = string.Empty;
        try
        {
            var file = await FilePicker.Default.PickAsync(new PickOptions { PickerTitle = "Choose a CSV file", FileTypes = CsvFiles });
            if (file is null) return;

            using var stream = await file.OpenReadAsync();
            using var reader = new StreamReader(stream);
            var rows = CsvShipmentParser.Parse(await reader.ReadToEndAsync(), AppSettings.MaxCsvRows);
            Show(file.FileName, rows);
        }
        catch (CsvFileException exception)
        {
            Show(string.Empty, []);
            ErrorMessage = exception.Message;
        }
        catch (Exception exception)
        {
            System.Diagnostics.Debug.WriteLine(exception);
            Show(string.Empty, []);
            ErrorMessage = "That file could not be read.";
        }
    }

    [RelayCommand(CanExecute = nameof(CanImport), IncludeCancelCommand = true)]
    private async Task ImportAsync(CancellationToken cancellationToken)
    {
        var pending = _rows.Where(r => r.State == CsvRowState.Ready).ToList();
        var done = 0;
        var created = 0;
        IsImporting = true;
        ErrorMessage = string.Empty;
        Report();
        try
        {
            foreach (var row in pending)
            {
                if (cancellationToken.IsCancellationRequested) break;
                row.State = CsvRowState.Sending;
                row.Detail = "Sending…";
                try
                {
                    await data.CreateShipmentAsync(row.Shipment, cancellationToken);
                    row.State = CsvRowState.Created;
                    row.Detail = "Created.";
                    created++;
                }
                catch (OperationCanceledException)
                {
                    // The request had left: the server may or may not have saved it.
                    row.State = CsvRowState.Failed;
                    row.Detail = "Cancelled while sending. Check the shipment list before importing it again.";
                    break;
                }
                catch (ApiProblem problem)
                {
                    row.State = CsvRowState.Failed;
                    row.Detail = Describe(problem);
                    // A refused row does not stop the others; a lost server or session would fail them all.
                    if (problem.Status is 0 or 401 or 403 or 429)
                    {
                        ErrorMessage = $"Import stopped: {ApiErrorMapper.Describe(problem)}";
                        break;
                    }
                }

                done++;
                Report();
            }

            var unsent = pending.Count(r => r.State == CsvRowState.Ready);
            if (unsent > 0) ProgressText += $". {unsent} not sent";
        }
        finally
        {
            IsImporting = false;
            ImportCommand.NotifyCanExecuteChanged();
            if (created > 0) WeakReferenceMessenger.Default.Send(new ShipmentsChangedMessage());
        }

        void Report()
        {
            Progress = pending.Count == 0 ? 0 : (double)done / pending.Count;
            ProgressText = $"{created} of {pending.Count} imported";
        }
    }

    private static string Describe(ApiProblem problem) => problem.Status switch
    {
        400 when problem.FieldErrors.Count > 0 => "400: " + string.Join(" ", problem.FieldErrors.SelectMany(f => f.Value)),
        409 => "409: " + problem.Message,
        _ => ApiErrorMapper.Describe(problem),
    };

    private void Show(string fileName, List<CsvRow> rows)
    {
        FileName = fileName;
        _rows = rows;
        Progress = 0;
        ProgressText = string.Empty;
        Groups.Clear();
        // Invalid rows first: they are what the user has to act on. An empty group is left out so the EmptyView can show.
        var invalid = rows.Where(r => r.State == CsvRowState.Invalid).ToList();
        var valid = rows.Where(r => r.State != CsvRowState.Invalid).ToList();
        if (invalid.Count > 0) Groups.Add(new CsvRowGroup("Invalid", invalid));
        if (valid.Count > 0) Groups.Add(new CsvRowGroup("Valid", valid));
        ImportCommand.NotifyCanExecuteChanged();
    }
}
