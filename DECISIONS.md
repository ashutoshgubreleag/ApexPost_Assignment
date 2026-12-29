# Decisions

## D1. Barcode library

**Decision:** `ZXing.Net.Maui.Controls` 0.10.4.

**What I compared:** ZXing and `BarcodeScanning.Native.Maui` 3.1.0, in a small trial app on my Motorola Edge 60 Fusion (Android 15). I timed each scan from tapping Start to the first result, so camera start-up is included. I did 3 tries on a screen and 3 on paper with each library.

| Library | Medium | Try 1 | Try 2 | Try 3 | Average |
|---|---|---|---|---|---|
| ZXing | Screen | 0.33 s | 0.33 s | 0.33 s | 0.33 s |
| ZXing | Paper | 0.35 s | 0.32 s | 0.33 s | 0.33 s |
| Native | Screen | 0.58 s | 0.35 s | 0.36 s | 0.43 s |
| Native | Paper | 0.50 s | 0.37 s | 0.34 s | 0.40 s |

**What the timings showed:** both read on every try. ZXing was steadier. Native was slower on the first try of each set, and close to ZXing after that. The difference is too small to notice when using the app.

**Why ZXing:**

- One package both scans and generates the labels. With Native I would also need QRCoder, which only makes QR codes, so I would have to draw Code 128 myself.
- It was at least as fast as Native in my tries.

I picked ZXing for the app before I took these timings, and they gave me no reason to change.

**Windows support, from each library's README:**

| Library | Camera scanning on Windows | Barcode generation on Windows |
|---|---|---|
| [ZXing.Net.Maui](https://github.com/Redth/ZXing.Net.Maui) | Not supported | Supported |
| [BarcodeScanning.Native.Maui](https://github.com/afriscic/BarcodeScanning.Native.Maui) | Supported from 3.0.1 | Not offered |

In this app, ZXing's own barcode generator view failed on Windows (`Unable to expand length of this stream beyond its capacity`), so the app uses the ZXing encoder and draws the label itself.

So choosing ZXing means giving up camera scanning on Windows. The app offers manual entry of the tracking number there instead.

## D2. Photo size and storage

**Decision:** keep a JPEG copy reduced to at most 1600 px at quality 80, in the app's private folder.

**Measured:**

| Where | Full size | Saved |
|---|---|---|
| Android emulator, test image (`docs/week9/intake-light.png`) | 71 KB | 26 KB |
| My phone, parcel photo | Not measured | Not measured |

**Why:** a smaller file uses less space on the phone.

**Storage and deletion:** photos stay on the device; the API does not receive them. A photo that no saved intake uses (retaken or removed) is deleted when the intake is saved or that parcel's intake is opened again. There is no time limit: saved photos stay until the app is uninstalled.

**Trade-off:** fine detail may be lost when zooming in, and the photos are lost with the phone.

## D3. Location accuracy

**Decision:** Medium accuracy by default, High can be chosen on the intake page, 15 s timeout.

**Measured on my phone:** one reading, from the intake saved on 29 Dec 2026 at 12:00 (`docs/week9/phone-intake-on-shipment.webp`).

| Reading | Accuracy | Fix time |
|---|---|---|
| 1 | ±100 m | Not recorded |

The screenshot does not show whether Medium or High was selected, or whether I was indoors or outdoors. Three tries at each setting, indoors and outdoors, were not measured, so the default is provisional.

**If there is no fix:** the parcel can be saved without a location. A fix already on the page is kept.

**Trade-off:** an indoor position may be too coarse to identify the counter.

## D4. Permissions

**Decision:** ask only when a feature needs the permission. Nothing is asked at start-up.

- Camera: when the scanner opens, or on **Take photo**.
- Location: on **Get location**, or when the branch finder opens.

**When refused:** a dialog says what the permission is for, with **Open settings** and **Not now**. After one refusal it says it can be allowed next time; after a permanent refusal it says it can only be turned on in Settings. Without the camera the tracking number is typed; without location the intake saves without it and branches are listed by name.

**Screenshots (emulator):** `permission-camera-denied.png`, `permission-camera-denied-permanently.png`, `permission-location-denied.png`, all in `docs/week9/`. There is none for a permanent location refusal.

**Why:** the person can see why the app is asking, because it happens when they use the feature.

**Trade-off:** the first use of a feature is interrupted by the system prompt.

## D5. CSV import

**Decision:** preview first, send only the valid rows, one at a time, and accept at most 200 rows.

- Invalid rows are listed with the reason and are never sent. A tracking number repeated in the file is invalid.
- A row the server refuses (for example 409) is marked and the rest continue.
- The import stops if the server cannot be reached or answers 401, 403 or 429.
- A file with more than 200 rows is not read at all.
- **Cancel** stops the import; rows not yet sent are not sent.

**Result with `samples/shipments.csv` (14 rows, emulator, real API):** 6 invalid, 8 valid; 7 created and 1 refused with 409 (`csv-result.png`, `csv-409.png`).

**Why:** one bad row should not hold back the good ones.

**Trade-off:** a file can be partly imported, and the skipped rows must be fixed and imported again.

## D6. Passing an object or an ID

**Decision:**

| Page | Passed |
|---|---|
| Details, Edit, Label, Intake | Tracking number |
| Scanner back to the page that opened it | Tracking number |
| Dispatch bag to Scanner and to Bag summary | The `DispatchBag` object |

**Why:** shipments live on the server, so a page given the number loads current data. The bag exists only in memory and has no ID to look up.

**Trade-off:** pages opened by number need the server to be reachable.

## D7. Dispatch bag rules

**Decision:** limit of 10 parcels by default, changeable from 1 to 50 in Settings.

- A full bag refuses further parcels with a message; the parcel is not added.
- A duplicate is refused with a message.
- A number that is not in ApexPost is refused.
- In the scanner, an added parcel flashes the frame green and a refused one red, with a longer vibration on Android.
- The fill bar turns to the warning colour at 80% and the danger colour when full.

**Screenshots:** `bag.png`, `bag-full.png`, `bag-scanner.png` in `docs/week9/`.

**Why:** 10 is a starting value that staff can change. An unknown number has no city or weight to put in the bag.

**Trade-off:** an unknown parcel must be created as a shipment before it can be bagged.

## D8. Windows fallbacks

**Decision:** give each feature another way to work on Windows.

| Feature | Android | Windows |
|---|---|---|
| Scanning | Camera | Type the tracking number |
| Photo | Camera | **Take photo** opens the Windows Camera app; **Choose photo** opens a file dialog |
| Location | Phone location | Windows location service; on failure, save without it |
| Files | System file picker | Windows file dialog |

The label shows the same QR code and Code 128 on Windows (`docs/week9/windows-label.png`).

**Why:** counter staff can carry on working on a PC without a camera for scanning.

**Trade-off:** typing numbers is slower and can go wrong; the format check catches only badly formed numbers.
