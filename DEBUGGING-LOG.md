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

## 2. Conditional breakpoint and tracepoint

Pending (needs a Visual Studio session).

## 3. Visual Studio Diagnostic Tools

Pending (needs a Visual Studio session).
