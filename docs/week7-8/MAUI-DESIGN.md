# ApexPost Branch App: MAUI design (Weeks 7 and 8)

`ApexPost.Branch` is a .NET MAUI app (Android and Windows, .NET 10) that branch staff use on top of the ApexPost API (v2).
The app holds no data and adds no business rules: the API decides, the app shows.

Branch: `week7-8-maui`. Plan: [WEEK7-8-PLAN.md](WEEK7-8-PLAN.md). Screenshots: this folder.

---

## 1. Project structure

```
ApexPost.Branch/
  ApexPost.Branch.csproj     TargetFrameworks net10.0-android; net10.0-windows10.0.19041.0. References ApexPost.Client only.
  App.xaml(.cs)              merges Colors, Styles and the active theme; creates the data service ONCE; owns the window root
  AppShell.xaml(.cs)         flyout (header + FlyoutItems with routes)
  MauiProgram.cs             fonts and HandlerCustomizations.Apply()
  HandlerCustomizations.cs   shared declaration; Platforms/Android and Platforms/Windows supply the bodies
  Models/                    Shipment, Scan, ShipmentPage, ShipmentSummary, UserSession, ShipmentStatus (+ display text and colours)
  Services/                  IShipmentDataService, InMemoryShipmentDataService (Week 7), ApiShipmentDataService (Week 8),
                             ApiProblem + ApiErrorMapper, IPlatformInfo, ThemeService, Nav (Shell wrapper), AppConstants
  Mvvm/                      ObservableObject, RelayCommand, AsyncRelayCommand   (written for this project, no MVVM library)
  ViewModels/                one per screen + ViewModelBase, StatusChip, BottomBarViewModel, ShellViewModel
  Views/                     SignIn, Dashboard, ShipmentList, ShipmentDetails, ShipmentEdit, Settings (XAML + 3-line code-behind)
  Controls/                  StatusBadge, StatCard, FloatingBottomBar, OverviewView, ScanHistoryView (ContentViews)
  Converters/, MarkupExtensions/
  Resources/                 AppIcon, Splash, Fonts, Images, Styles (Colors, Styles), Themes (Light, Dark)
  Platforms/Android|Windows  PlatformInfo (API address), handler customisations, Android manifest
```

**Single project, two targets.** One csproj multi-targets Android and Windows and shares every page, style and image. Anything that
must differ lives under `Platforms/` and is compiled only for that target.

**Platform abstraction (multi-targeting).** `IPlatformInfo.ApiBaseAddress` is implemented twice with the same class name and namespace:
`Platforms/Windows/PlatformInfo.cs` returns `https://localhost:7153/` and `Platforms/Android/PlatformInfo.cs` returns `http://10.0.2.2:5253/`
(the emulator reaches the PC through 10.0.2.2 and does not trust the development certificate, so plain http, Development only).
Shared code just calls `new PlatformInfo()`; no `#if` is needed. The base address is therefore set in one place per platform.
`HandlerCustomizations` uses the same trick with a `partial` method. The Android manifest sets `usesCleartextTraffic` for the http address.

---

## 2. How a MAUI control reaches the screen: handlers

A MAUI control such as `Entry` is only a cross-platform description (properties, events, bindings). It draws nothing itself.
Each control has a **handler**; the handler creates the **native view** and keeps it in step with the control.

```
XAML  <Entry Text="{Binding UserName}" />
        │  creates
        ▼
Microsoft.Maui.Controls.Entry        (virtual view: cross-platform properties and events)
        │  MAUI looks up the handler for the type at startup
        ▼
Microsoft.Maui.Handlers.EntryHandler (one class per control; owns a PropertyMapper and a CommandMapper)
        │  CreatePlatformView()
        ▼
Android: AndroidX AppCompatEditText (EditText)      Windows: Microsoft.UI.Xaml.Controls.TextBox
```

- **Virtual → native.** When `Entry.Text` or `TextColor` changes, the handler's **PropertyMapper** has an entry for it
  (`"Text"` → `MapText`) that copies the value to `EditText.Text` or `TextBox.Text`. Commands (for example `Focus`) go through the **CommandMapper**.
