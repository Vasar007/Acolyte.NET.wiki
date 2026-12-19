# Avoid boxing in collection guards

For an array of 1,024 integers the original null scan allocated 24,608 bytes per call.
The revised guard allocated zero bytes after initialization.
For 1,024 distinct integers the duplicate check used about 60% less memory.
The main comparison covers successful calls and early failures with tiered compilation off.
The time columns show the two run medians separately. The order in each cell follows the run order.
The allocation columns show bytes per call in that same mode.

## Null checks

The [original guard](https://github.com/Vasar007/Acolyte.NET/blob/8744494bf1eb385284fb9f8b960ad000665a6ff9/Acolyte.NET/Libraries/Acolyte.CSharp/Assertions/Extensions/CollectionThrowExtensions.cs#L103) reads items through a non-generic enumerator.
That path boxes each integer. An array of references needs a scan but the guard can read its elements directly.

[PR 277](https://github.com/Vasar007/Acolyte.NET/pull/277) covers the change.
For an exact vector, list or dictionary type, the guard checks whether the element or value can be null.
It keeps one boolean per closed collection type. The first call can inspect the type and its generic arguments.
The shortcut requires the expected runtime type. An overridden enumerator can return different items.
The dictionary case also tests the same object through `IReadOnlyDictionary<int, int>`.
A `ReadOnlyDictionary` wrapper still needs a scan. An arbitrary sequence still uses its enumerator.

| Input, 1,024 items | Before, ns | After, ns | Before, B | After, B |
| --- | ---: | ---: | ---: | ---: |
| String array | 4,452 / 4,411 | 395 / 249 | 32 | 0 |
| Integer array | 12,191 / 12,064 | 5.8 / 5.2 | 24,608 | 0 |
| Integer list | 8,289 / 8,083 | 8.5 / 5.7 | 24,616 | 0 |
| Integer dictionary | 12,890 / 10,575 | 4.7 / 5.5 | 24,616 | 0 |
| Same dictionary as `IReadOnlyDictionary` | 8,328 / 8,019 | 0.9 / 1.1 | 24,616 | 0 |

An array of nullable integers still needs a scan. The tests check the first missing item, the reported name,
a list subclass that returns null and cleanup of an iterator. The guard keeps the original collection.
The numbers above do not apply to arbitrary implementations of the collection interfaces.

## Duplicate checks

[PR 278](https://github.com/Vasar007/Acolyte.NET/pull/278) covers the trade-off.
An empty array needs no set. A singleton still calls the comparer.
For larger arrays, the original set grew several times. A full reservation after four distinct elements saved memory on unique inputs.
It also raised allocations from 776 to 18,616 bytes for a duplicate at index 4 in a 1,024-item array.

The final version waits until the number of distinct items justifies the reservation.
It requests at most eight slots per distinct item and only reserves space for the whole array.
It leaves growth to [HashSet](https://github.com/dotnet/runtime/blob/v10.0.0/src/libraries/System.Private.CoreLib/src/System/Collections/Generic/HashSet.cs) above 1,024 items or 16 KiB of element data.
The limits bound the request. Buckets, metadata and rounding add memory.
The guard keeps a single pass over inputs of unknown length.

| Distinct integers | Before, ns | After, ns | Before, B | After, B |
| --- | ---: | ---: | ---: | ---: |
| 0 | 12.0 / 23.3 | 5.0 / 6.2 | 64 | 0 |
| 8 | 290 / 158 | 82.2 / 83.6 | 696 | 400 |
| 1,024 | 13,061 / 11,709 | 5,307 / 6,424 | 58,696 | 23,704 |

| First duplicate index in 1,024 items | Original, B | Four-item trial, B | Final, B |
| --- | ---: | ---: | ---: |
| 1 | 608 | 744 | 576 |
| 3 | 608 | 744 | 576 |
| 4 | 776 | 18,616 | 744 |
| 1,023 | 59,104 | 18,616 | 24,112 |

A follow-up run tested the boundary on the same input. At index 128 the original used 6,440 bytes and the new guard used 6,408.
At index 129 the reservation raised the cost from 6,440 to 24,112 bytes.
For a unique array of 1,025 or 4,096 integers the new guard saved only the 32-byte enumerator.
The reservation only helps within the stated limits.
Exception timing varied between runs. The failure table reports only allocations.
The trial with four items is a rejected alternative. The final choice limits the cost of early failure.

## Check with tiered compilation on

One extra run per version used the same arrays of 1,024 items with tiered compilation and dynamic PGO on.
The table reports median times and allocated bytes. The two configurations agree on the direction of the changes.

| Operation | Before, ns | After, ns | Before, B | After, B |
| --- | ---: | ---: | ---: | ---: |
| Check strings for null | 2,217 | 270 | 32 | 0 |
| Check integers for null | 7,318 | 1.1 | 24,608 | 0 |
| Check distinct integers | 12,138 | 5,945 | 58,664 | 23,704 |

Set `DOTNET_TieredCompilation=1` and `DOTNET_TieredPGO=1` for this check.
Use `--warmupCount 6 --iterationCount 9 --iterationTime 250 --launchCount 1` with these filters.

```text
--filter "*CollectionBenchmarks.References*1024*" "*CollectionBenchmarks.Values*1024*" "*CollectionBenchmarks.Duplicates*1024*"
```

## Method

The [benchmark project](https://github.com/Vasar007/Acolyte.NET/tree/36a1eda14cd6c66e339607a2fc1aa863d8212a20/Acolyte.Benchmarks) runs outside the package solution.
The host ran Windows 11 x64 on a Ryzen 9 5900X with .NET 10.0.16, SDK 10.0.405 and BenchmarkDotNet 0.15.8.
Start in the repository root at the linked benchmark revision.
For the original run, copy only the benchmark directory into a clean checkout at `8744494`.
For the final run, use the linked revision without changes. The rejected four-item trial was local.
The first comparison used four duplicate positions. The final project also covers positions 128 and 129.

```powershell
$env:DOTNET_TieredCompilation = '0'
dotnet run -c Release --project Acolyte.Benchmarks -- --filter "*CollectionBenchmarks*" "*EarlyDuplicateBenchmarks*" --launchCount 1 --warmupCount 3 --iterationCount 7 --iterationTime 150
```

The order was original, trial, trial, original. The null checks stayed the same in the final version.
After the trial exposed the early failure cost, two more runs covered the final duplicate guard.
Use the narrower filters `"*CollectionBenchmarks.Duplicates*"` and `"*EarlyDuplicateBenchmarks*"` for those runs.
The A3 and C3 runs used `"*EarlyDuplicateBenchmarks*"` and `"*LargeArrayBenchmarks*"` for the extra boundary checks.
Each median uses the samples that BenchmarkDotNet retained for that run.
The two-run spread matters most for short calls. For eight unique integers the two original runs took 290 and 158 ns.
Subnanosecond differences are too small to interpret.
The main tables describe this workload with tiered compilation off. They do not predict end-to-end application latency.
