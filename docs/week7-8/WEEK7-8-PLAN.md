# Weeks 7 and 8 Plan: ApexPost Branch App (.NET MAUI)

Target: **180+ / 200** (90 %+). Branch: `week7-8-maui` (from `main`), merged by PR. Small commits, one per step below.

---

## 1. What the survey found (these change the design)

| # | Finding | Consequence for the app |
|---|---|---|
| F1 | `POST /api/auth/token` (email + password) is `ExcludeFromDescription`, so **it is not in the generated NSwag client**. It accepts **Administrators only** (Courier staff get 403), rate limited to 5 per minute per address (429). | Add a small hand-written `ApexPostAuthClient` **inside `ApexPost.Client`** (a separate file, never touching `Generated/`). The app still makes no raw HTTP in ViewModels. Record it in MAUI-DESIGN.md. |
| F2 | Roles on the API: **DELETE = Admin only**, **GET scans = Admin only**, **PATCH status = Courier only**, `PUT` changes recipient and weight but **has no status field**. | An Admin who tries to change status gets a real **403**. A Courier who deletes or opens scans gets a real **403**. These give honest 403 evidence. The app hides buttons by role only as a convenience, and still handles 403. |
| F3 | Courier tokens exist only through `POST /dev/token` (Development only). | Add a DEBUG-only "Sign in as Courier (dev token)" link on the sign-in page. Without it the Courier-only paths can't be shown. Document it as a dev aid. |
| F4 | The API has **no branch field** and **no summary endpoint**. List filters are `status`, `city`, `page`, `pageSize` (max 50). | Branch picker becomes a **City picker** (filter and form). "Shipments today" is computed from page data (`CreatedAtUtc`); the other cards use `TotalCount` of status-filtered calls with `pageSize=1`. Both go in MAUI-DESIGN.md "What the API can't do". Do not work around them. |
| F5 | The generated client has a clumsy signature: `ListShipmentsAsync(object page, object pageSize, TrackingStatus? status, string city)`. Statuses are `Created, PickedUp, InTransit, OutForDelivery, Delivered, Failed`. Tracking numbers are `APX-########`. | Wrap it once in `ApiShipmentDataService`. The app's models are its own, so pages never see NSwag types. |
| F6 | `ApexPost.Courier` is a MAUI app that **already builds for net10.0-android** here (2m13s, so the workload and Android SDK work). Its csproj is the template for mine: it clears `TargetFramework`, sets `TargetFrameworks`, and turns `TreatWarningsAsErrors` off. | Copy that pattern for `ApexPost.Branch`. Courier is not in `ApexPost.slnx`; the brief says "in your existing solution", so add Branch to the slnx and note the workload requirement in the README. |
| F7 | **No Android emulator is installed.** `C:\Program Files (x86)\Android\android-sdk` has `platforms`, `system-images`, `platform-tools` and `cmdline-tools`, but no `emulator\` folder and no AVD. | Day 1 task: `sdkmanager "emulator"`, create an AVD from the existing system image, and prove `adb devices` works. Android screenshots are about 14 of the 32 required, so a failure here costs marks. Do it first. |
| F8 | Dev API URLs: `https://localhost:7153` and `http://localhost:5253`. Android needs `http://10.0.2.2:5253`, so the manifest needs `usesCleartextTraffic`, and the API must **not redirect http→https** in Development. | Check `UseHttpsRedirection` in `Program.cs` before building. If it redirects, call it out as an API limitation, because "no back-end changes" is a rule. |
| F9 | Two SDKs are installed (10.0.401 and 11.0.101) and the workload manifests are 11.x. The brief says .NET 10. | Check `dotnet --version` in the repo. If it picks 11, add a `global.json` pinning 10.0.4xx. |
| F10 | `Directory.Build.props` sets `TreatWarningsAsErrors=true`. | Override to `false` in the Branch csproj (same as Courier). |
| F11 | The test-account password is `ApexPost123!` and the admin is `admin@apexpost.local` (from the README). | Use these for the demo. Never hard-code them in the app. Only the README and docs mention them. |

---

## 2. Marks strategy (200)

