# Performance Optimization and Bug Hunting

The review found lost dictionary entries, unnecessary timers and tests that passed even with a missing argument guard.
Each study links to the code, the tests and the changes that explain the result.

The date is the start of the run. The wiki repository keeps its studies under `performance-optimization-and-bug-hunting/<date>/`.

## Run report

| Source | Result | Page |
| --- | --- | --- |
| All runs | Findings, changes, measurements and open questions for Acolyte.NET. | [[Performance-Optimization-and-Bug-Hunting-Run-Report]] |

## 2026-12-24

| Source | Result | Page |
| --- | --- | --- |
| Everyday C# helpers for 4.3 | 60 of 94 calls are faster and none is slower. 49 calls allocate less. | [[Performance-Everyday-Helpers-43]] |
| C# library for 4.3 | The review found deadlocks, double cleanup, lost data in checked casts and wrong results for special values. | [[Bug-Hunting-Core-43]] |

## 2026-12-22

| Source | Result | Page |
| --- | --- | --- |
| F# collections and tasks | A skip in a list needs no memory. Array copies need 52 to 80% less for 1,024 items. | [[Performance-FSharp-43]] |
| F# functions for 4.3 | One function read past the end of its source. A comparison with FSharp.Core found no other difference. | [[Bug-Hunting-FSharp-43]] |

## 2026-12-21

| Source | Result | Page |
| --- | --- | --- |
| C# helpers | The study compares duration ranges, byte conversions, white space and parent names with direct calls. | [[Performance-Helper-Costs]] |
| Release 4.2 | The follow-up measures existing calls and additional inputs across the affected areas. | [[Performance-Release-42]] |
| Combined changes for 4.2 | The benchmark suite repeats the measurements after the fixes and optimizations. | [[Performance-Integrated-42]] |

## 2026-12-20

| Source | Result | Page |
| --- | --- | --- |
| Resource ownership and concurrency | 27 cases cover scope cleanup, live dictionary entries, lazy reads and atomic transitions. | [[Performance-Lifetime-Baseline]] |
| Resource release | Both scopes save 88 bytes per release attempt in the measured cases. | [[Performance-Scope-Release]] |
| Dictionary updates | Passing the factory argument directly saves 168 bytes per hit. | [[Performance-Dictionary-Updates]] |
| Cleanup and expiry | A trace failure skipped cleanup. A null entry blocked reads. Validation adds work during construction. | [[Bug-Hunting-Lifetime-and-Expiry]] |
| Integrated checks | Both allocation savings held after the bug fixes. Timing varied by operation. | [[Performance-Integrated-Checks]] |
| Dictionary construction | A checked copy of 100,000 entries fell from 7.26 to 5.94 ms with tiered compilation off. | [[Performance-Dictionary-Construction]] |
| Unified scope | The synchronous cases saved 32 bytes per scope. The study also compares List and ImmutableList. | [[Performance-Unified-Scope]] |

## 2026-12-19

| Source | Result | Page |
| --- | --- | --- |
| Enum validation | The per-type cache costs more on the first call. Repeated flag combinations need no array allocation. | [[Performance-Enum-Validation]] |
| Collection guards | Null checks on integer arrays no longer box every item. The duplicate guard limits its initial reservation. | [[Performance-Collection-Guards]] |

## 2026-12-15

| Source | Result | Page |
| --- | --- | --- |
| Expiry and timeouts | A lookup in 1,024 entries took 14.6 microseconds instead of 39.0. Completed tasks left no active delay timers. | [[Performance-Expiry-and-Timeouts]] |
| Collections, files and ranges | Tests exposed lost keys on a second pass, file truncation after a failed seek and a repeated x86 range value. | [[Bug-Hunting-Collections-and-Ranges]] |
| Test discovery and coverage | All 293 F# cases can run separately. Two new cases detect a type comparison that rejects valid interfaces. | [[Bug-Hunting-Test-Discovery]] |
