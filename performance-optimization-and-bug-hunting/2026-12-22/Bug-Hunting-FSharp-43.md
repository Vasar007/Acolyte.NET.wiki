# Bug hunt in the F# functions of Acolyte.NET 4.3

The search found one error in an existing function. The comparison of the new collection functions with FSharp.Core found no difference.
[[Performance-FSharp-43]] has the measurements for the same code.

## A read after the end

`SeqEx.skipSafe` skips up to a given number of items. If the source had fewer items, the function asked the source for one more item after its end.
An ordinary collection answers with false again. A source that waits for new data can answer with an item.

The test client read from a queue with two messages and skipped up to five. A third message, `late`, arrived after the queue reported its end.
Version 4.2.0 returned `["late"]`, although this item belongs to the skipped part. The fixed version returns an empty list.

[PR 352](https://github.com/Vasar007/Acolyte.NET/pull/352) ends the result as soon as the source ends. The new test counts the reads and fails on the old code.
A skip of 20 million items also worked on a stack of 256 KiB, in Debug and in Release.

## Comparison with FSharp.Core

A [generated comparison](https://raw.githubusercontent.com/wiki/Vasar007/Acolyte.NET/performance-optimization-and-bug-hunting/2026-12-22/fsharp-comparison.fs) runs each new function and its standard counterpart on the same source.
The source records its start, each `MoveNext` and its disposal. It can fail at each of these steps. A callback can also fail.

- 60,000 random inputs gave 451,263 comparisons with the seed 4300.
- The inputs hold up to seven values, including NaN with both signs, both infinities and both zeros.
- The results, the exceptions, the order of the reads and the disposal were the same with FSharp.Core 8.0.403 and 11.0.102.
- The skip and append functions for lists and arrays also gave the expected items.
- The comparison does not count successful reads of `Current`. The repository tests check that each item is read once.

The sign of a computed NaN is the one exception. The compiler can swap the operands of an addition, so the comparison treats every computed NaN as equal.

## Null checks for F# types

`Utils.nullableReferenceToOption` accepts only types that allow null. A trial of a wider constraint also accepted F# records and unions.
It broke the build of an F# library with a signature file. The inferred constraint did not match the public signature of that library.
[PR 351](https://github.com/Vasar007/Acolyte.NET/pull/351) keeps the constraint and [documents](https://github.com/Vasar007/Acolyte.NET/blob/master/Docs/Acolyte.NET%20-%20Nullable%20values%20and%20options.md) `Option.ofObj` for these types.

## Limits

- The comparison covers small inputs of floats and integers on one thread.
- A separate client tested more items than an integer can count. That test is too slow for the test suite.
