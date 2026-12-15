# Week 6 Security Findings

Tools used so far: .NET analyzers (`AnalysisLevel=latest-recommended`, `AnalysisModeSecurity=All`, EF Core analyzers),
NuGet vulnerability audit (`dotnet list package --vulnerable --include-transitive`), manual review of code and Git history.
Burp Suite results are at the end. SonarQube (before: 4 vulnerabilities, after: 0, no security hotspots) is in `QUALITY-REPORT.md`.

## Findings

| ID | Tool | Category | File | Severity | Status | Fix | Reasoning |
|---|---|---|---|---|---|---|---|
| F1 | Manual review of history | Hardcoded secret | `docs/screenshots/week4/requests-transcript.txt` (before `71084d1`) | High | Fixed: key rotated | user-secrets (not in Git) | The partner API key is still in history. Redacting the file was not enough, so `Partner:ApiKeys:0` was replaced with a new random value on 2026-12-13. The old value no longer works. |
| F2 | Manual review | Broken access control (IDOR) | `ApexPost.Api/Controllers/ScansController.cs` | High | Fixed | `0d5408b` | Any courier could read any shipment's scans, including recipient signature names. History is now Administrator-only; the courier app never reads it. Test: `Courier_ReadingScanHistory_Returns403`. |
| F3 | Manual review | Missing security headers | `ApexPost.Api/Program.cs` | Medium | Fixed | `bb6f57c` | The MVC app had the headers, the API did not. Test: `ApiResponses_CarrySecurityHeaders_EvenWhenRefused`. |
| F4 | Manual review | Authentication | `ApexPost.Api/Security/DevTokenEndpoint.cs` | High (Development only) | Accepted risk, mitigated | `bb6f57c` | `/dev/token` issues any role without a password. It is not mapped outside Development. The admin panel uses the new `POST /api/auth/token` (password, Administrator only, rate limited). |
| F5 | Manual review | Insecure storage | `ApexPost.Courier.Offline/.../CouchbaseScanRepository.cs` | Medium | Fixed | `35ae3c6` | Location and notes were stored in plain text (Couchbase Lite Community has no database encryption). Now AES-256-GCM with a key in `SecureStorage`. Tracking number and courier id stay plain because queries filter on them (accepted). |
| F6 | NuGet audit | Vulnerable dependency | `ApexPost.Observability.csproj` | High | Fixed | `e11c533` | `Serilog.AspNetCore` 11.0.1 brought `System.Text.Json` 11.0.0 (GHSA-jhxf-6qff-p2jg, GHSA-mr7c-36pq-2g89). Pinned to 10.0.0. Evidence: `docs/week6/vulnerable-serilog11.txt`. |
| D1 | EF Core analyzer EF1002 | SQL injection (demo) | `ApexPost.Repositories/Demo/VulnerableSearchDemo.cs` | Critical | Fixed on demo branch | `a46e230` → `706d311` | Branch `week6-vuln-demo` only; never merged. |
| D2 | Rendering test | XSS (demo) | `ApexPost.Admin/Components/Shared/VulnerableNotes.razor` | High | Fixed on demo branch | `a46e230` → `706d311` | `MarkupString` rendered `<img onerror>`; normal Razor output encodes it. Branch only. |
| S1 | SonarQube S4502 (x3) | CSRF protection disabled | `HomeController.cs`, `SyncController.cs` | Critical | Justified | `032ae5b` | Error pages change nothing; the sync API uses a device key header, not cookies. |
| S2 | SonarQube S2245 | Weak random generator | `HistoricalDataSeeder.cs` | Major | Justified | `032ae5b` | Seeded demo data; a fixed seed is required and nothing is secret. |
| F7 | Request testing | Cookie without Secure flag | `ApexPost.Admin/Program.cs` | Medium | Fixed | `e950b0e` | `Set-Cookie` for the antiforgery token on `/login` lacked `secure`. Test: `LoginPage_AntiforgeryCookie_IsSecureHttpOnlyAndSameSiteStrict` (failed before, passes after). |
| F8 | Code review | Broken access control (by design) | `ShipmentsController.cs`, `ShipmentsV1Controller.cs` | Medium | Accepted risk | n/a | Any signed-in courier can create a shipment and edit any shipment (recipient, address, weight), because couriers register and correct parcels in the field. Delete and scan history are Admin only, and couriers can upload scans only under their own ID. Residual risk: a stolen or misused courier token could redirect a parcel. To tighten later: record who changed each shipment, or limit edits to shipments assigned to that courier. |

