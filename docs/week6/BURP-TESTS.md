# Burp Suite test list

**Only test localhost.** Never point Burp at any other site.

## Setup

1. Start the API with a one-minute token lifetime (needed for B03), then the admin panel, each in its own PowerShell window:

   ```powershell
   $env:Jwt__AccessTokenMinutes='1'; dotnet run --project .\ApexPost.Api --launch-profile https
   ```

   ```powershell
   dotnet run --project .\ApexPost.Admin --launch-profile https
   ```

2. In Burp, open **Repeater**, add a tab (**+ → HTTP**), set the target to `localhost`, port `7153`, **Use HTTPS**. Send requests from there; no proxy or certificate setup is needed.
3. Get two tokens. Send this once with `Courier` and once with `Admin`:

   ```http
   POST /dev/token HTTP/1.1
   Host: localhost:7153
   Content-Type: application/json

   {"courierId":"C-1001","role":"Courier"}
   ```

   `COURIER` and `ADMIN` below mean those token values. Tokens expire after one minute here, so fetch a new one when you see "The access token has expired".
4. For your partner key (B07c), run `dotnet user-secrets list --project .\ApexPost.Api`. **Keep the key out of the screenshot.**

## Quick way: send everything through Burp

With Burp started (proxy listening on `127.0.0.1:8080`) and both apps running, run:

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\burp-requests.ps1
```

Then open **Proxy > HTTP history**, add the `X-Test-Id` header to find each test, and screenshot the request and response. The script takes about two minutes and leaves out B07c.

## Tests

Every request starts with the line shown, then `Host: localhost:7153`, then the headers listed. POST requests also need `Content-Type: application/json`.

| ID | Area | Request | Change | Expected |
|---|---|---|---|---|
| B01 | No token | `GET /api/v2/shipments` | no `Authorization` | 401 |
| B02 | Tampered token | same | `Authorization: Bearer COURIER` with the last 5 characters changed | 401 |
| B03 | Expired token | same | a `COURIER` token older than 2 minutes | 401, "The access token has expired" |
| B04 | Role escalation | `DELETE /api/v2/shipments/APX-90000002` | paste `COURIER` into **Decoder**, Base64-decode the middle part, change `Courier` to `Admin`, encode, put it back | 401 |
| B05 | Wrong password | `POST /api/auth/token` | body `{"email":"admin@apexpost.local","password":"wrong"}` | 401 |
| B06 | Brute force | B05 | send 6 times within a minute | 429 on the 6th |
| B07a | No partner key | `GET /api/v2/partner/shipments/APX-90000002` | no key | 401 |
| B07b | Wrong partner key | same | `X-Api-Key: wrong-key` | 401 |
| B07c | Right partner key | same | your key | 200 |
| B08 | IDOR: scan history | `GET /api/v2/shipments/APX-90000002/scans` | `COURIER` | 403 |
| B09 | IDOR: another courier | `POST /api/v2/shipments/APX-90000002/scans` | `COURIER`, body below | 403 `COURIER_MISMATCH` |
| B10 | Role escalation | `DELETE /api/v2/shipments/APX-90000002` | `COURIER` | 403 |
| B11 | Stored XSS | `POST /api/v2/shipments` | `ADMIN`, body below | 201; then open the shipment in the admin panel: the script shows as text and does not run |
| B12 | SQL injection | `GET /api/v2/shipments?city=%27%20OR%201%3D1--` | `ADMIN` | 200 with no items |
| B13 | SQL injection | `GET /api/v2/shipments?city=%27%3B%20DROP%20TABLE%20TrackedShipments%3B--` | `ADMIN` | 200 with no items, and the list still works |
| B14 | Security headers | `GET /api/v2/shipments` | `ADMIN` | `Content-Security-Policy`, `X-Content-Type-Options`, `X-Frame-Options`, `Referrer-Policy`, `Permissions-Policy`; no `Server` header |
| B15 | Cookie flags | `GET /login` on port **7119** | none | `Set-Cookie` has `secure`, `httponly`, `samesite=strict` |

B09 body:

```json
{"scans":[{"scanId":"3f2b7c1a-9d4e-4a51-8b0f-6c2d1e9a7b10","scanType":"Arrived","location":"Depot","scannedAtUtc":"2026-12-01T10:00:00Z","courierId":"C-2002"}]}
```

B11 body (delete `APX-90000010` in the admin panel afterwards):

```json
{"trackingNumber":"APX-90000010","recipientName":"<script>alert(1)</script>","recipientPhone":"0400 000 000","address":"1 Test Street","city":"Sampleton","weightKg":1}
```

## Screenshots to save in `docs/week6/`

One per row, showing request and response: `burp-B01.png` … `burp-B15.png`. If short of time, take B03, B04, B08, B09, B11, B12, B14 and B15.

If any response differs from **Expected**, note the status you got and tell me.
