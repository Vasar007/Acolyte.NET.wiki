# Performance Optimization and Bug Hunting Run Report

The review covered the cost of common collection operations and the failures that surface only on a second read, a replacement or a timeout.
The [run of December 15](#run-of-2026-12-15) includes a separate review of the test code.
[[Performance-Optimization-and-Bug-Hunting]] lists the studies by date.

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
The [repository](https://github.com/Vasar007/Acolyte.NET) gives the current build commands. A merge and a package release are separate events.
[issue 16](https://github.com/Vasar007/Acolyte.NET/issues/16) and [issue 17](https://github.com/Vasar007/Acolyte.NET/issues/17) track wider documentation and test coverage.