| Part | Marks | Where marks are usually lost | How the plan secures them |
|---|---|---|---|
| 1 Architecture | 20 | Handler explanation is vague; the multi-target abstraction is one `#if` | `IApiAddressProvider` per platform in `Platforms/` plus `OnPlatform`; handler chain Entry→EntryHandler→`EditText`/`TextBox` written as a diagram with the real class names |
| 2 XAML | 25 | No custom markup extension; themes not switched at runtime; no `BasedOn` | `StatusColorExtension` (or `{local:Weight}`), `StringFormat` and converters, `OnPlatform`/`OnIdiom`, two theme dictionaries swapped at runtime, `BasedOn` chain |
| 3 Layouts | 25 | A layout appears but not where it fits; no phone/desktop adaptation | One layout per screen with a one-line reason in the doc; a `SizeChanged`-free approach using `OnIdiom` columns and `FlexLayout` wrap |
| 4 Controls | 30 | Handler customisations that don't visibly do anything; no reusable control | Two handler tweaks that show in the screenshots; `StatusBadge` and `StatCard` as `ContentView` with `BindableProperty` |
| 5 MVVM | 40 | A library used by accident; logic in code-behind; a double tap creates two shipments | Own `ObservableObject`, `RelayCommand`, `AsyncRelayCommand` (re-entrancy guard, `IsBusy`, `RaiseCanExecuteChanged`). Code-behind audit with a grep check at the end |
| 6 Shell | 25 | Shell wrapped in `NavigationPage`; wrong route strings; bottom bar navigates to the active route | Window root swap, `FlyoutItem` routes matching `GoToAsync("//…")`, `PushAsync` with constructor passing, content-switching header, `ActiveRoute` bar |
| 7 API | 25 | Only the happy path; error mapping in many places | One `ApiErrorMapper` (status → message and field errors), one retry affordance, and **a deliberate way to trigger every response** (see §6) |
| 8 Docs | 10 | Screenshots from the in-memory service; missing README addresses; no AI note | Screenshot checklist (§7), a README section, an AI usage note |

---

## 3. Solution structure

```
ApexPost.Branch/
  ApexPost.Branch.csproj        net10.0-android;net10.0-windows10.0.19041.0, UseMaui, ref ApexPost.Client only
  MauiProgram.cs                fonts, handler customisations (calls Platforms/… via partial/#if)
  App.xaml(.cs)                 merges Styles + the active theme dictionary; creates the service ONCE; starts on SignInPage
  AppShell.xaml(.cs)            flyout header + FlyoutItems (routes: dashboard, shipments, newshipment, settings)
  Models/                       Shipment, Recipient, Scan, ShipmentPage, ShipmentStatus, ShipmentDraft, CurrentUser
  Services/
    IShipmentDataService.cs     SignIn, SignOut, GetSummary, GetShipments, GetShipment, GetScans, Create, Update, UpdateStatus, Delete
    InMemoryShipmentDataService.cs   (Week 7) same shapes, seeded shipments and scans, fake delays and fake errors
    ApiShipmentDataService.cs   (Week 8) over IApexPostClient + ApexPostAuthClient; attaches the JWT
    ApiException types          ApiProblem(status, title, detail, fieldErrors)  (own type, never leaks NSwag)
    ApiErrorMapper.cs           status → user message
    SessionState.cs             token, user name, role (memory only); SessionExpired event
    IApiAddressProvider.cs      + Platforms/Android and Platforms/Windows implementations
  Mvvm/                         ObservableObject, RelayCommand, AsyncRelayCommand, (RelayCommand<T>)
  ViewModels/                   SignIn, Dashboard, ShipmentList, ShipmentDetails, ShipmentEdit (create+edit), Settings, Flyout header
  Views/                        SignInPage, DashboardPage, ShipmentListPage, ShipmentDetailsPage, ShipmentEditPage, SettingsPage
  Controls/                     StatusBadge, StatCard, FloatingBottomBar, OverviewView, ScanHistoryView (ContentViews)
  Converters/ MarkupExtensions/ StatusToColorConverter, WeightFormatConverter, InverseBool, StatusColorExtension
  Resources/ Styles/Colors.xaml, Styles.xaml, Theme.Light.xaml, Theme.Dark.xaml; Fonts, Images, Splash, AppIcon
  Platforms/Android, Platforms/Windows   handler code, manifest (cleartext), address provider
```

Rules that keep the marks: **ApexPost.Client is the only project reference**; the page code-behind has only `InitializeComponent` and `BindingContext`; ViewModels get the service through constructors; the service is created in `App` once (the "one line" switch, with a `UseLiveApi` constant or a build symbol).

---

## 4. Work breakdown

### Step 0, set-up and feasibility (do before any UI)
1. Branch `week7-8-maui`. Check `dotnet --version`; add `global.json` if needed (F9).
2. Install the Android emulator and create an AVD; prove `adb devices` (F7).
3. Check the API: start it, confirm `http://localhost:5253` answers without redirecting, confirm `/api/auth/token` works with the admin account (F8, F11).
4. Scaffold `ApexPost.Branch`, build both targets, add to the slnx. Run on Windows once ("hello world" with the Resources structure).
   *Commit: "Scaffold ApexPost.Branch MAUI project".*

