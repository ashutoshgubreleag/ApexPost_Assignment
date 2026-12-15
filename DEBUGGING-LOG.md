# Week 6 Debugging Log

## 1. Memory leak found from a dump

The leak was **planted on purpose** (branch `week6-debug-demo`, commit `0d00f0f`), as the brief allows. It is not on the main branch.

| | |
|---|---|
| Symptom | API private memory grew from 34 MB to 186 MB after 5000 requests and did not come down. |
| Hypothesis | Something keeps per-request objects alive. |
| Tools | `Get-Process` memory, `dotnet-dump collect`, `dumpheap -stat`, `dumpheap -type`, `gcroot` |
| Evidence | `docs/week6/dump-analysis.txt`: 12,236 `System.Byte[]` holding 104.7 MB; 5,005 `RecentRequests+Snapshot` objects, one per request; `gcroot` leads to a static `ConcurrentDictionary`. |
| Root cause | A static dictionary gained an entry (with a 20 KB buffer) on every request and was never trimmed. |
| Fix | A queue bounded to 100 paths, no buffers (commit `dbde092`). Same load: 34 MB to 78 MB, `Byte[]` 4.7 MB, no `Snapshot` objects. |
| Regression test | `RecentRequestsTests.Remember_ManyRequests_NeverExceedsCapacity` |

The dump files were deleted after analysis and are never committed (they contain memory, including secrets).

## 2. Conditional breakpoint: a delivered parcel stuck at OutForDelivery

The bug was **planted on purpose** (branch `week6-debug-vs`, commit `ccafefb`). It is not on the main branch.

| | |
|---|---|
| Symptom | After a courier's offline queue was uploaded, the parcel showed `OutForDelivery` although a `Delivered` scan existed. `scripts/debug-repro.ps1 -Case status` prints it. |
| Hypothesis | The status only moves forward, so the scans must be applied in a different order from the one they happened in. |
| Tools | Visual Studio conditional breakpoint on `shipment.AdvanceFor(scan.ScanType)` with the condition `scan.ScanType == ScanType.Delivered`; Locals window. |
| Evidence | It stopped on the `Delivered` scan with `shipment.Status = InTransit`. `ordered[0]` was `Delivered` and `ordered[1]` was `OutForDelivery`. |
| Root cause | The batch was applied in upload order, newest first. `Delivered` is not a legal move from `InTransit`, so it was ignored without an error; then `OutForDelivery` was applied. |
| Fix | Sort the batch by `ScannedAt` before applying (commit `5c056cb`). |
| Regression test | `DebugRegressionTests.UploadScans_BatchListedNewestFirst_StillEndsDelivered`. Before: `Expected Delivered, Actual OutForDelivery`. After: passes (`docs/week6/debug-regression-before.txt`, `debug-regression-after.txt`). |

![Symptom in PowerShell](docs/week6/debug-1-symptom.png)
![Conditional breakpoint stop](docs/week6/debug-1-locals.png)
![Status and scan order](docs/week6/debug-1-breakpoint.png)

A tracepoint (a breakpoint that logs a message and keeps running) was set on the same line. Its output was not captured, so the breakpoint is the evidence here.

## 3. Diagnostic Tools: listing shipments slows down as the page grows

The bug was **planted on purpose** (same branch and commit).

| | |
|---|---|
| Symptom | Listing shipments needs more database work for every extra row. |
| Hypothesis | The list runs one query per shipment (N+1). |
| Tools | Visual Studio Performance Profiler, **Database** tool, while running `debug-repro.ps1 -Case list`. |
| Evidence | For 14 shipments: one `COUNT`, one query for the page of IDs, then 14 almost identical `SELECT` queries, one per shipment. |
| Root cause | `TrackingQueries.ListAsync` loaded the IDs, then queried each shipment's row and latest scan in a loop. |
| Fix | One projection query for the whole page, as before the bug (commit `5c056cb`). Five rows now need 2 queries, not 7. |
| Regression test | `DebugRegressionTests.ListAsync_FiveShipments_UsesAtMostTwoQueries` (counts SQL commands). Before: `Actual: 7`. After: passes. |

![Database queries in the profiler](docs/week6/debug-2-queries.png)

## Planted bugs

All three bugs were created on purpose for these exercises, on branches that are never merged: `week6-debug-demo` (memory leak) and `week6-debug-vs` (status order, N+1). Their regression tests are on the main branch.
