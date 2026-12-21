# Bug hunt and measurements for Acolyte.NET 4.2

The [initial study](https://github.com/Vasar007/Acolyte.NET/wiki/Performance-Helper-Costs) used one input per helper.
[PR 325](https://github.com/Vasar007/Acolyte.NET/pull/325) adds controls from 4.1.0 and more inputs for the affected calls.
The study found two opportunities to reduce allocations. The bug hunt also found two cases where a valid input threw an exception.

## Existing calls

![Existing methods on 4.1.0 and the candidate](https://github.com/user-attachments/assets/afbb1df5-b295-4283-8f55-cb92f4f98b46)

| Method | Revision | Median ns | Min to max ns | Process medians ns | B/call |
| --- | --- | ---: | ---: | ---: | ---: |
| ExtensionRange | 4.1.0 | 33.44 | 23.55 to 43.58 | 25.46 / 40.30 | 32 |
| ExtensionRange | 4.2 candidate | 27.16 | 23.83 to 35.73 | 27.63 / 26.53 | 32 |
| StaticRange | 4.1.0 | 17.9 | 15.20 to 27.22 | 17.90 / 20.22 | 32 |
| StaticRange | 4.2 candidate | 15.03 | 14.54 to 21.47 | 16.53 / 14.90 | 32 |
| LockedRange | 4.1.0 | 53.94 | 48.36 to 62.41 | 51.29 / 54.73 | 0 |
| LockedRange | 4.2 candidate | 52.56 | 47.67 to 60.81 | 49.91 / 52.66 | 0 |
| DecimalRange | 4.1.0 | 107.18 | 100.88 to 166.84 | 103.44 / 116.99 | 0 |
| DecimalRange | 4.2 candidate | 106.55 | 103.92 to 140.02 | 108.22 / 105.73 | 0 |
| MissingText | 4.1.0 | 0.93 | 0.68 to 1.14 | 1.00 / 0.89 | 0 |
| MissingText | 4.2 candidate | 0.52 | 0.00 to 1.40 | 1.16 / 0.08 | 0 |
| NumberText | 4.1.0 | 14.73 | 9.54 to 19.91 | 11.02 / 18.12 | 32 |
| NumberText | 4.2 candidate | 10.81 | 9.82 to 19.09 | 14.95 / 10.69 | 32 |
| ByteCount | 4.1.0 | 3.97 | 2.41 to 5.47 | 3.00 / 4.81 | 0 |
| ByteCount | 4.2 candidate | 4.65 | 3.57 to 5.09 | 4.58 / 4.74 | 0 |
| ByteCountFallback | 4.1.0 | 2614.98 | 1850.41 to 3731.44 | 1875.28 / 3431.78 | 488 |
| ByteCountFallback | 4.2 candidate | 2415.92 | 1963.33 to 2980.76 | 2463.94 / 2244.33 | 488 |

The implementations of these calls did not change between 4.1.0 and the initial candidate.
The allocation counts agree. Timing drift between processes prevents a claim of a regression or gain.
In particular, the null fallback is close to the cost of an empty call.
The integer range helpers that sample bytes allocate a separate buffer. Changing the virtual overload can skip a custom generator.
The locked generator uses the runtime method. The helper also has different rules for equal bounds.

## Additional inputs

![Different inputs on the initial candidate](https://github.com/user-attachments/assets/44904be2-ac7a-48fc-9b07-fe6e39ca4e12)

| Method | Revision | Median ns | Min to max ns | Process medians ns | B/call |
| --- | --- | ---: | ---: | ---: | ---: |
| SharedDelay | 4.2 candidate | 11.94 | 10.51 to 21.00 | 12.34 / 11.12 | 0 |
| LockedDelay | 4.2 candidate | 82.66 | 80.45 to 103.96 | 82.87 / 82.35 | 0 |
| FractionalSize | 4.2 candidate | 752.56 | 550.49 to 828.65 | 807.05 / 564.07 | 272 |
| DisplaySize | 4.2 candidate | 25.2 | 24.57 to 33.52 | 25.32 / 25.07 | 0 |
| CleanLabel | 4.2 candidate | 50.37 | 40.19 to 74.60 | 59.97 / 45.15 | 160 |
| CleanCode | 4.2 candidate | 38.03 | 32.32 to 52.54 | 47.35 / 36.36 | 128 |
| MixedLabel | 4.2 candidate | 59.63 | 44.32 to 81.16 | 47.89 / 74.01 | 168 |
| MixedCode | 4.2 candidate | 44.73 | 43.04 to 74.46 | 44.26 / 47.77 | 160 |
| BlankLabel | 4.2 candidate | 1153.46 | 1077.85 to 1787.07 | 1187.24 / 1102.57 | 2120 |
| DirectoryParent | 4.2 candidate | 59.26 | 53.29 to 81.00 | 73.76 / 58.83 | 32 |
| MissingParent | 4.2 candidate | 23.3 | 22.97 to 40.43 | 23.46 / 23.30 | 0 |

A blank label of 1,024 characters allocated 2,120 bytes. A clean label still allocated 160 bytes.
The fractional size case needs exact arithmetic to avoid an error of one byte. Its 272 bytes buy the correct result on a rare path.
The parent helper for a directory with trailing separators allocates the result string. A missing parent allocates nothing.

## Reproduction

The [measurement samples](https://raw.githubusercontent.com/wiki/Vasar007/Acolyte.NET/performance-optimization-and-bug-hunting/2026-12-21/helper-controls.csv) contain the adjusted time for each iteration, the operation count and the allocation result for each method.
Divide the time by the operation count to get nanoseconds per call.
Use the [benchmark sources](https://github.com/Vasar007/Acolyte.NET/tree/093f3aa011bc48b839de6a824970efded20651de/Acolyte.Benchmarks) with the Release build.
The source for existing calls also runs on [4.1.0](https://github.com/Vasar007/Acolyte.NET/releases/tag/v4.1.0).
The candidate uses library commit [027452b](https://github.com/Vasar007/Acolyte.NET/commit/027452b51b8ac3f8000fb6f4813fec1b94bdaf10).

The machine ran Windows 11 on a Ryzen 9 5900X with .NET 10.0.16, SDK 10.0.405 and BenchmarkDotNet 0.15.8.
Each process used one thread with tiered compilation off, four warmup iterations and eight measured iterations.
The target iteration time was 150 ms. The tables include all samples. Each setup tested the outputs before timing.
The order was old1, new, old2. Each old run used one launch for existing calls. The new run used two launches per method for both classes.
The extra inputs extended the gap between the old runs. Other activity on this shared machine can affect the timings.
These results exclude startup and contention. They do not predict total savings in a client.

```powershell
$env:DOTNET_TieredCompilation = '0'
dotnet run -c Release --project Acolyte.Benchmarks -- --filter "*ExistingHelperBenchmarks*" "*HelperInputBenchmarks*" --launchCount 2 --warmupCount 4 --iterationCount 8 --iterationTime 150 --outliers DontRemove --allStats --exporters JSON --artifacts BenchmarkDotNet.Artifacts/new
```

For each old run, copy only `ExistingHelperBenchmarks.cs`, omit the second filter, use one launch and choose a separate output directory.
