# ApexPost Admin panel

Project `ApexPost.Admin` (Blazor Web App). It talks only to `ApexPost.Api`; it has no reference to the database layers.

## Run

1. API: `dotnet run --project ApexPost.Api --launch-profile https` (https://localhost:7153)
2. Admin: `dotnet run --project ApexPost.Admin --launch-profile https` (https://localhost:7119)
3. Sign in with an active **Administrator** account (local demo accounts: see README).

`Api:BaseAddress` in `appsettings.json` points at the API.

## Decisions

| Decision | Choice | Reason |
|---|---|---|
| Hosting | Server-side rendering with Interactive Server pages | The JWT never reaches the browser's JavaScript or storage. |
| Login page | Static SSR | Writing the auth cookie needs the HTTP response. |
| API access | Week 4 typed client (`ApexPost.Client`) through `AdminApi` | One place adds the token and maps errors. A `DelegatingHandler` cannot reach circuit state. |
| Session | HttpOnly, Secure, SameSite=Strict `__Host-` cookie that expires with the token, no sliding renewal | The session cannot outlive the token. |
| UI | Plain Bootstrap | No third-party component library to audit. |
| Validation | Presence in the form; format and range rules only in the API | One source of truth; the API's `ValidationProblemDetails` are shown per field. |
| Status | Read only | The API allows status changes by couriers only (scans drive the lifecycle). |

## Pages

| Route | Purpose |
|---|---|
| `/login` | Sign in |
| `/shipments` | List, filter by status and city, paging |
| `/shipments/new` | Create |
| `/shipments/{tn}` | Details, scan history, delete with confirmation |
| `/shipments/{tn}/edit` | Update |

## Expired token

The cookie expires at the token's `exp`, so a new request is redirected to `/login`. If the API answers 401 during an open
circuit, `AdminApi` navigates to `/session-expired`, which clears the cookie and shows "Your session expired".

## Errors

| Status | What the user sees |
|---|---|
| 400 | Each field message from `ValidationProblemDetails` |
| 401 | Signed out, back to login |
| 403 | "Not allowed" (for example a non-administrator signing in) |
| 404 / 409 | The API's `detail` text and a support reference (the trace id) |
| API down | "API unreachable" |

Screenshots: `docs/week6/admin-*.jpg`.
