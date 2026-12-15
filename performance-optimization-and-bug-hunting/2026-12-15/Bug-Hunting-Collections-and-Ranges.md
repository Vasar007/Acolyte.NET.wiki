# A second read that lost the first key

Given `[3, 5, 4, 2]`, a query that keeps the first number of each parity must return `[3, 4]`.
Calling `Any()` first left only `[4]` on the next pass. The source still contained every number.

- [Source](#source) links the query and its tests.
- [Point table](#point-table) follows state across calls.
- [A file that must survive a failed seek](#a-file-that-must-survive-a-failed-seek) covers the order of file operations.
- [A range that stopped advancing](#a-range-that-stopped-advancing) explains the 32-bit failure.
- [Result](#result) separates regression evidence from timing.

## Source

The [DistinctBy implementation](https://github.com/Vasar007/Acolyte.NET/blob/2c1eeb457d3f13fc84f8b645286d34d391494f1e/Acolyte.NET/Libraries/Acolyte.CSharp/Linq/DistinctBy.cs) validates its arguments at the call site.
Each enumeration now creates its own set of keys. The [tests](https://github.com/Vasar007/Acolyte.NET/blob/2c1eeb457d3f13fc84f8b645286d34d391494f1e/Acolyte.NET/Tests/Acolyte.CSharp.Tests/Linq/DistinctBy/DistinctByTests.cs) read the query twice after a partial read.
[PR 203](https://github.com/Vasar007/Acolyte.NET/pull/203) also tests two enumerators over the same query.

## Point table

| Point | Verdict | Place or reason |
| --- | --- | --- |
| Share one set across enumerators | Reject | An early read consumes the first key for a later pass. |
| Move argument validation into the iterator | Reject | Argument errors belong at the call site. A caller can skip enumeration. |
| Append an item to an F# collection | Fixed | The item belongs at the end. The original implementation failed 28 cases. See [PR 200](https://github.com/Vasar007/Acolyte.NET/pull/200). |
| Increment a shared counter and return its previous value | Fixed | A separate read and write let callers observe the same value. See [issue 196](https://github.com/Vasar007/Acolyte.NET/issues/196). |
| Trust a single platform for floating-point bounds | Reject | Two tests failed only in the 32-bit Release run. |

One concurrent trial made 200,000 calls. The original counter returned 40,493 distinct previous values.
The fixed counter returned 200,000. The original count depends on scheduling. The requirement is one distinct value per increment.

## A file that must survive a failed seek

A caller can request a rewind before saving a stream. Opening the destination too early can erase a file even though the source cannot rewind.
The [stream tests](https://github.com/Vasar007/Acolyte.NET/blob/2c1eeb457d3f13fc84f8b645286d34d391494f1e/Acolyte.NET/Tests/Acolyte.CSharp.Tests/IO/StreamExtensionsTests.cs) start with known content and make the seek throw.
The operation must report the error and keep the original bytes. For a missing destination, the corresponding test expects the path to remain unused.

[PR 202](https://github.com/Vasar007/Acolyte.NET/pull/202) covers overwrite protection. [PR 212](https://github.com/Vasar007/Acolyte.NET/pull/212) separates temporary paths and stream behavior from each test.
The test still chooses the starting position, calls the real save method and reads the destination.

## A range that stopped advancing

On the 32-bit .NET Framework runner, one range repeated 16,777,216. A separate sample returned zero from the half-open interval `[-double.Epsilon, 0)`.
The x86 console runner reproduced both failures. The [range factory](https://github.com/Vasar007/Acolyte.NET/blob/2c1eeb457d3f13fc84f8b645286d34d391494f1e/Acolyte.NET/Libraries/Acolyte.CSharp/Ranges/RangeFactory.cs) and the random sampler now round to the declared type before the comparison.
The same 22 focused tests passed after the change.

## Result

[PR 201](https://github.com/Vasar007/Acolyte.NET/pull/201) contains the C# fixes. The later tests keep the input data and observations separate from the setup.
These cases establish specific failures in result order, file contents and numeric bounds. They provide no timing claim.
See the [performance study](https://github.com/Vasar007/Acolyte.NET/wiki/Performance-Expiry-and-Timeouts) and the [run report](https://github.com/Vasar007/Acolyte.NET/wiki/Performance-Optimization-and-Bug-Hunting-Run-Report#run-of-2026-12-15).
