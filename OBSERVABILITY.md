# Observability

Shared wiring: `ApexPost.Observability` (used by the API and the admin panel).

## Conventions

* Message templates with named properties, never string interpolation: `"Administrator {StaffId} signed in"`.
* Every event carries `Application`, `MachineName`, `EnvironmentName`, `TraceId`; API requests also `CorrelationId`, and `UserId` (an opaque id) when signed in.
* One request summary line per request (`UseSerilogRequestLogging`); headers, bodies and query strings are not logged.
* Levels and overrides are set in the `Serilog` section of `appsettings*.json`.

## Sinks

| Sink | Format |
|---|---|
| Console | Readable line with correlation and trace id |
| Rolling file `logs/apexpost-*-.json` | Compact JSON, daily, 7 kept, git-ignored |
| OTLP (when `Telemetry:OtlpEndpoint` is set) | Structured logs next to the traces |

## Never logged

Passwords, JWTs and bearer headers, API keys, signing keys, connection-string passwords, cookies, email addresses, phone numbers, recipient names, addresses, signatures.

Enforced by `SensitiveDataEnricher`, which masks by property name (also inside destructured objects and dictionaries) and by value shape.
Proof: `ApexPost.UnitTests/SensitiveDataEnricherTests.cs`. EF Core parameter values are logged as `?`.

## Traces and metrics

* OpenTelemetry instruments ASP.NET Core, HttpClient and SqlClient; W3C `traceparent` carries the trace from the admin panel to the API.
* Custom span `ScanBatch.Process`; custom metrics `apexpost.scans.uploaded` (counter) and `apexpost.scans.batch_size` (histogram).

Viewer (local, no cloud account):

```powershell
docker run --rm -p 18888:18888 -p 4317:18889 mcr.microsoft.com/dotnet/aspire-dashboard
```

## Sample

`docs/week6/log-sample.txt`. The "Reference for support" shown by the admin panel on an error is the same trace id as `@tr` in the API log
(see `docs/week6/admin-error-409.jpg`).

## Screenshots

| Screenshot | Shows |
|---|---|
| `docs/week6/trace-admin-api-sql.jpg` | One trace across admin panel → API → SQL |
| `docs/week6/trace-custom-span.jpg` | Custom span `ScanBatch.Process` under a request sent with `traceparent: 00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-01` |
| `docs/week6/logs-same-trace-id.jpg` | Log lines filtered by trace id `0af7651916cd43dd8448eb211c803191` |
| `docs/week6/metric-scans-uploaded.jpg` | Custom metric `apexpost.scans.uploaded` |