- **Native → virtual.** The handler subscribes to native events (`TextChanged`) and pushes the value back into `Entry.Text`, which is what makes two-way binding work.
- **Customising.** Because the mappers are plain dictionaries, app code can add or wrap a mapping (`AppendToMapping`, `ModifyMapping`) and touch
  `handler.PlatformView` (the native type). That is how section 5 changes the native views without writing a custom control.

---

## 3. XAML decisions

- **XAML compilation (XamlC) is on.** `<MauiXamlInflator>XamlC</MauiXamlInflator>` in the csproj, and each resource file has `<?xaml-comp compile="true" ?>`.
  XamlC compiles XAML to IL at build time instead of parsing it at runtime. Gains: errors (a wrong property name, a missing `x:Name` target or event handler) fail the **build**
  instead of crashing the first time the page opens; pages load faster (no runtime XML parsing and reflection); smaller risk of trimming problems.
- **Hierarchy.** Page → layout → controls; `x:Class` ties each XAML file to its partial class, `x:Name` is used only for visual access, and namespaces are declared with
  `xmlns:controls="clr-namespace:ApexPost.Branch.Controls"` (and `ext`, `svc`, `models`, `conv`, `themes`).
- **Property-element syntax and attached properties:** `Border.StrokeShape`, `CollectionView.EmptyView`, `Button.Triggers`; `Grid.Row`, `Grid.Column`, `Grid.ColumnSpan`, `AbsoluteLayout.LayoutBounds`, `FlexLayout.Shrink`, `BindableLayout.ItemsSource`.
- **Markup extensions used**

  | Extension | Where |
  |---|---|
  | `{StaticResource}` | brand colours, styles, `OnPlatform` sizes |
  | `{DynamicResource}` | every theme colour (`PageBackground`, `CardBackground`, `TextPrimary`...) so the theme can change at runtime |
  | `{Binding}` with `StringFormat` | weight `{0:0.00} kg`, dates |
  | `{Binding}` with a converter | `StatusToText`, `IsNotEmpty` (error labels), `InvertedBool` (tracking number locked on edit) |
  | `{x:Static}` | `AppConstants.AppName`, `AppConstants.Cities` (Picker source) |
  | `{OnPlatform}` | font size, button corner radius and padding, page padding, card radius (Styles.xaml) |
  | `{OnIdiom}` | dashboard card cells, flyout behaviour, content column width |
  | **`{ext:StatusColor Delivered}`** (custom) | `StatusColorExtension : IMarkupExtension<Color>`: gives the filter chips and stat cards the same colours as the badges |

- **Resources and styles.** `Resources/Styles/Colors.xaml` (brand and status colours), `Styles.xaml` (implicit styles for `ContentPage`, `Label`, `Entry`, `Picker`, `Button`, `NavigationPage`;
  explicit styles `Heading`, `Subtle`, `FieldLabel`, `ErrorLabel`, `Card`, `ContentColumn`...). **BasedOn chain:** `BaseButton` ← implicit `Button`;
  `BaseButton` ← `SecondaryButton` ← `ChipButton`; `BaseButton` ← `DangerButton` / `BarButton` / `FabButton`; `Subtle` ← `FieldLabel`.
- **Light and dark themes at runtime.** `Resources/Themes/LightTheme.xaml` and `DarkTheme.xaml` define the same keys. `ThemeService.Apply(bool dark)` swaps the merged dictionary and sets
  `UserAppTheme`; because the XAML only uses `DynamicResource` for those keys, every page repaints at once. Settings has the switch.

---

## 4. Layout choice per screen

