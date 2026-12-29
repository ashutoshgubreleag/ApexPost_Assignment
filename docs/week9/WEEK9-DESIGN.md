# Week 9 design: Branch Operations Toolkit

Extends `ApexPost.Branch` from Weeks 7 and 8. The API is unchanged. My decisions and measurements are in `DECISIONS.md`; this file describes how the app is built.

## 1. Routes

The flyout sections (`dashboard`, `shipments`, `newshipment`, `settings`) are declared in `AppShell.xaml`. Everything else is a registered route (`Services/Routes.cs`), and its page comes from the container.

| Route | Page | Parameters | Who navigates there |
|---|---|---|---|
| `shipment-details` | `ShipmentDetailsPage` | `trackingNumber` | Shipment list, scanner (find) |
| `shipment-edit` | `ShipmentEditPage` | `trackingNumber`, `mode=new\|edit` | Details (Edit), scanner ("Create shipment") |
| `label` | `LabelPage` | `trackingNumber` | Details |
| `intake` | `IntakePage` | `trackingNumber` | Details ("Receive at counter") |
| `scanner` | `ScannerPage` | `purpose=find\|intake\|bag`, `bag` | Bottom bar, intake, dispatch bag |
| `dispatch-bag` | `DispatchBagPage` | none | Flyout |
| `bag-summary` | `BagSummaryPage` | `bag` | Dispatch bag (Close bag) |
| `csv-import` | `CsvImportPage` | none | Flyout |
| `branch-finder` | `BranchFinderPage` | none | Flyout |
| `day-report` | `DayReportPage` | none | Flyout |

The scanner returns its result with `..`, adding `scanned` (the tracking number) and the `purpose` it was opened with, so the receiving page knows whether the result is meant for it.

## 2. Passing a complex object

The dispatch bag is passed as an object in Shell's query dictionary: `DispatchBagViewModel` sends its `DispatchBag` to `scanner` and `bag-summary` under the key `bag`, and each receives it through `IQueryAttributable`. It is the same instance, so parcels added on the scanner page are already in the bag page's list. The bag also carries its start and end times and the number of duplicates rejected, which the summary shows.

A relative `../` route replaces the current page: after a shipment is created from a scan that found nothing, `../shipment-details?trackingNumber=…` puts its details where the form was.

Everywhere else only the tracking number is passed and the page reads the shipment from the API, so it never shows a stale copy.

`DispatchBagViewModel` is the one singleton ViewModel, because the bag has to outlive its page. It is emptied at sign-out.

## 3. Toolkit MVVM migration

The hand-written `Mvvm/` classes (`ObservableObject`, `RelayCommand`, `AsyncRelayCommand`) are deleted. ViewModels use `CommunityToolkit.Mvvm` source generators, and services come from dependency injection.

`SignInViewModel`, before:

```csharp
public sealed class SignInViewModel : ViewModelBase
{
    private readonly IShipmentDataService _data;
    private string _userName = string.Empty;

    public SignInViewModel(IShipmentDataService data, string? message = null)
    {
        _data = data;
        SignInCommand = Command(SignInAsync, CanSignIn);
        // ...
    }

    public string UserName
    {
        get => _userName;
        set
        {
            if (SetProperty(ref _userName, value)) SignInCommand.RaiseCanExecuteChanged();
        }
    }

    public AsyncRelayCommand SignInCommand { get; }

    private async Task SignInAsync()
    {
        await _data.SignInAsync(UserName.Trim(), Password);
        App.Instance.ShowMain();
    }
}
```

After:

```csharp
public sealed partial class SignInViewModel(IShipmentDataService data) : ViewModelBase
{
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SignInCommand))]
    public partial string UserName { get; set; } = string.Empty;

    [RelayCommand(CanExecute = nameof(CanSignIn))]
    private Task SignInAsync() => RunAsync(async () =>
    {
        await data.SignInAsync(UserName.Trim(), Password);
        App.Instance.ShowMain();
    });
}
```

Partial properties are used instead of annotated fields because they are WinRT-compatible on Windows. `ViewModelBase.RunAsync` sets `IsBusy` and turns an API failure into a message, so an exception never escapes a command.

`WeakReferenceMessenger` replaces the static events. Route pages are created every time they are opened, and static subscribers would have piled up.

All bindings are compiled (`x:DataType`); XC0022 and XC0025 are errors in the project file.

## 4. Converters, behaviors and formatting

| Converter | Use |
|---|---|
| `StatusToColor`, `StatusToText` | Shipment status badge |
| `BagFillToColor` | Bag progress bar: warning from 80%, danger when full |
| `CsvStateToColor` | Colour of a CSV row's message |
| `PhotoPathToImage` | Photo, or a placeholder when there is none |
| `CoordinatesToText` | `18.52040° N, 73.85670° E (±12 m)` |
| `MetresToText` | `850 m` or `2.4 km` |
| Toolkit `InvertedBoolConverter`, `IsStringNotNullOrWhiteSpaceConverter` | Visibility and enabled state |

| Behavior | What it does |
|---|---|
| `TrackingNumberBehavior` (own) | Upper-cases, accepts only what can still become `APX-` and 8 digits, reports `IsValid` |
| `NumericRangeBehavior` (own) | Marks the weight field outside its range; the API still validates |
| Toolkit `EventToCommandBehavior` | Page appearing and disappearing to commands |

`StringFormat` is used for weights, dates, times, coordinates, phone and opening hours.

## 5. Use cases, permissions and Windows

