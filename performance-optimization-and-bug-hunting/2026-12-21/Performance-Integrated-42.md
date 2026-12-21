# Acolyte.NET 4.2 on the combined revision

The [candidate](https://github.com/Vasar007/Acolyte.NET/commit/6bf301561a2ac38fdaf30e8948ea36367bf1a2fc) includes the fixes and optimizations from the [release study](https://github.com/Vasar007/Acolyte.NET/wiki/Performance-Release-42).
Each row measures one call. The chart compares the initial 4.2 code with the combined result.
The unsigned fallback and the clean and blank text cases kept their allocation savings after the merges.
The mixed label used 56 bytes per call instead of 168. Its median time fell from 44.19 to 30.93 ns.
Decimal sampling used no managed memory in either build. Its median went from 106.55 to 115.19 ns.
The unchanged 4.1.0 code varied from 103 to 117 ns across processes. These runs do not establish a timing regression.

![Time and allocations per call on the original and combined builds](https://raw.githubusercontent.com/wiki/Vasar007/Acolyte.NET/performance-optimization-and-bug-hunting/2026-12-21/final6bf3015.png)

## Changes under test

- [Unsigned limits](https://github.com/Vasar007/Acolyte.NET/pull/327) avoid an exception on overflow.
- [White space handling](https://github.com/Vasar007/Acolyte.NET/pull/328) avoids a builder on unchanged and blank input.
- [Decimal sampling](https://github.com/Vasar007/Acolyte.NET/pull/329) excludes the upper bound. Only valid ordinary inputs support a timing comparison.
- [Zero handling](https://github.com/Vasar007/Acolyte.NET/pull/326) accepts a decimal zero with either sign. A regression test covers this case.

| Method | Revision | Median ns | Min to max ns | Process medians ns | B/call |
| --- | --- | ---: | ---: | ---: | ---: |
| ByteCount | Original | 3.55 | 2.64 to 4.92 | 4.76 / 2.83 | 0 |
| ByteCount | Integrated | 0.34 | 0.22 to 0.54 | 0.43 / 0.25 | 0 |
| ByteCountFallback | Original | 1922.94 | 1885.32 to 2322.35 | 1933.46 / 1909.23 | 488 |
| ByteCountFallback | Integrated | 0.34 | 0.31 to 0.51 | 0.37 / 0.33 | 0 |
| CleanLabel | Original | 42.18 | 37.23 to 52.28 | 42.29 / 40.08 | 160 |
| CleanLabel | Integrated | 12.22 | 10.96 to 13.99 | 12.29 / 11.95 | 0 |
| CleanCode | Original | 32.87 | 29.03 to 54.53 | 31.25 / 34.17 | 128 |
| CleanCode | Integrated | 8.82 | 6.71 to 13.37 | 9.27 / 8.05 | 0 |
| MixedLabel | Original | 44.19 | 41.31 to 64.32 | 44.19 / 44.08 | 168 |
| MixedLabel | Integrated | 30.93 | 29.62 to 33.14 | 30.30 / 31.17 | 56 |
| MixedCode | Original | 49.79 | 43.40 to 83.40 | 79.06 / 44.50 | 160 |
| MixedCode | Integrated | 28.72 | 28.29 to 36.16 | 28.72 / 28.71 | 48 |
| BlankLabel | Original | 1107.54 | 1021.22 to 1435.36 | 1197.81 / 1032.85 | 2120 |
| BlankLabel | Integrated | 338.53 | 337.07 to 347.85 | 338.31 / 338.53 | 0 |
| DecimalRange | Original | 106.55 | 103.92 to 140.02 | 108.22 / 105.73 | 0 |
| DecimalRange | Integrated | 115.19 | 114.68 to 164.67 | 120.81 / 114.95 | 0 |

## Other inputs and controls

The CSV prefixes each `Direct` method with its group name. The source uses the same method name in three classes.
See the [original cases](https://github.com/Vasar007/Acolyte.NET/wiki/Performance-Helper-Costs) and [additional cases](https://github.com/Vasar007/Acolyte.NET/pull/325) for inputs and limits.

| Method | Revision | Median ns | Min to max ns | Process medians ns | B/call |
| --- | --- | ---: | ---: | ---: | ---: |
| DataSizeDirect | Integrated | 18.41 | 17.37 to 20.66 | 17.84 / 19.06 | 0 |
| ConvertSize | Integrated | 46.71 | 35.02 to 54.99 | 54.45 / 36.00 | 0 |
| DurationDirect | Integrated | 17.28 | 17.08 to 19.12 | 17.31 / 17.19 | 0 |
| Duration | Integrated | 17.25 | 17.08 to 22.59 | 17.13 / 21.34 | 0 |
| ExtensionRange | Integrated | 25.48 | 23.26 to 27.85 | 23.78 / 25.94 | 32 |
| StaticRange | Integrated | 15.28 | 14.36 to 16.44 | 15.17 / 15.28 | 32 |
| LockedRange | Integrated | 55.41 | 54.10 to 58.03 | 55.41 / 55.08 | 0 |
| MissingText | Integrated | 0.1 | 0.00 to 0.35 | 0.00 / 0.20 | 0 |
| NumberText | Integrated | 9.3 | 8.98 to 9.88 | 9.38 / 9.15 | 32 |
| SharedDelay | Integrated | 10.4 | 10.20 to 14.67 | 11.39 / 10.33 | 0 |
| LockedDelay | Integrated | 76.66 | 76.05 to 85.94 | 76.10 / 76.87 | 0 |
| FractionalSize | Integrated | 524.12 | 512.66 to 602.57 | 515.78 / 525.85 | 272 |
| DisplaySize | Integrated | 23.41 | 23.13 to 25.40 | 23.30 / 24.23 | 0 |
| DirectoryParent | Integrated | 63.82 | 51.03 to 79.06 | 66.44 / 51.43 | 32 |
| MissingParent | Integrated | 21.93 | 21.67 to 22.02 | 21.93 / 21.93 | 0 |
| ParentNameDirect | Integrated | 57.04 | 48.05 to 68.90 | 66.09 / 48.77 | 72 |
| ParentName | Integrated | 45.46 | 44.09 to 65.65 | 47.80 / 44.21 | 32 |
| SplitAndJoin | Integrated | 137.9 | 132.91 to 167.35 | 136.05 / 138.42 | 368 |
| Collapse | Integrated | 42.97 | 40.26 to 44.79 | 43.01 / 42.29 | 72 |

## Final package revision

[PR 331](https://github.com/Vasar007/Acolyte.NET/pull/331) updated the README, the duration guide and the XML help.
The [final revision](https://github.com/Vasar007/Acolyte.NET/commit/3bd63e6e48b9c7f8993f2db06db7c912a1b49d97) kept all 1,774 C# method bodies and the six benchmark sources unchanged.
The same 27 cases ran again with the settings below. The [432 samples](https://raw.githubusercontent.com/wiki/Vasar007/Acolyte.NET/performance-optimization-and-bug-hunting/2026-12-21/samples-3bd63e6.csv) and [summary](https://raw.githubusercontent.com/wiki/Vasar007/Acolyte.NET/performance-optimization-and-bug-hunting/2026-12-21/summary-3bd63e6.csv) cover the final run.
The chart uses the initial 4.2 baseline from the first chart. The two runs used the same executable code. A difference in timing alone cannot establish a change in performance.

All 27 methods allocated the same number of bytes per call as on 6bf3015.
The mixed label used 56 bytes per call. The clean and blank text cases and the unsigned fallback allocated nothing.
The ordinary decimal range took 117 ns at the median. Variation in the control runs still prevents a claim of a regression.

![Initial 4.2 code and the final package revision](https://raw.githubusercontent.com/wiki/Vasar007/Acolyte.NET/performance-optimization-and-bug-hunting/2026-12-21/candidate3bd63e6.png)

## Reproduction and limits

The [raw results](https://raw.githubusercontent.com/wiki/Vasar007/Acolyte.NET/performance-optimization-and-bug-hunting/2026-12-21/integrated-samples.csv) contain all measured samples.
Divide the adjusted iteration time by the number of calls to get nanoseconds per call.
The initial rows use control1 and control2 from the [follow-up data](https://raw.githubusercontent.com/wiki/Vasar007/Acolyte.NET/performance-optimization-and-bug-hunting/2026-12-21/helper-changes.csv).
The decimal row uses the new run from the [original control data](https://raw.githubusercontent.com/wiki/Vasar007/Acolyte.NET/performance-optimization-and-bug-hunting/2026-12-21/helper-controls.csv).
The [SHA-256 values](https://raw.githubusercontent.com/wiki/Vasar007/Acolyte.NET/performance-optimization-and-bug-hunting/2026-12-21/source-hashes.csv) cover the Git contents of each benchmark source file.
The benchmark sources match the earlier revisions.

The machine ran Windows 11 on an AMD Ryzen 9 5900X with .NET 10.0.16, SDK 10.0.405 and BenchmarkDotNet 0.15.8.
Each method ran in two processes with four warmup iterations and eight measurements per process.
The earlier and final runs occurred at different times on a shared machine.
Several timing distributions had multiple peaks. The null text fallback was too close to an empty call to time reliably.
Small differences can reflect load or timing overhead. No result below a nanosecond supports a precise speed ratio.
The runs cover repeated calls on one thread. They exclude contention and startup.

```powershell
$env:DOTNET_TieredCompilation = '0'
dotnet run -c Release --project Acolyte.Benchmarks -- --filter "*ExistingHelperBenchmarks*" "*HelperInputBenchmarks*" "*DurationBenchmarks*" "*DataSizeBenchmarks*" "*WhiteSpaceBenchmarks*" "*ParentNameBenchmarks*" --launchCount 2 --warmupCount 4 --iterationCount 8 --iterationTime 150 --outliers DontRemove --allStats --exporters JSON --artifacts BenchmarkDotNet.Artifacts/integrated
```