| Screen | Layouts | Why |
|---|---|---|
| Sign-in | `Grid` (centres) + `VerticalStackLayout` | a short vertical form; the Grid keeps it centred and `ContentColumn` limits the width on desktop |
| Dashboard | `Grid` (stat cards), `FlexLayout` (quick actions), `ScrollView` | cards sit in fixed cells (2x2 on a phone, 1x4 on desktop through `OnIdiom`); action buttons wrap when narrow |
| Shipments list | `Grid` (rows: search, chips, list, paging), `FlexLayout` (chips), `AbsoluteLayout` (floating "+"), `CollectionView` in a `*` row (the `AbsoluteLayout` wraps only the list) | chips wrap on a phone; the "+" must float over the list; the list gets the remaining height and is **not** nested in a ScrollView |
| Shipment details | `Grid` (header, tab buttons, host), `Grid` label/value table, `ScrollView` (Overview), `CollectionView` (Scan history) | label/value pairs align in columns; each tab owns its scrolling |
| Create / edit | `ScrollView` > `VerticalStackLayout`, `Grid` (city + weight), `HorizontalStackLayout` (buttons) | long form needs scrolling; two short fields share a row; buttons sit in a row |
| Settings | `VerticalStackLayout` of `Border` cards with `Grid` rows | simple label/value rows |
| Bottom bar | `Grid` of three equal columns in a `Border` | equal-width tabs |
| Flyout header | `Grid` | stacked name and role |

**Phone and desktop.** `ContentColumn` (`OnIdiom`) fills the width on a phone and is a 680 px column on desktop; the flyout is `Flyout` on a phone and `Locked` (permanent side menu) on desktop;
dashboard cards change cells through `OnIdiom`; `OnPlatform` changes padding, font size and corner radius per OS.

---

## 5. Handler customisations (three, through the mappers)

| # | Where | What and why |
|---|---|---|
| 1 | `Entry`, Android (`ModifyMapping("Background")`) | The native `EditText` draws a thin underline. The background is replaced with a filled, rounded `GradientDrawable` in the entry's own colour (re-applied when the theme changes). |
| 1 | `Entry`, Windows (`AppendToMapping`) | The WinUI `TextBox` has square corners: round them (6) and use a hairline border and padding. |
| 2 | `Button`, Android | Material buttons lift with a shadow and state animator, and the theme can upper-case text: make them flat (`StateListAnimator = null`, `Elevation = 0`, `SetAllCaps(false)`). |
| 2 | `Button`, Windows | Semi-bold text and system focus visuals for keyboard users. |
| 3 | `Picker`, Windows (`Title` and `TitleColor` mappings) | The WinUI `ComboBox` draws `Title` as a header above the box even after a choice is made: move it inside as placeholder text. |

Plus the **visible Android/Windows differences** from `OnPlatform` in `Styles.xaml`: button corner radius (24 vs 6), body font size (16 vs 14), page padding (16 vs 28,20), card radius (18 vs 8).

---

## 6. MVVM structure

```
View (XAML page)  ──binding / commands──▶  ViewModel  ──awaits──▶  IShipmentDataService  ──▶  ApexPost.Client  ──HTTPS──▶  ApexPost API
 InitializeComponent                        state, validation,        ApiShipmentDataService     (NSwag typed client +       JWT, roles,
 + BindingContext only                      IsBusy, commands          (or InMemory…)             ApexPostAuthClient)         validation
```

- Views are XAML plus `InitializeComponent()` and `BindingContext = ...`. Tabs, triggers and badges are XAML (`DataTrigger`) or purely visual control code.
- `ObservableObject` (`SetProperty`, `[CallerMemberName]`), `RelayCommand` and `AsyncRelayCommand` (CanExecute, `CanExecuteChanged`, `RaiseCanExecuteChanged`) are in `Mvvm/`.
  No MVVM NuGet package is referenced.
- `AsyncRelayCommand` **cannot run twice at once** (`CanExecute` is false while it runs), so a double tap creates one shipment. Unexpected exceptions are caught and shown as a message.
- `ViewModelBase.RunAsync` sets `IsBusy`, clears the error, and turns an `ApiProblem` into `ErrorMessage` through `ApiErrorMapper`.
- Sign-in and Save use `CanExecute` for simple validation (required fields); the API stays the judge and its 400 messages are shown next to the fields.
- Lists are `ObservableCollection`; bindings are one-way for display and two-way for inputs (`Text`, `SelectedItem`, `IsToggled`).
- List taps use `CollectionView.SelectionChangedCommand` + `SelectionChangedCommandParameter`, never a code-behind event.
- The data service is created once in `App.CreateDataService` and passed to ViewModels through constructors. Switching `InMemoryShipmentDataService` ↔ `ApiShipmentDataService` is that one line.

---

## 7. Navigation map

