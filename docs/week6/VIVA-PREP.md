# Week 6 viva preparation

Answers use what is actually in this repository. Read the linked report before each one, and be ready to open the file or screenshot.

## The five questions the brief names

### 1. Pick one vulnerability you fixed. What was it, how did you find it, how did you fix it?

**Scan history was readable by any signed-in courier (F2, an IDOR).**

- **Found:** code review of the controllers, then confirmed with a courier token.
- **Why it matters:** the history holds other couriers' work and recipients' signature names.
- **Fix:** `GetScans` now needs the Admin role (`ScansController.cs`). The courier app never reads it, so nothing legitimate broke.
- **Proof:** tests in `Week6SecurityTests` and `SecurityTests`, and Burp test B08 (courier gets 403).
- **Related:** B09 shows a courier cannot upload a scan under another courier's ID (`COURIER_MISMATCH`). The server compares the claim in the signed token, not the request body.

If asked for another: the antiforgery cookie lacked `Secure` (F7). A test failed first, then passed after the fix.

### 2. What is your quality gate and why those conditions?

Gate "ApexPost Week 6", applied to **new code** only:

| Condition | Reason |
|---|---|
| Coverage below 70% fails | The brief's example; new code reached 94.5% |
| Any new Blocker or Critical fails | These are the issues that matter most |
| Duplicated lines above 3% fails | Stops copy-paste growing |
| Security hotspots reviewed below 100% fails | Nothing left unreviewed (there were none) |

- **Why new code only:** old code you didn't touch shouldn't block new work, but nothing new may get worse.
- **Result:** passed. Before: 6 bugs, 4 vulnerabilities, 25 Critical. After: 0, 0, 0.
- **I removed the default "no new issues at all" condition.** It was stricter than the brief; say so honestly.
- **Rule set:** I switched to "Sonar way comprehensive" because the default has no complexity rules.
- **Overall coverage fell** (78.9% to 77.2%) because about 900 lines were added, mostly Blazor pages.

### 3. Walk me through one debugging investigation.

Use the **conditional breakpoint** one:

- **Symptom:** a delivered parcel still shows `OutForDelivery`.
- **Hypothesis:** the status moves forward only, so scans must be applied in the wrong order.
- **Tool:** breakpoint on `shipment.AdvanceFor(...)` with the condition `scan.ScanType == ScanType.Delivered`.
- **Evidence:** Locals showed `Status = InTransit`, with `Delivered` queued before `OutForDelivery`.
- **Cause:** `Delivered` is not allowed from `InTransit`, so it was ignored; then `OutForDelivery` was applied.
- **Fix:** sort the batch by the time each scan happened. **Say the bug was planted by you.**
- **Tracepoint vs breakpoint:** a tracepoint logs a message and keeps running; it doesn't pause.

The other two: the **memory dump** (static dictionary kept every request alive; `gcroot` showed it) and the **N+1 query** (14 per-shipment queries in the Database profiler). Dumps are never committed because they contain memory, including secrets.

### 4. How do you follow one request across components?

- **traceparent:** a W3C header carrying a 32-character trace ID. The admin panel sends it to the API, and the API's SQL calls become child spans.
- **OpenTelemetry** exports to the Aspire Dashboard over OTLP.
- **Same ID in logs:** Serilog writes the trace ID on each log line, so filtering logs by that ID finds the same request.
- **Custom span:** `ScanBatch.Process` (an `ActivitySource`) wraps the scan upload, with batch size as a tag.
- **Custom metric:** `apexpost.scans.uploaded`.
- Evidence: `docs/week6/trace-*.jpg`, `logs-same-trace-id.jpg`, `metric-scans-uploaded.jpg`.

### 5. What happens when a token expires?

- **API:** the JWT has an `exp` claim. Lifetime validation is on, with 30 seconds of clock skew. The reply is 401 with `WWW-Authenticate: ... The token has expired`.
- **401 vs 403:** 401 means "we don't know who you are or your proof is invalid"; 403 means "we know you, but you may not do this".
- **Admin panel:** the sign-in cookie expires when the token does. A 401 from the API sends you to `/session-expired`, then to the login page with a message.
- **Tested:** Burp B03, with the lifetime set to one minute.
- **Limitation:** there is no refresh token; you sign in again.

## Other questions likely to come up

