# Performance Optimization and Bug Hunting Run Report

The review covered the cost of common collection operations and the failures that surface only on a second read, a replacement or a timeout.
The [run of December 24](#run-of-2026-12-24) covers the C# library for 4.3.
The [run of December 22](#run-of-2026-12-22) covers the F# functions for 4.3.
The [run of December 20](#run-of-2026-12-20) covers resource ownership, expiry, lazy reads and atomic transitions.
The [run of December 19](#run-of-2026-12-19) covers argument validation.
The [run of December 15](#run-of-2026-12-15) includes a separate review of the test code.
[[Performance-Optimization-and-Bug-Hunting]] lists the studies by date.

## Run of 2026-12-24

This run read all files of the C# library for 4.3.

- [[Bug-Hunting-Core-43]] lists the errors in locks, cleanup, numbers, dates and parallel loops. It names the pull request for each one.
- [[Performance-Everyday-Helpers-43]] compares 94 calls before and after [PR 375](https://github.com/Vasar007/Acolyte.NET/pull/375), [PR 376](https://github.com/Vasar007/Acolyte.NET/pull/376) and [PR 377](https://github.com/Vasar007/Acolyte.NET/pull/377).

[PR 395](https://github.com/Vasar007/Acolyte.NET/pull/395) moves the repeatable checks into the build. Points that need a decision have an issue.
These results describe a source build. They do not imply a package release.

## Run of 2026-12-22

This run covers the F# changes for 4.3 after [PR 349](https://github.com/Vasar007/Acolyte.NET/pull/349), [PR 350](https://github.com/Vasar007/Acolyte.NET/pull/350) and [PR 351](https://github.com/Vasar007/Acolyte.NET/pull/351).

- [[Bug-Hunting-FSharp-43]] explains a read after the end of a source, fixed in [PR 352](https://github.com/Vasar007/Acolyte.NET/pull/352). It also compares the new functions with FSharp.Core.
- [[Performance-FSharp-43]] shows how [PR 354](https://github.com/Vasar007/Acolyte.NET/pull/354) removes a lazy sequence from three functions. It also measures the new aggregates and task functions.

The review kept `ListEx.appendSingleton`, because the trial showed no clear gain. The new functions also stay as they are.
These results describe a source build. They do not imply a package release.

## Run of 2026-12-20

[[Performance-Lifetime-Baseline]] covers the six C# helpers from the 4.1 plan.
[PR 297](https://github.com/Vasar007/Acolyte.NET/pull/297) adds 27 cases and checks the results before timing.
The study includes the measurements, a chart and the reasons to keep the current lazy and atomic operations.

- [[Performance-Scope-Release]] shows how [PR 300](https://github.com/Vasar007/Acolyte.NET/pull/300) removes 88 bytes per release attempt.
- [[Performance-Dictionary-Updates]] shows how [PR 301](https://github.com/Vasar007/Acolyte.NET/pull/301) changes the cost of a live update.
- [[Bug-Hunting-Lifetime-and-Expiry]] covers [PR 302](https://github.com/Vasar007/Acolyte.NET/pull/302) and [PR 303](https://github.com/Vasar007/Acolyte.NET/pull/303). Checking initial entries adds a pass over the constructed dictionary.
- [[Performance-Integrated-Checks]] repeats the measurements through [PR 303](https://github.com/Vasar007/Acolyte.NET/pull/303). Both allocation savings held. The dictionary timings did not establish a general speedup.
- [[Performance-Dictionary-Construction]] measures [PR 305](https://github.com/Vasar007/Acolyte.NET/pull/305) separately. It checks values while copying an exact Dictionary. Large copies took 18% less time with tiered compilation off. With tiering on, the size of the gain was unclear.
- [[Performance-Unified-Scope]] compares the separate and unified scopes in [PR 311](https://github.com/Vasar007/Acolyte.NET/pull/311). The private list was faster in all six storage cases. ImmutableList saved 16 bytes with one item.

The review kept the reset lock and the scan of unrelated entries. Removing either would change observable behavior.
The [factory ownership question](https://github.com/Vasar007/Acolyte.NET/issues/290) remains open outside this release.
Register resources before disposal begins. The synchronous scope does not support late registration.
The switch does not track the owner. The study makes no throughput claim under contention.

The [merge on master](https://github.com/Vasar007/Acolyte.NET/commit/31573f6b4a67c6a5f07373aa28e9b61c5603ebc0) has the same tree as the measured candidate.
All four [builds](https://github.com/Vasar007/Acolyte.NET/actions/runs/50625867714) and [C# analysis](https://github.com/Vasar007/Acolyte.NET/actions/runs/50625867711) passed.
Debug and Release each passed 1,678 C# tests and 293 F# tests locally.
The SDK validated all three local packages against 4.0.0. The archive and library hashes matched in the example.
These results describe a source build. They do not imply a package release.

## Run of 2026-12-19

This run compared the [original guards](https://github.com/Vasar007/Acolyte.NET/tree/8744494bf1eb385284fb9f8b960ad000665a6ff9/Acolyte.NET/Libraries/Acolyte.CSharp/Assertions) with alternatives on .NET 10.

- [[Performance-Enum-Validation]] explains the cost of the first call, named flags and combinations.
- [[Performance-Collection-Guards]] compares null scans, unique arrays and failures at six duplicate positions.
- [Benchmark sources](https://github.com/Vasar007/Acolyte.NET/tree/36a1eda14cd6c66e339607a2fc1aa863d8212a20/Acolyte.Benchmarks) give the public calls and verification cases.

### Other checks

The review covered all 13 files under C# Assertions. The benchmark suite samples the public method families.
The setup, exception paths and type initialization differ from repeated successful calls.
The final build passed 1,639 C# tests and 293 F# tests in both Debug and Release.
The console example used all three locally built NuGet packages. The archive and library hashes matched the build.
All 30 scalar cases allocated zero managed bytes per warm call.
BenchmarkDotNet did not distinguish the value, nonempty string and void null checks from an empty method.
The iterator case still allocates an enumerator. The original explicit dictionary call boxed an integer.
The collection study checks the same dictionary as an `IReadOnlyDictionary` after the change.

| Area | Decision |
| --- | --- |
| Generic values, ranges and strings | Keep the platform guards and comparer. Operator comparisons can change the result for NaN. |
| Dates and durations | Keep the kind checks and timeout bounds. A null date still needs a valid requested kind. |
| Tasks | Keep the void guard for callers in async methods. A completed task and a faulted task have different paths. |
| GUIDs and floating-point values | Keep the lazy exception factory and the platform numeric predicates. |
| Types and URIs | Keep the assignment direction, disposal checks and the URI kind on the supplied object. |
| F# | The [Throw module](https://github.com/Vasar007/Acolyte.NET/blob/8744494bf1eb385284fb9f8b960ad000665a6ff9/Acolyte.NET/Libraries/Acolyte.FSharp/Functional/Throw.fs) checks nulls. It has no matching flag or collection scan. |

### Evidence

The [samples](https://raw.githubusercontent.com/wiki/Vasar007/Acolyte.NET/performance-optimization-and-bug-hunting/2026-12-19/measurements.csv)
include actual times, overhead and retained results in nanoseconds per operation.
Divide allocated bytes by allocation operations to estimate bytes per call.
A1 and A2 are the original. B1 and B2 use the new null checks and the rejected four-item reservation.
C1 and C2 measure the final duplicate guard. A3 and C3 compare the reservation boundary and larger arrays. The warm and scalar rows use the default runtime settings.
The longWarm, normalBase and normalFinal repeats explicitly enabled tiered compilation and dynamic PGO.
The collection jobs A, B and C set the tiered compilation switch to zero in the launch shell.
For the scalar and sequence groups, use three warmups and five iterations of 130 ms each.
The sample columns contain space-separated times for each phase. BenchmarkDotNet removes outliers from the retained results.
The [first calls](https://raw.githubusercontent.com/wiki/Vasar007/Acolyte.NET/performance-optimization-and-bug-hunting/2026-12-19/first-calls.csv)
use 100 ns units and a separate process for each sample.

## Run of 2026-12-15

The original review used [d8ea3ae4](https://github.com/Vasar007/Acolyte.NET/commit/d8ea3ae4bc3ce24c240dca4505d00361980e0ad6). Of 67 findings, 23 justified action, 37 needed a narrower claim or a specific caller and seven lacked support.
The first two pull requests reached [22e59ef6](https://github.com/Vasar007/Acolyte.NET/commit/22e59ef68ea59619c92ff372081effd494b75fe0). The follow-up reached [2c1eeb45](https://github.com/Vasar007/Acolyte.NET/commit/2c1eeb457d3f13fc84f8b645286d34d391494f1e).

### Sources

| Study | Question |
| --- | --- |
| [Expiry and timeouts](https://github.com/Vasar007/Acolyte.NET/wiki/Performance-Expiry-and-Timeouts) | Can the dictionary preserve a new value and reduce the cost of each scan? |
| [Collections, files and ranges](https://github.com/Vasar007/Acolyte.NET/wiki/Bug-Hunting-Collections-and-Ranges) | Which operations lose data or stop making progress? |
| [Test discovery and coverage](https://github.com/Vasar007/Acolyte.NET/wiki/Bug-Hunting-Test-Discovery) | Does a test name identify a single failure, and can the test detect it? |

### Changes

[PR 200](https://github.com/Vasar007/Acolyte.NET/pull/200) corrected F# append order and package dependencies. A separate C# consumer exercised the installed package.
[PR 201](https://github.com/Vasar007/Acolyte.NET/pull/201) fixed dictionary replacement, counters, timeout handling, repeated enumeration, file writes and numeric boundaries.
The review kept the minimum FSharp.Core dependency compatible with consumers that use the .NET 8 SDK.

| Follow-up | Result | Pull requests |
| --- | --- | --- |
| Streams and sequences | Separate temporary destinations and example keys from the operation. | [PR 202](https://github.com/Vasar007/Acolyte.NET/pull/202), [PR 203](https://github.com/Vasar007/Acolyte.NET/pull/203), [PR 212](https://github.com/Vasar007/Acolyte.NET/pull/212), [PR 217](https://github.com/Vasar007/Acolyte.NET/pull/217) |
| Numeric bounds | Identify each boundary and supply a repeatable sample. | [PR 204](https://github.com/Vasar007/Acolyte.NET/pull/204), [PR 213](https://github.com/Vasar007/Acolyte.NET/pull/213) |
| Concurrent collections | Control expiration and replacement. Observe the reverse map and the iterator. | [PR 205](https://github.com/Vasar007/Acolyte.NET/pull/205), [PR 214](https://github.com/Vasar007/Acolyte.NET/pull/214), [PR 215](https://github.com/Vasar007/Acolyte.NET/pull/215), [PR 216](https://github.com/Vasar007/Acolyte.NET/pull/216) |
| F# | Select collection, guard and cast cases separately. | [PR 206](https://github.com/Vasar007/Acolyte.NET/pull/206), [PR 207](https://github.com/Vasar007/Acolyte.NET/pull/207), [PR 220](https://github.com/Vasar007/Acolyte.NET/pull/220) |
| Waiting and cancellation | Identify the overload and detect a late callback. | [PR 208](https://github.com/Vasar007/Acolyte.NET/pull/208) |
| Examples and API comments | Distinguish the published package from the source build. | [PR 209](https://github.com/Vasar007/Acolyte.NET/pull/209) |

### Test results

The final Release run used two targets on Windows x64. The separate x86 run repeated the .NET Framework cases.
Each target ran its C# and F# suites separately.

| Target | C# | F# | Total |
| --- | ---: | ---: | ---: |
| .NET Framework 4.7.2 | 1,481 | 293 | 1,774 |
| .NET 8 | 1,505 | 293 | 1,798 |
| Both targets | 2,986 | 586 | 3,572 |

All 3,572 cases passed without skips. The x86 repeat passed 1,774 cases.
The two examples printed 5 and 14. The console example also printed three expected task errors and exited with code zero.

### Limits and later builds

Seven follow-up pull requests passed both AppVeyor jobs before merge. The other eight had local results and pending optional jobs at merge time.
AppVeyor build 55292555 after [PR 204](https://github.com/Vasar007/Acolyte.NET/pull/204) failed in the old cancellation test. The [test study](https://github.com/Vasar007/Acolyte.NET/wiki/Bug-Hunting-Test-Discovery) describes the subsequent reproduction.

The figures above describe the targets before [PR 221](https://github.com/Vasar007/Acolyte.NET/pull/221) moved the library to .NET 10.
The [3.0.0 release](https://github.com/Vasar007/Acolyte.NET/releases/tag/v3.0.0) shipped the .NET 10 libraries on December 17.
The [release workflow](https://github.com/Vasar007/Acolyte.NET/actions/runs/50176761448) published Acolyte.CSharp, Acolyte.FSharp and Acolyte.NET with their symbols.
The final retry found the existing files and uploaded nothing. Clean C# and F# consumers restored the signed packages from nuget.org.

[Issue 191](https://github.com/Vasar007/Acolyte.NET/issues/191#issuecomment-7875262671) is closed. GitHub Actions now publishes packages from a release.
An ordinary build of `master` no longer tries to publish the same version again.
See the [release guide](https://github.com/Vasar007/Acolyte.NET/blob/master/RELEASING.md) for the current process.
[issue 16](https://github.com/Vasar007/Acolyte.NET/issues/16) and [issue 17](https://github.com/Vasar007/Acolyte.NET/issues/17) track wider documentation and test coverage.
