# Bug hunt in the C# library of Acolyte.NET 4.3

A review of all library files found errors in locks, cleanup, dates, numbers, enums and text. Each fix has a test that fails on the old code.
[[Performance-Everyday-Helpers-43]] has the measurements for the same release. [[Bug-Hunting-FSharp-43]] covers the F# library.

## Calls that never end

- Two threads that called `a.UnionWith(b)` and `b.UnionWith(a)` on two `ConcurrentHashSet` objects waited for each other forever. Eleven operations had this risk.
- Asynchronous disposal returned to the thread of the caller. An application that blocked this thread waited forever.
- `CancelIfFaulted` missed the failure of a pooled value task, so the other work continued.

[PR 370](https://github.com/Vasar007/Acolyte.NET/pull/370) corrects all three.
Its first solution for the sets was not complete. It copied the other set too early, so a removed item came back in a rare order of events.
[PR 403](https://github.com/Vasar007/Acolyte.NET/pull/403) reads both sets at one moment. If the lock of the other set is busy, the operation gives up its own lock and tries again.
4.7 million comparisons of sets that are never equal gave no wrong answer, and 9.4 million crossed operations ended without a deadlock.

## Resources with the wrong owner

[PR 371](https://github.com/Vasar007/Acolyte.NET/pull/371) corrects three cases. An abandoned object released its unmanaged memory twice.
`DisposeAndClearSafe` disposed a value that another thread had taken. `UnregisterHandler` left an equal handler subscribed.

## Wrong results

| Call | Earlier result | Change |
| --- | --- | --- |
| `InverseComparer` with a comparer that returns `int.MinValue` | Not reversed | [PR 372](https://github.com/Vasar007/Acolyte.NET/pull/372) |
| `ToSingleString` for items with empty text | The text for an empty collection | [PR 372](https://github.com/Vasar007/Acolyte.NET/pull/372) |
| `PositiveReverse` of some numbers | The highest byte was missing | [PR 372](https://github.com/Vasar007/Acolyte.NET/pull/372) |
| `TwoWayDictionary` with a failing comparer | One half of a pair stayed | [PR 374](https://github.com/Vasar007/Acolyte.NET/pull/374) |
| Checked casts of `Int128` and `Half` | A wrong number without an exception | [PR 393](https://github.com/Vasar007/Acolyte.NET/pull/393) |
| `Percent` of 1e307 and 1e307 | Infinity | [PR 393](https://github.com/Vasar007/Acolyte.NET/pull/393) |
| `RoundUp` in the hour that occurs twice in autumn | One hour too late in UTC | [PR 393](https://github.com/Vasar007/Acolyte.NET/pull/393) |
| `XDocumentParser` with German settings | `1.5` became 15 | [PR 396](https://github.com/Vasar007/Acolyte.NET/pull/396) |
| `NumberOfDigits(10)` | 1 | [PR 396](https://github.com/Vasar007/Acolyte.NET/pull/396) |
| `IsAddedNotGotten` for a shared object | Two callers believed that they stored it | [PR 397](https://github.com/Vasar007/Acolyte.NET/pull/397) |

The [upgrade guide](https://github.com/Vasar007/Acolyte.NET/blob/master/Docs/Acolyte.NET%20-%20Upgrading.md#c-results-in-43) lists each changed result.

## Parallel loops

If the source of a loop failed, the loop ended while callbacks still ran. After a cancellation, it read the source to its end.
[PR 394](https://github.com/Vasar007/Acolyte.NET/pull/394) gives all 40 overloads one rule: start no more callbacks, wait for the running ones, then report the failure of the source first.
[PR 401](https://github.com/Vasar007/Acolyte.NET/pull/401) corrects one case of the `Safe` loops. They now keep the failure of a callback inside also after a canceled source.

## Method

- Stress runs with two threads, failing comparers and sources, a real time zone, finalizer runs and generated input.
- A comparison of the changed calls with the earlier library: 501 comparisons with about 2.1 million calls. Only three enums that C# cannot declare differed.
- Deliberate faults in the reviewed changes. The tests detected all 144 of them.
- The tests ran 54% of the library lines before the review and run 78% now.

## Regular checks

[PR 395](https://github.com/Vasar007/Acolyte.NET/pull/395) adds the checks that a program can repeat.
Each build compares the public API with the last release and runs two clients of the packages. It also runs a trimmed client on Linux and each benchmark setup, and it shows the line coverage.
Deliberate faults, the comparison with an older library and the timing runs stay manual checks. [Issue 391](https://github.com/Vasar007/Acolyte.NET/issues/391) asks if a regular run is useful.

## Open questions

These points need a decision, because a change can surprise present callers.

- [LINQ conflicts](https://github.com/Vasar007/Acolyte.NET/issues/383)
- [spelling of public names](https://github.com/Vasar007/Acolyte.NET/issues/384)
- [the expiry scan](https://github.com/Vasar007/Acolyte.NET/issues/385)
- [safe loops after a cancellation](https://github.com/Vasar007/Acolyte.NET/issues/386)
- [trim annotations](https://github.com/Vasar007/Acolyte.NET/issues/387)
- [earlier disposal names](https://github.com/Vasar007/Acolyte.NET/issues/388)
- [special input](https://github.com/Vasar007/Acolyte.NET/issues/389)
- [custom indexes](https://github.com/Vasar007/Acolyte.NET/issues/390)

## Limits

- No run used macOS, an ARM processor or a real database server.
- Some simple overloads still have no test.
