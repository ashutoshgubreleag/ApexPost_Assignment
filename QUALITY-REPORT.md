# Week 6 Quality Report

## Setup

- SonarQube Community Build 26.11 in Docker on `localhost:9001`.
- Scan: `scripts/sonar-scan.ps1` (SonarScanner for .NET, all tests, coverlet OpenCover coverage). Migrations, generated clients and `wwwroot/lib` are excluded.
- C# quality profile: **Sonar way comprehensive** (321 rules). The default "Sonar way core" (121 rules) has no cognitive complexity rule, so both baseline and after scans use the wider set.
- Baseline is `main` (project `apexpost-baseline`); after is `week6-security-admin` (project `apexpost`, new code measured against `main`).

## Before and after

| Measure | Before (`main`) | After |
|---|---|---|
| Bugs | 6 | 0 |
| Vulnerabilities | 4 | 0 (all four justified below) |
| Security hotspots | 0 | 0 |
| Code smells | 131 | 103 |
| Blocker issues | 0 | 0 |
| Critical issues | 25 | 0 (fixed or justified) |
| Coverage, overall | 78.9% | 77.2% |
| Coverage, new code | n/a | 94.5% |
| Duplicated lines | 1.2% | 1.1% |
| Technical debt | 646 min (0.2%) | 486 min (0.1%) |
| Quality gate | not defined | **Passed** |

The SonarQube summary page groups issues by software quality, so its counts differ from the rows above:

| Open issues on the summary page | Before | After |
|---|---|---|
| Security | 20 | 0 |
| Reliability | 44 | 14 |
| Maintainability | 110 | 89 |

Overall coverage fell by 1.7 points while about 900 lines of code were added, mostly Blazor pages. The new code itself is 94.5% covered.

## Quality gate "ApexPost Week 6"

| Condition on new code | Fails when |
|---|---|
| Coverage | below 70% |
| Blocker issues | more than 0 |
| Critical issues | more than 0 |
| Duplicated lines | above 3% |
| Security hotspots reviewed | below 100% |

## Fixed

| Rule | What | Change |
|---|---|---|
| S3776 (Critical) | `ShipmentTrackingService.UploadScansAsync`, complexity 18 | Split into `Triage` (classify scans) and `StoreAsync` (save, with the race fallback) |
| S3776 (Critical) | `OutboxService.SyncPendingAsync`, 20 | Outcome marking moved to `Record` |
| S3776 (Critical) | `SyncWorker.RunAsync`, 24 | Push loop moved to `PushPendingAsync` and `Apply` |
| S1994 (Critical) | `ConcurrencyRetry` loop counter | Plain `while` with an explicit increment |
| S5256 (4 bugs) | Tables without headers | Header rows added |
| S3903 (2 bugs) | Types outside a namespace | Namespace added |
| S6853 (7 smells) | Empty labels used as spacers | Replaced with a hidden spacer |
| S9379 (smell) | `autofocus` on login | Removed |

The three refactors keep behaviour: all tests passed before and after.

## Justified, not changed

| Rule | Where | Reason |
|---|---|---|
| S6967 (16 Critical) | MVC controllers | `ModelState` is validated once by the global `ValidationFilter`; a per-action check would be unreachable. `ApexPost.MVC/GlobalSuppressions.cs` |
| S4502 (3 vulnerabilities) | `HomeController` error pages | They change nothing, and failed POSTs are re-executed there |
| S4502 | `SyncController` | Authenticated by a device key header, not cookies, so CSRF does not apply |
| S2245 (vulnerability) | `HistoricalDataSeeder` | Fictional demo data needs a fixed seed; nothing secret |
| S3776 (63) | `HistoricalDataSeeder.SeedHistoryAsync` | Development-only generator; splitting it risks changing the seeded data |
| S3776 (30) | Offline store harness script | Console demo, no production path. Marked **Accepted** in SonarQube with a comment |

Suppressions in code use `[SuppressMessage]` with the reason beside them.

## Still open

103 code smells of Major severity and below, the largest group being 30 unused private setters (S1144) that EF Core needs to load entities.

## Screenshots

Before (`main`):

![SonarQube summary of main](docs/week6/sonar-before.jpg)

After (`week6-security-admin`):

![SonarQube summary after the fixes](docs/week6/sonar-after.jpg)

New code against the gate:

![New code passes the quality gate](docs/week6/sonar-new-code.jpg)

Gate definition:

![ApexPost Week 6 quality gate conditions](docs/week6/sonar-quality-gate.jpg)
