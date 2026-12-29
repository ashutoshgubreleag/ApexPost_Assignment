# Week 9 plan: Branch Operations Toolkit

Extends `ApexPost.Branch` (Weeks 7-8). No API changes. Work happens on `week9-branch-ops`, cut from `origin/main` (which already contains Weeks 7-8; local `main` is 12 commits behind), and merges back by pull request.

## 1. Where the app stands

| Area | Today | Week 9 needs |
|---|---|---|
| MVVM | Hand-written `Mvvm/` classes, `ViewModelBase` | Toolkit source generators |
| Bindings | Reflection bindings, no `x:DataType` | Compiled everywhere, XC0022/XC0025 as errors |
| Navigation | `Nav.PushAsync(new Page(new ViewModel(...)))` | Registered routes and query parameters |
| Services | `App.Instance.Data` passed by hand | Dependency injection, so routes can build pages |
| Theme | Light/dark `Switch`, not remembered | Light, Dark, System, stored in `Preferences` |
| Refresh events | Static `DataEvents` | `WeakReferenceMessenger`, because route pages are created repeatedly and static subscribers would pile up |
| Android manifest | Internet and network state only | Camera, location, vibrate |

## 2. Things that would bite late

1. **A real phone cannot reach the API.** `Platforms/Android/PlatformInfo.cs` uses `10.0.2.2`, which only works on the emulator. Fix: on a physical device use `http://127.0.0.1:5253/` and run `adb reverse tcp:5253 tcp:5253`. The API launch profile stays as it is.
2. **Package versions.** `CommunityToolkit.Maui` 17 and 18 target .NET 11. Use **16.0.0** (needs MAUI 10.0.90 or later; 10.0.110 is installed).
3. **The trainer's code is not a tracking number.** The scanner must always show the decoded value, and navigate only when it matches `APX-` + 8 digits.
4. **Cameras report the same code many times a second.** Ignore a repeat of the same value for about 2 seconds, or bag mode floods with false duplicates.
5. **Cancel would look like a network failure.** `GuardAsync` turns every `TaskCanceledException` into "Can't reach the server". It must let a user's cancellation through, and `CreateShipmentAsync` needs a `CancellationToken` (in both service implementations).
6. **Bindings with `Source=`** (`x:Reference`, `RelativeSource`) in the existing controls need their own `x:DataType`, or XC0025 fails the build.

## 3. Packages

| Package | Version | Use |
|---|---|---|
| `CommunityToolkit.Mvvm` | 8.4.2 | MVVM, messenger |
| `CommunityToolkit.Maui` | 16.0.0 | Behaviors, converters, `FileSaver` |
| D1, option A: `ZXing.Net.Maui.Controls` | 0.10.4 | Scan and generate (one package) |
| D1, option B: `BarcodeScanning.Native.Maui` + `QRCoder` | 3.1.0 + 1.10.0 | Scan + generate. QRCoder makes QR only, so Code 128 would need our own drawing code |

Nothing else is added. `Microsoft.Maui.Controls`, logging and the `ApexPost.Client` reference are already there.

## 4. Design

### 4.1 Structure (new folders and files)

```
Messages/        ShipmentsChangedMessage
Models/          DispatchBag, IntakeRecord, Branch, CsvRow
Services/        Permission, Scan (feedback), Location, Photo, IntakeStore,
                 CsvShipmentParser, BranchCatalog, ReportExporter, AppSettings
ViewModels/      Scanner, Intake, DispatchBag, BagSummary, Label, CsvImport, BranchFinder, DayReport
Views/           one page per new ViewModel
Controls/        ScannerView (wraps the barcode library), LabelView
Behaviors/       TrackingNumberBehavior, NumericRangeBehavior
Converters/      one file per converter
Resources/Styles/  Colors, Styles, LightTheme, DarkTheme
Resources/Raw/   branches.json (8+ branches)
samples/         shipments.csv
```

Only `ScannerView` and `LabelView` know the barcode library, so D1 can be tried both ways and changed cheaply.

### 4.2 Routes

| Route | Parameters | Reached from |
|---|---|---|
| `shipment-details` | `trackingNumber` | List, scanner, CSV result |
| `shipment-edit` | `trackingNumber`, `mode=new\|edit` | Details (edit), scanner ("Create shipment") |
| `scanner` | `purpose=find\|intake\|bag`; `bag` object in bag mode | Bottom bar, intake, dispatch bag |
| `intake` | `trackingNumber` | Details |
| `dispatch-bag` | none | Flyout |
| `bag-summary` | `bag` (`DispatchBag` object) | Dispatch bag |
| `label` | `trackingNumber` | Details |
| `csv-import` | none | Flyout |
| `branch-finder` | none | Flyout |
| `day-report` | none | Flyout |

- ViewModels use `IQueryAttributable`. Return with `..`; after creating from a scan, use `../shipment-details?...` to replace the edit page.
- Sign-in stays outside Shell. Pages receive **services** through DI; no navigation data goes through constructors.
- Flyout entries for the new areas navigate to registered routes. The four existing sections stay as they are.
- Bottom bar gains **Scan** (`scanner?purpose=find`).

**Bag mode and "return a result":** popping after every scan would restart the camera each time. The plan is that the scanner stays open, adds to the `DispatchBag` it was given, shows the count, and returns the result with `..` on **Done**. Worth confirming with the trainer.

### 4.3 MVVM

`ViewModelBase : ObservableObject` keeps `IsBusy`, `ErrorMessage`, `CanRetry` and `RunAsync`, rewritten with `[ObservableProperty]`. Use partial properties (not fields) for WinUI compatibility. Commands use `[RelayCommand]` with `CanExecute` and `AllowConcurrentExecutions = false`; CSV import also uses `IncludeCancelCommand`. `Mvvm/` is then deleted.