- **Why is the JWT in a cookie?** It is `HttpOnly`, `Secure` and `SameSite=Strict`, so page scripts can't read it, unlike browser storage.
- **How do you stop SQL injection?** EF Core parameterises queries. I proved it with Burp B12 and B13, and my demo branch used raw SQL on purpose to show the analyzer catching it. That branch is never merged.
- **What is stored XSS?** Script saved as data. Razor encodes output, so B11 shows the tag as text.
- **What did Sonar flag that you did not change?** Mostly S6967 (a check done once in a global filter), the CSRF warnings (error pages, and a device-key API with no cookies), and a fixed seed for demo data. Each has a written reason in `QUALITY-REPORT.md`.
- **What does cognitive complexity measure?** How hard code is to read: nesting and branching add to the score, not just line count. I split three methods and the tests still passed.
- **Where are secrets?** In User Secrets or environment variables, never in the repository. I rotated the partner key.
- **What did you not do, or leave as a risk?** Couriers can create and edit any shipment (F8, accepted). No refresh tokens. `MOBILE-SECURITY.md` has no section in the brief.
- **Which parts did AI help with?** Be honest, and be ready to explain any file you are asked about line by line.

## Final check before the viva

- Both servers can start, and you can sign in to the admin panel.
- You can open the Sonar dashboard (keep the container running until you've submitted).
- You know the three planted bugs: leak, status order, N+1. They are on branches that are never merged.

## Burp Suite questions

**What is Burp Suite and why use it?**
An intercepting proxy. It sits between a client and the app, so you can see, replay and change the requests. I used it to attack my own API on localhost the way a hostile user would, and checked the app refused.

**What does Proxy do, and what does Repeater do?**
Proxy records traffic (HTTP history) and can pause it (Intercept). Repeater resends one request after you edit it. Today I sent requests through the proxy with a script, then read them in HTTP history.

**What did you test?** (`docs/week6/BURP-TESTS.md`)
Missing, tampered and expired tokens; wrong password and brute force; partner key missing and wrong; IDOR and role escalation; SQL injection and stored XSS; security headers and cookie flags. 21 requests, all as expected.

**How did you tamper with a token, and why did it fail?**
A JWT has three parts: header, payload and signature. I changed `Courier` to `Admin` in the payload (B04), and I altered the signature (B02). The signature is an HMAC of the other two parts with a secret key only the server has, so any change makes validation fail. The server answered 401.

**Why 401 for those and 403 for a courier deleting a shipment?**
401: the server can't trust who you are. 403: it knows you (valid courier token) but your role isn't allowed (delete needs Admin).

**What is an IDOR and which test showed it?**
Insecure direct object reference: reaching another user's data by changing an ID or using a route you shouldn't. B08 was a courier reading scan history (now 403). B09 was a courier uploading under another courier's ID (403, `COURIER_MISMATCH`).

**How did you test SQL injection and what proves it's safe?**
I put `' OR 1=1--` and `'; DROP TABLE ...` in the `city` filter (B12, B13). Both returned 200 with no items, and the list still worked afterwards. EF Core sends values as parameters, so the text is data, never SQL.

**Is the stored XSS test a pass?**
Yes. The script tag was saved (201) because it's just text, which is fine. The admin panel showed it as plain text and didn't run it, because Razor encodes output. The risk is on output, not input.

**What did the security headers do?**
`Content-Security-Policy` limits where scripts and content may load from. `X-Content-Type-Options: nosniff` stops browsers guessing file types. `X-Frame-Options: DENY` blocks clickjacking. `Referrer-Policy` limits what's sent on links. `Permissions-Policy` turns off camera, microphone and so on. No `Server` header, so the version isn't advertised.

**What did Burp find that you fixed?**
The anti-forgery cookie on the admin login had no `Secure` flag (F7). I wrote a failing test, set `SecurePolicy = Always`, and re-tested: the cookie now shows `secure; samesite=strict; httponly`.

**What do the cookie flags mean?**
`Secure`: sent over HTTPS only. `HttpOnly`: page scripts can't read it. `SameSite=Strict`: not sent on cross-site requests, which blocks most CSRF.

**How does the rate limit work, and what did Burp show?**
A fixed window: 5 login attempts per minute per IP. The sixth wrong password returned 429 (B06). It slows password guessing.

**Are you allowed to test any site with Burp?**
No. Only my own application on localhost. Testing anyone else's system without permission is illegal.

**What are the limits of what you did?**
Burp Community has no automatic scanner, so I tested by hand and by script. I didn't run the right partner key through Burp (to keep it out of screenshots). Couriers can still create and edit shipments (F8), which I accepted and documented.

**What would you do next with a paid Burp?**
Run the active scanner, and use Intruder to try many passwords or IDs automatically.
