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

**Windows support, from each library's README (I did not test either on Windows):**

| Library | Camera scanning on Windows | Barcode generation on Windows |
|---|---|---|
| [ZXing.Net.Maui](https://github.com/Redth/ZXing.Net.Maui) | Not supported | Supported |
| [BarcodeScanning.Native.Maui](https://github.com/afriscic/BarcodeScanning.Native.Maui) | Supported from 3.0.1 | Not offered |

So choosing ZXing means giving up camera scanning on Windows. The app offers manual entry of the tracking number there instead.