### 4.4 Converters, behaviors, formatting

- Own: photo path to image (with placeholder), coordinates to text, metres to "850 m / 2.4 km", CSV row state to colour, bag fill to warning colour.
- Toolkit: `InvertedBoolConverter` and `IsStringNotNullOrEmptyConverter` replace the two hand-written equivalents.
- Behaviors: Toolkit `EventToCommandBehavior` (page appearing, list selection); own `TrackingNumberBehavior` and `NumericRangeBehavior` (weight 0.1 to 70).
- `StringFormat` for weight, local date and time, coordinates, distance and "7 of 12 imported". Dates are converted to local time first.

### 4.5 Themes

Move the two theme files into `Resources/Styles`. Settings offers System, Light, Dark; System sets `UserAppTheme = Unspecified` and follows `RequestedThemeChanged`. Spacing, sizes and radius are `StaticResource`; all theme colours are `DynamicResource`. New platform style (`OnPlatform`) and handler customisation go on one new control, the notes `Editor` or the import `ProgressBar`.

### 4.6 Device features

One `PermissionService` returns Granted, Denied or DeniedPermanently, asks only at the moment of use, and offers **Open settings** (`AppInfo.ShowSettingsUI`).

- Android manifest: `CAMERA`, fine and coarse location, `VIBRATE`, camera feature not required, the `IMAGE_CAPTURE` query for `MediaPicker`, storage permissions capped at API 32.
- Windows manifest: `webcam` and `location`. The app is unpackaged, so note in the design doc that Windows settings, not the manifest, control access.

| Feature | Windows fallback (provisional, D8) |
|---|---|
| Scanner | Manual entry |
| Camera | Pick an existing photo, or "not available" |
| GPS | Try location; on failure say so and save without it, or pick a branch as origin |
| File pick and save | Native dialogs work |

Vibration is Android only.

### 4.7 Local data and API gaps

Intake records are JSON under `AppDataDirectory/intake`, photos under `AppDataDirectory/photos`. The API has no photo upload, intake record, location, branch list, dispatch bag, bulk lookup or date filter; record each in `WEEK9-DESIGN.md`.

## 5. Order of work

Each step ends with a build on both targets and one or more small commits.

| # | Step | Done when | Marks |
|---|---|---|---|
| 0 | Branch, packages, phone connection, barcode trial on the phone | Phone lists shipments; D1 numbers taken | D1 input |
| 1 | DI and Toolkit MVVM migration | Week 8 screens behave as before; `Mvvm/` gone | C |
| 2 | `x:DataType` everywhere, warnings as errors, converters | Clean build with XC0022/XC0025 as errors | A |
| 3 | Routes and messenger | No page constructed by hand inside Shell | B |
| 4 | Dictionaries and three theme modes | Mode survives restart; System follows the phone live | E |
| 5 | Permission service and manifests | Deny and deny-permanently paths show Open settings | D |
| 6 | UC4 label (first, so there are codes to scan) | Phone reads both codes off the laptop screen | D 3 |
| 7 | UC1 scanner and behaviors | Find, create-if-missing, torch, manual entry | D 4, F |
| 8 | UC2 intake | Photo, condition, notes, GPS; shown on details | D 6 |
| 9 | UC3 dispatch bag and summary | Duplicates and unknowns rejected with feedback; limit enforced | D 5, F |
| 10 | UC5 CSV import and sample file | Preview grouped; progress, cancel, 400 and 409 per row | D 5 |
| 11 | UC6 branch finder | 8+ branches sorted by distance | D 4 |
| 12 | UC7 report | Summary, then CSV saved with `FileSaver` | D 3 |
| 13 | Windows pass and theme check on every page | Every device feature degrades without a crash | D, F |
| 14 | README, `WEEK9-DESIGN.md`, AI note, screenshots, recording, pull request | Checklist in section 7 complete | H |

## 6. Decisions (yours)

`DECISIONS.md` must be written by you, without AI, from your own measurements. Please do not copy wording from this plan into it. The app will help you measure by showing decode time, photo size before and after compression, and GPS fix time with accuracy, so your screenshots carry the numbers. Defaults such as bag limit, photo size, GPS accuracy and timeout, and CSV row limit live in one `AppSettings` class, to be set once you have measured.

| # | What to measure or observe |
|---|---|
| D1 | Decode time, 3 tries, screen and paper; Windows support |
| D2 | Same photo at full and chosen size; storage and deletion rule |
| D3 | Fix time and accuracy, Medium and High, 3 tries, indoors and outdoors |
| D4 | Screens for one refusal and permanent refusal |
| D5 | Sample import result; stop or continue; row limit |
| D6 | Where you pass an object and where an ID |
| D7 | Bag limit, behaviour at the limit, unknown numbers, duplicates |
| D8 | Each of the four features on Windows |

## 7. Evidence only you can produce

- [ ] `DECISIONS.md` (D1 to D8)
- [ ] Signed one-line-per-decision page, photographed through UC2, saved as `docs/week9/decisions-handwritten.jpg`
- [ ] A label from your laptop scanned on your phone, status bar visible
- [ ] Handwritten parcel label (name, date, "ApexPost Week 9") received through UC2 with photo and GPS
- [ ] Trainer's personal code turned into a QR code and scanned
- [ ] 60-90 second recording: scan, details, intake, details, then a 3-scan bag and summary
- [ ] Screenshots of permission denials and measurements (Claude can capture general screens from the emulator and Windows)

## 8. Needed before step 0

- A physical Android phone with USB debugging (none was connected when this was written; the `ApexPostPixel` emulator exists).
- The due date, and the trainer's personal code when it arrives.
- D1: whether to try both barcode libraries on the phone first (recommended) or go straight to one.
