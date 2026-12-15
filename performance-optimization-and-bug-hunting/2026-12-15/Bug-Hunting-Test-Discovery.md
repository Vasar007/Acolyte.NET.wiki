# Which tests detect a missing guard?

All 92 earlier F# cases passed after a temporary edit removed the body of `checkIfNullValue`.
The same edit failed three cases per target in the revised suite.
The difference came from calling each guard directly and testing its effect.

- [Source](#source) links the changed tests.
- [Point table](#point-table) records the deliberately broken examples.
- [Test selection](#test-selection) compares runner IDs with actual executions.
- [Coverage](#coverage) keeps the source and measurement tool fixed.
- [Limits](#limits) describes the remaining uncertainty in timeout tests.

## Source

The follow-up started at [22e59ef6](https://github.com/Vasar007/Acolyte.NET/commit/22e59ef68ea59619c92ff372081effd494b75fe0) after the library fixes.
The [guard tests](https://github.com/Vasar007/Acolyte.NET/blob/2c1eeb457d3f13fc84f8b645286d34d391494f1e/Acolyte.NET/Tests/Acolyte.FSharp.Tests/Functional/Throw/ThrowModuleTests.fs) pass the same parameter name to each guard and inspect the exception.
The [cast tests](https://github.com/Vasar007/Acolyte.NET/blob/2c1eeb457d3f13fc84f8b645286d34d391494f1e/Acolyte.NET/Tests/Acolyte.FSharp.Tests/Functional/Utils/CastAsTests.fs) test both the value and the object identity.

## Point table

| Deliberate change | Original gap | Result |
| --- | --- | --- |
| Remove one null guard | The earlier cases missed this guard. | Three cases failed on each target after [PR 207](https://github.com/Vasar007/Acolyte.NET/pull/207). |
| Compare exact types instead of accepting an interface | The original 42 cast cases passed. | Both new interface cases failed after [PR 220](https://github.com/Vasar007/Acolyte.NET/pull/220). |
| Return an array copy | Equal contents can hide lost identity. | Eighteen cases detected the copy. |
| Read an extra item | A result alone cannot show where enumeration stopped. | Two cases detected the extra read. |

## Test selection

The initial 42 cast executions had only 11 runner IDs per target. Some labels included functions.
The new sources supply simple inputs. Each of the 44 filters selected one case on each target.
The final F# run exposed 293 IDs for 293 cases per target.

[PR 206](https://github.com/Vasar007/Acolyte.NET/pull/206) separated collection examples. [PR 208](https://github.com/Vasar007/Acolyte.NET/pull/208) gave the timeout overloads separate names.
The [timeout suite](https://github.com/Vasar007/Acolyte.NET/blob/2c1eeb457d3f13fc84f8b645286d34d391494f1e/Acolyte.NET/Tests/Acolyte.CSharp.Tests/Threading/Tasks/Timeouts/TaskTimeoutTests.cs) still calls the overload under test and observes cancellation before cleanup.

## Coverage

A separate experiment used the same library sources and coverage collector on both sides.
C# reached 965 of 3,404 executable lines instead of 941. F# reached 74 of 83 instead of 56.
The later source and collector changed the totals. A direct percentage comparison with those later runs mixes different measurements.

## Limits

An earlier .NET 8 build hit the five-second deadline on a cancellation test.
After [PR 208](https://github.com/Vasar007/Acolyte.NET/pull/208), a local probe kept two workers busy for 6.5 seconds. Three runs passed all 12 cases each.
The server log does not identify the cause of the delay. The local result covers the reproduced scheduling condition.
The [run report](https://github.com/Vasar007/Acolyte.NET/wiki/Performance-Optimization-and-Bug-Hunting-Run-Report#run-of-2026-12-15) gives the target versions and full suite counts.