| Screen | Mechanism | Route / how |
|---|---|---|
| Sign-in | window root (before Shell) | app start; `App.ShowSignIn` on sign-out or 401 |
| Dashboard | **flyout** + **bottom bar** | `//dashboard` |
| Shipments | **flyout** + **bottom bar** | `//shipments` |
| New Shipment | **flyout** (also "+" and Dashboard quick action) | `//newshipment` |
| Settings | **flyout** + **bottom bar** | `//settings` |
| Shipment details | **stack**: `Navigation.PushAsync(new ShipmentDetailsPage(new ShipmentDetailsViewModel(data, shipment)))` | from the list; the shipment travels through the constructor |
| Edit shipment | **stack**: `PushAsync` from details; `PopAsync` after save, `PopToRootAsync` after delete | constructor passing |
| Overview / Scan history | **content switching** | two `ContentView`s in one host cell; buttons flip `IsOverview` |

- After sign-in the window root becomes `AppShell`; sign-out or any 401 sets the root back to the sign-in page ("Session expired" for a 401).
  Shell is never wrapped in a `NavigationPage`.
- Route strings in code (`//shipments`) match the `FlyoutItem` `Route` values exactly.
- `FloatingBottomBar` is a `ContentView` (not a Shell TabBar) with an `ActiveRoute` `BindableProperty`; the active tab is highlighted and tapping it does nothing.
- After a save or delete `DataEvents.ShipmentsChanged` makes the list, dashboard and details reload from the API.

---

## 8. Screens and the API calls they make

| Screen | Calls (v2) |
|---|---|
| Sign-in | `POST /api/auth/token` (ApexPostAuthClient); Debug only: `POST /dev/token` |
| Dashboard | `GET /api/v2/shipments?status=InTransit|Delivered|Failed&page=1&pageSize=1` (read `totalCount`) and `GET /api/v2/shipments?page=1&pageSize=50` (shipments created today) |
| Shipments list | `GET /api/v2/shipments?status=&city=&page=&pageSize=`; an exact tracking number in the search box uses `GET /api/v2/shipments/{trackingNumber}` |
| Shipment details | `GET /api/v2/shipments/{trackingNumber}`, `GET /api/v2/shipments/{trackingNumber}/scans` |
| Create | `POST /api/v2/shipments` |
| Edit | `PUT /api/v2/shipments/{trackingNumber}`, `PATCH /api/v2/shipments/{trackingNumber}/status` (when the status changed) |
| Delete | `DELETE /api/v2/shipments/{trackingNumber}` |
| Settings | none (clears the in-memory token) |

## 9. Error handling (one mapper: `ApiErrorMapper` and `ApiShipmentDataService.ToProblem`)

| Response | What the app shows |
|---|---|
| 400 | each message from `errors` next to its field (`recipientName`, `recipientPhone`, `address`, `city`, `weightKg`, `trackingNumber`) plus "Please correct the highlighted fields." |
| 401 | on sign-in: "Wrong user name or password."; on any other call the session ends and the app returns to sign-in with "Session expired. Please sign in again." |
| 403 | "You don't have permission to do that." |
| 404 | "Shipment not found." |
| 409 | the `detail` text of the ProblemDetails |
| 429 | "Too many attempts. Wait a minute and try again." |
| network failure / timeout | "Can't reach the server. Check your connection and try again." with a **Retry** button |

The raw body is never shown: a proxy's HTML page is ignored and the generic message for that status is used.

## 10. What the API cannot do (recorded, not worked around)

1. **Sign-in is not in the OpenAPI document.** `/api/auth/token` and `/dev/token` are `ExcludeFromDescription`, so NSwag cannot generate them. A small hand-written `ApexPostAuthClient`
   (separate file in `ApexPost.Client`, `Generated/` untouched) calls them and throws the same `ApiException`.
