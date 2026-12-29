using System.Collections.ObjectModel;
using System.Text;
using ApexPost.Branch.Models;
using ApexPost.Branch.Services;
using CommunityToolkit.Maui.Storage;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ApexPost.Branch.ViewModels;

public sealed record ConditionCount(ParcelCondition Condition, int Count);

/// <summary>Today's intakes on this device: a summary, then the same records saved as a CSV.</summary>
public sealed partial class DayReportViewModel(IntakeStore store, IFileSaver fileSaver) : ViewModelBase
{
    private DateTime _day;

    public ObservableCollection<IntakeRecord> Records { get; } = [];
    public ObservableCollection<ConditionCount> Counts { get; } = [];

    [ObservableProperty]
    public partial string Heading { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial string Totals { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial string SaveInfo { get; private set; } = string.Empty;

    [RelayCommand]
    private Task AppearingAsync() => RunAsync(() =>
    {
        _day = DateTime.Today;
        var records = store.LoadDay(_day);

        Records.Clear();
        foreach (var record in records) Records.Add(record);

        Counts.Clear();
        foreach (var condition in Enum.GetValues<ParcelCondition>())
        {
            Counts.Add(new ConditionCount(condition, records.Count(r => r.Condition == condition)));
        }

        Heading = $"{_day:dddd, d MMMM yyyy}";
        Totals = $"Received: {records.Count}. With photo: {records.Count(r => r.PhotoFile is not null)}. With location: {records.Count(r => r.Location is not null)}.";
        ExportCommand.NotifyCanExecuteChanged();
        return Task.CompletedTask;
    });

    private bool CanExport => Records.Count > 0;

    [RelayCommand(CanExecute = nameof(CanExport))]
    private Task ExportAsync(CancellationToken cancellationToken) => RunAsync(async () =>
    {
        SaveInfo = string.Empty;
        using var content = new MemoryStream(Encoding.UTF8.GetBytes(ReportExporter.ToCsv(Records)));
        var result = await fileSaver.SaveAsync(ReportExporter.FileName(_day), content, cancellationToken);
        // Closing the save dialog counts as unsuccessful too, so the message has to fit both.
        SaveInfo = result.IsSuccessful ? $"Saved to {result.FilePath}" : "The report was not saved.";
    });
}