## Category review of the real code

* **SQL injection:** every raw query uses `SqlQuery($"…")` or `EXEC` with a `FormattableString`, which EF turns into parameters
  (`ReportQueries.cs`, `StockAdjustmentProcedure.cs`). The courier store's SQL++ queries use `$name` parameters. Already safe.
* **XSS:** no `Html.Raw` or `MarkupString` in the product code. The admin panel never echoes a non-JSON error body (`NonJsonBody_IsNeverEchoed`).
* **Insecure storage:** courier JWT is in `SecureStorage`; admin JWT is inside the encrypted HttpOnly cookie; scans: F5.
* **Hardcoded secrets:** JWT signing key, connection string and partner keys come from user secrets or environment variables.
  Keys in test projects are fictional and only used by the in-memory test host (false positive). Seed accounts use a documented demo password for local data only.

## Analyzer and package baseline

* `docs/week6/analyzers-before.txt`: 494 warnings, mostly naming style (CA1707 in test names). No security rule fired in product code.
* `docs/week6/vulnerable-packages-before.txt`: no vulnerable packages before Week 6.

## Burp testing

Burp Suite Community 2026.3.3, against `localhost` only. `scripts/burp-requests.ps1` sends the requests through Burp's proxy, so each appears in HTTP history. Full requests: `docs/week6/BURP-TESTS.md`.

| ID | Test | Expected | Actual | Fix |
|---|---|---|---|---|
| B01 | No token | 401 | 401 | none needed |
| B02 | Tampered signature | 401 | 401 | none needed |
| B03 | Expired token | 401 | 401 | none needed |
| B04 | Courier token edited to say Admin, then delete | 401 | 401 | none needed |
| B05 | Wrong password | 401 | 401 | none needed |
| B06 | Six wrong passwords in a minute | 429 on the 6th | 429 on the 6th | none needed |
| B07a, B07b | Partner route with no key, wrong key | 401 | 401 | none needed |
| B08 | Courier reads scan history | 403 | 403 | F2, re-test passed |
| B09 | Courier uploads a scan as another courier | 403 | 403 | none needed |
| B10 | Courier deletes a shipment | 403 | 403 | none needed |
| B11 | Script tag as recipient name | stored as text | 201, stored as text | none needed |
| B12, B13 | SQL injection in the `city` filter | 200, no items | 200 | none needed |
| B14 | API security headers | present | 200 | F3 |
| B15 | Cookie flags on admin `/login` | `secure`, `httponly`, `samesite=strict` | 200 | F7, `secure` was missing before |

The right-partner-key case (B07c) was not run in Burp, to keep the key out of screenshots; the automated tests cover it.

Evidence:

- `docs/week6/burp-evidence.txt`: each request and response from the run through Burp's proxy, written by the script (tokens and cookie values removed). These are text records, not screenshots of the Burp window.
- Burp Proxy HTTP history of the run, with methods, URLs and status codes:

![Burp HTTP history of the test run](docs/week6/burp-history.png)

- B09 in Burp: a courier sends a scan as another courier (token blacked out), and is refused with `COURIER_MISMATCH`. The response also shows the security headers (B14).

![B09 request](docs/week6/burp-B09-request.png)
![B09 response](docs/week6/burp-B09-response.png)

- B11 in the admin panel, where the script tag shows as plain text:

![Script tag shown as text](docs/week6/burp-B11-admin.jpg)