2. **Only Administrators can sign in with a password.** Courier tokens exist only through the Development-only `/dev/token`, so a Debug-only "Sign in as Courier" button is the only way to show Courier behaviour.
3. **Roles split the actions oddly:** delete and scan history are Admin-only, the status `PATCH` is Courier-only, and `PUT` cannot change status. An Admin who changes a status gets a real 403; a Courier who deletes or opens scans gets a real 403.
4. **No branch field and no branch list.** The "branch" Picker is a **city** Picker (the API filters by city). The list is a fixed set plus the shipment's own city.
5. **No summary endpoint.** The dashboard uses status-filtered list calls (`totalCount`). "Shipments today" counts the newest 50 shipments created today (there is no date filter), so it is an approximation.
6. **No free-text search.** The API filters only by status and city. The search box looks up an exact tracking number (`APX-########`) directly; any other text narrows the page already loaded (by recipient name).
7. **HTTP redirects to HTTPS.** The API calls `UseHttpsRedirection`, so on the Android emulator (which cannot follow a redirect to `https://localhost`) the API must be started on an http-only address (see README).

## 11. Triggering each response (for the screenshots)

| Response | How |
|---|---|
| 400 | New shipment with an invalid phone, tracking number or weight |
| 401 / session expired | sign in, then restart the API with a different JWT key or wait for expiry; or sign in with a wrong password (401 on sign-in) |
| 403 | Courier (dev token): delete a shipment or open Scan history. Admin: change a shipment's status |
| 404 | open a shipment deleted from another session |
| 409 | create with an existing tracking number; change status of a delivered shipment |
| 429 | six wrong sign-ins within a minute |
| Network | stop the API and press Refresh: "Can't reach the server" with Retry |

## 12. AI usage note

- **Tool:** Claude Code (Anthropic), models Claude Sonnet 5.5 and 5.6, used as a pair-programming assistant in the Claude desktop app.
- **What it was used for:** reading the repository and the API source; drafting the plan, the C# and XAML for `ApexPost.Branch`, `ApexPostAuthClient`, and these documents;
  installing and driving the Android emulator and capturing the screenshots; building and running the app against the live API.
- **What I changed or checked:** I directed the work in stages (plan, setup, Week 7, Week 8), asked what was still missing, approved retaking the screenshots, and asked for the untested 404 path,
  the one-platform error evidence and the missing New Shipment shots to be closed. That last pass also found and fixed a missing menu icon on Android, an invisible back arrow on Windows and
  stretched paging buttons. The code and documents were written by the AI tool.

## 13. Screenshot index (all against the live API)

| Screen | Windows light / dark | Android light / dark |
|---|---|---|
| Sign-in | `win-light-signin` / `win-dark-signin` | `android-light-signin` / `android-dark-signin` |
| Dashboard | `win-light-dashboard` / `win-dark-dashboard` | `android-light-dashboard` / `android-dark-dashboard` |
| Shipments list | `win-light-list` / `win-dark-list` | `android-light-list` / `android-dark-list` |
| Shipment details | `win-light-details` / `win-dark-details` | `android-light-details` / `android-dark-details` |
| Scan history | `win-light-scans` / `win-dark-scans` | `android-light-scans` / `android-dark-scans` |
| New shipment | `win-light-newshipment` / `win-dark-newshipment` | `android-light-newshipment` / `android-dark-newshipment` |
| Edit shipment | `win-light-edit` / `win-dark-edit` | `android-light-edit` / `android-dark-edit` |
| Settings | `win-light-settings` / `win-dark-settings` | `android-light-settings` / `android-dark-settings` |
| Flyout | side menu visible in every Windows shot | `android-dark-flyout` |

| Behaviour | Windows | Android |
|---|---|---|
| 400 field errors | `win-light-400-validation` | `android-light-400-validation` |
| 401 wrong password | `win-light-401-signin` | `android-light-401-signin` |
| 401 session expired, back at sign-in | `win-light-session-expired` | `android-light-session-expired` |
| 403 (Courier opens Scan history) | `win-light-403-courier-scans` | `android-light-403-courier-scans` |
| 404 shipment deleted elsewhere | `win-light-404-not-found` | `android-light-404-not-found` |
| 409 duplicate tracking number | `win-light-409-duplicate` | `android-light-409-duplicate` |
| 429 too many attempts | `win-light-429-rate-limit` | `android-light-429-rate-limit` |
| Server unreachable, with Retry | `win-light-offline-retry` | `android-light-offline-retry` |
| Delete confirmation | `win-light-delete-confirm` | `android-light-delete-confirm` |
| Empty list | `win-light-list-empty` | `android-light-list-empty` |

The error shots were taken in the light theme.