### Week 7 (in-memory service, code-behind allowed)
| Step | Deliverable | Parts |
|---|---|---|
| 1 | Models, `IShipmentDataService`, `InMemoryShipmentDataService` (about 25 shipments in all six statuses, several cities, scans) with simulated latency, plus a switchable "fail" for testing. | 5, 7 |
| 2 | Resources: `Colors.xaml`, light/dark dictionaries, implicit and explicit styles, one `BasedOn` chain (`PrimaryButton` based on `Button`; `DangerButton` based on `PrimaryButton`), `OnPlatform` padding, font size and corner radius (two visible Android/Windows differences). | 2, 4 |
| 3 | Converters (`StatusToColor`, weight `"{0:0.00} kg"` through `StringFormat`), `{x:Static}` for constants, `{OnPlatform}` and `{OnIdiom}`, **custom markup extension** (for example `{local:StatusColor Status}`), runtime theme switch with `DynamicResource`. | 2 |
| 4 | Reusable controls: `StatusBadge` (BindableProperty `Status`), `StatCard` (`Title`, `Value`, `Accent`). | 4 |
| 5 | Screens, in this order: Sign-in, Dashboard, List, Details, Create/Edit, Settings (see §5 for layouts). | 3, 4 |
| 6 | Handler customisations in `MauiProgram`: **(a)** `EntryHandler` removes the Android underline and styles the Windows `TextBox` border; **(b)** `ButtonHandler` (Windows corner radius, or Android no-shadow/ripple). Keep platform code in `Platforms/` or `#if`. | 4 |
| 7 | Basic navigation with code-behind (allowed this week): `NavigationPage` push for stack screens is fine; no logic. Tag `week7-checkpoint`. | 6 |

### Week 8 (MVVM, Shell, live API)
| Step | Deliverable | Parts |
|---|---|---|
| 8 | **Own MVVM base:** `ObservableObject` (`SetProperty`, `[CallerMemberName]`), `RelayCommand`, `AsyncRelayCommand` (running flag blocks re-entry, `CanExecute`, `RaiseCanExecuteChanged`, catches `ApiProblem` into `ErrorMessage`). No MVVM NuGet. | 5 |
| 9 | One ViewModel per screen; move all logic out of code-behind; `ObservableCollection` for lists; one-way and two-way bindings; `CanExecute` follows required fields (sign-in, save); item tap through `SelectionChangedCommand` or `Command` plus `CommandParameter`. | 5 |
| 10 | Shell: the window root starts as `SignInPage`; after sign-in the root becomes `AppShell`; sign-out or any 401 swaps back with "Session expired". Flyout header shows the user. `FlyoutItem`s with routes `dashboard`, `shipments`, `newshipment`, `settings`. `GoToAsync("//shipments")` strings match exactly. No `NavigationPage` around Shell. | 6 |
| 11 | Stack navigation: list → details → edit through `Navigation.PushAsync(new XPage(new XViewModel(service, item)))`; after save or delete `PopAsync` / `PopToRootAsync` and reload from the API. Details page: "Overview / Scan history" header swaps `ContentView`s in a host. `FloatingBottomBar` with an `ActiveRoute` BindableProperty that does not re-navigate to the active route. | 6 |
| 12 | `ApiShipmentDataService` + `ApexPostAuthClient`; `IApiAddressProvider` per platform; JWT attached through a `DelegatingHandler` or by setting the `Authorization` header on the HttpClient. **Switch the one line** and run. | 7 |
| 13 | `ApiErrorMapper`: 400 → field errors matched by property name to the form fields (`recipientName`, `recipientPhone`, `address`, `city`, `weightKg`, `trackingNumber`); 401 → session expired; 403 → "You don't have permission"; 404 → "Shipment not found"; 409 → ProblemDetails `detail`; 429 → "Too many attempts"; network failure → "Can't reach the server" with a **Retry** button. | 7 |
| 14 | Settings (theme switch, API address, sign-out), polish, empty and loading states, `IsBusy` indicators. | 4 |
| 15 | Docs, screenshots, README, AI note, PR. | 8 |

---

## 5. Layout and navigation map (for MAUI-DESIGN.md)