`PermissionService` asks only at the moment of use and returns Granted, Denied or DeniedPermanently. When access is refused it explains why the app needs it and offers **Open settings** (`AppInfo.ShowSettingsUI`). Android decides "permanently" from `ShouldShowRationale`; Windows never prompts again from inside the app, so a refusal there counts as permanent.

| Use case | Permission flow (Android) | When refused | On Windows |
|---|---|---|---|
| UC1 Scan | Camera, when the scanner opens | Type the number; **Start camera** asks again | No camera scanning: the page says so and takes a typed number |
| UC2 Intake, photo | Camera, on **Take photo** | **Choose photo** still works (system picker) | **Take photo** opens the Windows Camera app; **Choose photo** opens a file dialog |
| UC2 Intake, location | Location, on **Get location** | Save without a location | Uses Windows location; on failure, save without it |
| UC3 Dispatch bag | Camera, through the scanner | Type the number | Type the number |
| UC4 Label | None | n/a | Same label |
| UC5 CSV import | None (system file picker) | n/a | Native file dialog |
| UC6 Branch finder | Location, when the page opens | Branches listed by name | Uses the PC's position |
| UC7 Day report | None (`FileSaver`) | Cancelling says the report was not saved | Native save dialog |

Vibration runs on Android only.

**Scanner.** A repeat of the same code within 2 seconds is ignored in bag mode. A code that is not a tracking number is shown as read and scanning goes on. In bag mode the scanner stays open, shows a running count, and returns on **Done**, so the camera is not restarted for every parcel. A border colour and a vibration mark an accepted or rejected read.

**Barcode drawing.** The label uses the barcode library's encoder but draws the result itself (`Controls/BarcodeImage.cs`). The library's generator view threw on Windows (`Unable to expand length of this stream beyond its capacity`, from its bitmap renderer).

**Local data.** Intake records are one JSON file per shipment under `AppDataDirectory/intake`; reduced photos are under `AppDataDirectory/photos`. Limits are in `Services/AppSettings.cs`.

## 6. Theme system

| File | Holds |
|---|---|
| `Resources/Styles/Colors.xaml` | Colours that do not change with the theme |
| `Resources/Styles/Styles.xaml` | Sizes, spacing, implicit and keyed styles |
| `Resources/Styles/LightTheme.xaml`, `DarkTheme.xaml` | The same keys with light and dark values |

- Fixed values are `StaticResource`; anything that follows the theme is `DynamicResource`.
- Settings offers System, Light and Dark. `ThemeService` stores the choice in `Preferences`, sets `UserAppTheme` and swaps the theme dictionary. System sets `Unspecified` and follows `RequestedThemeChanged`.
- Implicit styles cover the common controls. `BasedOn` chains the button variants from `BaseButton`.
- `AppThemeBinding`: the activity indicator's colour.
- `OnPlatform`: font sizes, button shape, padding, card radius, and the height of the new `NotesEditor`.
- Handler customisation added this week: `NotesEditor` (rounded fill on Android; rounded corners and spell check on Windows).
- The shipment label stays black on white in both themes, so it scans and prints.

## 7. API gaps

The API was not changed. What it lacks, and what the app does instead:

| Missing from the API | What the app does |
|---|---|
| Photo upload | Photo stays on the device |
| Intake record (condition, notes, location) | Saved on the device; another device cannot see it |
| Branch list | `Resources/Raw/branches.json` ships in the app |
| Dispatch bag | Held in memory; lost when the app closes |
| Bulk lookup or bulk create | One request per parcel or CSV row |
| Date filter on shipments | The day report is built from the device's intake records |

## 8. Screenshots

Android emulator, unless the name starts with `windows-`.

| Use case | Files |
|---|---|
| UC1 Scan | `scanner-light`, `scanner-dark`, `scan-found`, `scan-create-shipment` |
| UC2 Intake | `intake-light`, `intake-dark`, `intake-on-shipment` |
| UC3 Dispatch bag | `bag`, `bag-scanner`, `bag-full`, `bag-summary` |
| UC4 Label | `label-light`, `label-dark` |
| UC5 CSV import | `csv-preview`, `csv-progress`, `csv-result`, `csv-409` |
| UC6 Branch finder | `branches`, `branches-dark`, `branch-details` |
| UC7 Day report | `report`, `report-saved` |
| Permissions | `permission-camera-denied`, `permission-camera-denied-permanently`, `permission-location-denied` |
| Themes | `settings-system`, `settings-light`, `settings-dark` |
| Windows | `windows-scanner`, `windows-label`, `windows-report`, `windows-settings-dark` |

### From my phone (Motorola Edge 60 Fusion, Android 15)

My development VM cannot connect to the phone, so these use a build with the app's **built-in sample data** (`InMemoryShipmentDataService`), not the API. The sample tracking numbers are `APX-10000001` onwards.

| File | Shows |
|---|---|
| `phone-label-scan.png` | The label on my laptop screen scanned by the phone. A frame from a screen recording; browser tabs are blacked out |
| `phone-shipment-before-intake.webp` | Shipment details before intake |
| `phone-intake-on-shipment.webp` | Saved intake with location. The attached photo is a screenshot of a label, not a photo of a parcel |
| `phone-d1-timings.webp` | Barcode trial app timings for decision D1 (a separate trial app, not the sample-data build) |

## 9. AI usage note

Tool: Claude Code (Anthropic).

Used for: the implementation plan, the C# and XAML, the barcode trial app, running the builds, driving the emulator and the Windows app, most screenshots, and drafting this document, the plan and the README section.

What I changed and who did what: the code implementation was done by Claude Code. I decided what to do and gave the instructions.
