# Which enum checks need a cache?

Keep the per-type metadata in `ThrowIfUndefined`. The uncached scan took less time on the first call.
For repeated flag combinations the uncached scan took much longer and allocated an array on each call.
This study covers successful calls to the [guard at 8744494](https://github.com/Vasar007/Acolyte.NET/blob/8744494bf1eb385284fb9f8b960ad000665a6ff9/Acolyte.NET/Libraries/Acolyte.CSharp/Assertions/Extensions/EnumThrowExtensions.cs).

## What counts as a valid value?

For an ordinary enum the guard calls [Enum.IsDefined](https://learn.microsoft.com/en-us/dotnet/api/system.enum.isdefined?view=net-10.0).
The [.NET 10 implementation](https://github.com/dotnet/runtime/blob/v10.0.0/src/libraries/System.Private.CoreLib/src/System/Enum.cs) already uses metadata for the enum.
An extra table of named values duplicates that work.

For flags the caller can combine whole declarations. With only 3 and 6 declared, the guard accepts 7 and rejects 1.
A mask of all known bits also accepts 1. Subtracting 6 from 7 leaves 1 and incorrectly rejects 7.
Match each group against the original input and remove its bits from the remainder.
Zero needs its own name. [The runtime discussion](https://github.com/dotnet/runtime/issues/127998) covers the difference between names and combinations.

The library keeps two masks, two booleans and an array reference per closed enum type.
It stores one 64-bit entry per distinct composite group that the individual bits cannot cover.
The common path checks the masks. The other path scans those groups at most once.
For the overlap fixture this adds three entries, or 24 bytes of array data plus the header.
The independent flags need no composite entries. The runtime can share the empty array.
These counts describe the fields and array data. They exclude runtime type data, padding and object headers.
The number of possible combinations does not determine the size of the cache.

## First call

Each cell gives the median milliseconds from 12 fresh processes. The input was 7.
Each process called the guard on a different enum first to load the library.
The method order reversed on each pass. The clock started immediately before the first delegate invocation.
The interval includes compilation and initialization in that call. It excludes process startup and fixture construction.

| Shape | Library | No cache | Exact name first | Cached declarations |
| --- | ---: | ---: | ---: | ---: |
| Plain | 0.631 | 0.434 | 0.229 | 0.503 |
| Independent | 0.804 | 0.503 | 0.697 | 0.578 |
| Overlap | 0.791 | 0.508 | 0.700 | 0.568 |

These are first-use costs in isolated processes. They include work shared by later calls.
The probe records thread allocations. It does not measure retained heap size.
For a single named value an exact lookup has a clear advantage. The library also supports combinations.

## Repeated calls

The table shows one run with four warmup iterations and nine measurement iterations.
Each cell gives the median nanoseconds per successful call after the overhead adjustment.
This run used the default .NET 10 settings for tiered compilation, as did the first-call probe.
Some of the uncached measurements still changed during the run. The repeat below covers this effect.
The three flag types each have a named input and an unnamed combination.
The long signed case sets the high bit.

| Input | Library | No cache | Exact name first | Cached declarations |
| --- | ---: | ---: | ---: | ---: |
| Plain named | 1.91 | 35.04 | 1.38 | 2.06 |
| Independent combination | 1.82 | 225.52 | 452.59 | 1.85 |
| Independent named | 1.07 | 226.90 | 2.06 | 1.31 |
| Overlap combination | 1.93 | 211.62 | 218.77 | 1.37 |
| Overlap named | 1.72 | 206.21 | 2.21 | 0.84 |
| Ordinary named | 3.40 | 34.28 | 2.56 | 2.75 |
| Sparse named | 3.86 | 37.30 | 2.72 | 3.02 |
| Signed combination | 1.07 | 209.32 | 204.46 | 1.99 |
| Signed named | 1.07 | 214.27 | 2.83 | 1.73 |

The uncached scan reads the attribute on every call. For flags it also copies the declarations.
The exact-name variant does this only after a lookup fails.
Both allocate 32 bytes per unnamed byte combination and 56 bytes per unnamed long combination.
The two cached methods allocate zero managed bytes per warm call.
Timings below a few nanoseconds are sensitive to runtime and processor noise.
See the [samples](https://raw.githubusercontent.com/wiki/Vasar007/Acolyte.NET/performance-optimization-and-bug-hunting/2026-12-19/measurements.csv) for the spread and the overhead adjustment.

A short cached array was competitive for the overlapping groups.
The current guard checks independent bits in constant time and scans only the remaining groups.
The simpler array scan can visit every declaration on each combination.
We kept the guard because the simpler scan did not win consistently across enum shapes.

## Longer warmup

For the independent byte combination, the original run had short measurement intervals.
The uncached scan fell from about 280 to 214 ns during measurement.
A repeat used 12 warmup iterations, 9 measurement iterations and a target of 400 ms per iteration.
It explicitly enabled tiered compilation and dynamic profile-guided optimization.

| Method | Median, ns | Range of retained samples, ns | Bytes per call |
| --- | ---: | ---: | ---: |
| Library | 1.0 | 0.98 to 1.32 | 0 |
| No cache | 236 | 218 to 245 | 32 |
| Exact name first | 241 | 236 to 252 | 32 |
| Cached declarations | 2.3 | 2.20 to 2.31 | 0 |

The gap between the two uncached methods shrank. The size of that gap was sensitive to the warmup.
The advantage of caching combinations remained. The first call and the warm loop do not establish an exact break-even point.
A caller that only needs an exact name can call `Enum.IsDefined` directly.

## Reproduce the study

Use Windows 11 x64, Ryzen 9 5900X, SDK 10.0.405, .NET 10.0.16 and BenchmarkDotNet 0.15.8.
Run one Release job at a time without a debugger.
See [the benchmark project](https://github.com/Vasar007/Acolyte.NET/tree/36a1eda14cd6c66e339607a2fc1aa863d8212a20/Acolyte.Benchmarks) for the fixtures and commands.

```shell
dotnet run -c Release --project Acolyte.Benchmarks -- --filter "*EnumBenchmarks*" --launchCount 1 --warmupCount 4 --iterationCount 9 --iterationTime 160
dotnet Acolyte.Benchmarks/bin/Release/net10.0/Acolyte.Benchmarks.dll --first Independent Guard
```

For the repeat, set `DOTNET_TieredCompilation=1` and `DOTNET_TieredPGO=1`.
Use `--filter "*EnumBenchmarks*Independent*Combination*"`, `--warmupCount 12` and `--iterationTime 400`.
The alternatives check the same expected inputs before the timed loop.
The first-call probe runs separately. The uncached variants still use the .NET runtime cache.
A difference near the cost of an empty call does not establish a useful speedup.
The results describe these inputs on one machine. Other call patterns need their own measurements.