| Screen | Layouts | Why | Navigation |
|---|---|---|---|
| Sign-in | `VerticalStackLayout` in a centred `Grid` | A short vertical form | Window root (before Shell) |
| Dashboard | `Grid` of `StatCard`s (2 columns on phone, 4 on desktop through `OnIdiom`) + `FlexLayout` quick actions | Aligned cells, tiles wrap | Flyout + bottom bar |
| Shipments list | `Grid` (search row / chips / list), `FlexLayout` status chips, `CollectionView`, `AbsoluteLayout` floating "New" button and a status badge over the card | Chips wrap when narrow; the FAB floats over the list | Flyout + bottom bar; push to details |
| Details | `ScrollView` → `Grid` label/value table; second `CollectionView` for scans in its own content view (never nested in a vertical `ScrollView`) | Long content; label/value alignment | Stack (push) + content switching |
| Create / Edit | `ScrollView` → `Grid` form, `HorizontalStackLayout` button row | Long form; two-column alignment on desktop | Flyout route (new) / stack (edit) |
| Settings | `VerticalStackLayout` + `Grid` rows, `HorizontalStackLayout` | Simple rows | Flyout + bottom bar |
| Bottom bar | `Grid` of three tabs in a `ContentView` | Equal-width cells | Custom control |

All five layout types must show up. Check them off at the end.

---

## 6. How to trigger every API response on demand (needed for evidence)

| Response | Trigger |
|---|---|
| 400 | Create with phone `abc` or weight `0` → field messages next to the matching fields |
| 401 | Sign in with a wrong password; for "session expired" use a token the server rejects (short-lived token, or a tampered token through a DEBUG-only "Expire session" button in Settings) |
| 403 | Courier dev token: Delete or scans. Admin: change status (PATCH is Courier-only) |
| 404 | Details of a shipment deleted in another session, or edit after a delete |
| 409 | Create with an existing tracking number; an invalid status transition |
| 429 | Sign in with a wrong password 6 times in a minute |
| Network | Stop the API and tap Refresh → "Can't reach the server" with Retry |

---

## 7. Evidence checklist (docs/week7-8/)

- Screens: Sign-in, Dashboard, List, Details (Overview and Scans), Create/Edit, Settings = 7 views × {Android, Windows} × {light, dark} = **28 shots**, all taken on the **live API**.
- Four error shots: 400, 409, 403, session-expired.
- Windows: take them through the Snipping tool or `computer-use`. Android: `adb exec-out screencap -p`. Name them `win-light-dashboard.png`, `and-dark-list.png`, and so on, and reference them from MAUI-DESIGN.md.
- `docs/week7-8/MAUI-DESIGN.md` sections (1:1 with the brief): structure; handler chain; XAML (XamlC, resources, styles, markup extensions); layout table; handler customisations; MVVM diagram (View → ViewModel → Service → typed client → API); navigation map; screen × endpoint table; "API couldn't do" (F1, F2, F4); AI usage note.
- README additions: start the API, the base addresses (Windows `https://localhost:7153`, Android `http://10.0.2.2:5253`, Development only), how to run on each platform, the demo accounts.

---

## 8. Risks and mitigations

| Risk | Mitigation |
|---|---|
| Android emulator or Hyper-V/HAXM not working (F7) | Test in Step 0. If the emulator is impossible, use a physical device over USB with `adb reverse` and say so in the README. |
| Android cleartext or redirect to HTTPS (F8) | Manifest `usesCleartextTraffic`, a debug-only network security config, and a check of the API redirect. |
| Windows build needs `WindowsPackageType=None` and a long first build | Copy the Courier csproj settings. |
| Rate limit (429) hit while testing sign-in | Use the config key `RateLimiting:LoginPermitLimit` for dev only if needed, or wait a minute. Don't change API code. |
| Logic creeping into code-behind | Final check: `grep` each `*.xaml.cs` file; allowed lines are the constructor, `InitializeComponent`, `BindingContext` and visual-only code. |
| An MVVM library creeping in | Check the csproj `PackageReference` list at the end: no CommunityToolkit.Mvvm. |
| Marks lost on "not in scope" items | Skip x:DataType, DI, animations, tests, secure storage. Spend that time on error paths and screenshots. |

---

## 9. Definition of done (self-check before the PR)

- [ ] Builds for `net10.0-android` and `net10.0-windows10.0.19041.0` with 0 errors.
- [ ] `ApexPost.Branch` references only `ApexPost.Client`.
- [ ] Changing one line in `App` switches in-memory ↔ API; no page or ViewModel changes.
- [ ] Every row in the API table works live on both platforms; all 7 error responses seen.
- [ ] Double-tapping Save creates one shipment.
- [ ] Sign-out and a 401 both land on sign-in with the message.
- [ ] Bottom bar does not re-navigate to the active route.
- [ ] 2 handler customisations, 2 platform visual differences, 1 custom markup extension, 1 `BasedOn`, light/dark at runtime.
- [ ] 32 screenshots, MAUI-DESIGN.md, README, AI note.
- [ ] PR `week7-8-maui` → `main`.
