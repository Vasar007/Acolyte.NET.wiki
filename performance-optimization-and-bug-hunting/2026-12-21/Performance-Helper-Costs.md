# Cost of four C# helpers

A short label and a file path used less memory with the helpers. The data size conversion took longer than fixed arithmetic.
Each comparison uses one input on which both methods give the same result. These are new APIs. The baseline is the code a caller can write with .NET 10.

## Measurements

The table shows nanoseconds and managed bytes per call. Each range covers all twenty samples.
The charts also show the median for each process.

| Case | Method | Median (ns) | Range (ns) | Bytes |
| --- | --- | ---: | ---: | ---: |
| Delay | Direct | 18.70 | 16.79 to 33.60 | 0 |
| Delay | Duration | 19.80 | 17.54 to 36.09 | 0 |
| Size | Direct | 19.72 | 17.19 to 23.25 | 0 |
| Size | ConvertSize | 37.82 | 33.09 to 56.40 | 0 |
| Label | SplitAndJoin | 228.68 | 137.11 to 284.66 | 368 |
| Label | Collapse | 69.21 | 53.41 to 130.61 | 200 |
| Path | Direct | 48.85 | 47.31 to 55.93 | 72 |
| Path | ParentName | 47.74 | 45.62 to 52.68 | 32 |

## Choose a delay from 20 to 200 ms

[PR 316](https://github.com/Vasar007/Acolyte.NET/pull/316) uses a seeded generator and the same tick bounds as the direct call. Neither version allocated. Timing varied between processes, so the difference is inconclusive.

![Choose a delay from 20 to 200 ms](https://github.com/user-attachments/assets/007f85a1-2d68-4391-86b0-b862e2fe2a72)

## Convert 1.25 MiB to whole bytes

[PR 319](https://github.com/Vasar007/Acolyte.NET/pull/319) uses explicit units. The baseline multiplies by a fixed factor and rounds to even. At 1.25 MiB, the helper took 37.82 ns against 19.72 ns for direct arithmetic. Neither allocated. This case excludes midpoint arithmetic.

![Convert 1.25 MiB to whole bytes](https://github.com/user-attachments/assets/31068d42-aac5-4a50-aa4d-c25a5cecf459)

## Collapse white space in a job label

[PR 317](https://github.com/Vasar007/Acolyte.NET/pull/317) keeps a single space between words. The baseline splits the label into words and joins them. For one job label, the helper used 200 bytes against 368 for split and join. Times varied between processes.

![Collapse white space in a job label](https://github.com/user-attachments/assets/b1fd82db-9328-4cb2-b815-232fc113a052)

## Read the parent name of a file

[PR 318](https://github.com/Vasar007/Acolyte.NET/pull/318) reads the parent of a file without a trailing separator. The baseline calls two string methods in System.IO.Path. For a file path, the helper used 32 bytes against 72 for two string calls. Timing ranges overlap.

![Read the parent name of a file](https://github.com/user-attachments/assets/41f598f7-daba-4225-b122-9e2cb40d9f46)

## Reproduction and limits

The [raw results](https://raw.githubusercontent.com/wiki/Vasar007/Acolyte.NET/performance-optimization-and-bug-hunting/2026-12-21/helper-samples.csv) give the commit for each case.
Each SHA-256 covers the source file in Git with LF line endings.
Divide each sample time by its call count. The allocation column comes from the memory diagnostic for the method.
The runs used an AMD Ryzen 9 5900X, Windows 11, SDK 10.0.405, .NET 10.0.16 and BenchmarkDotNet 0.15.8.
The cases ran in table order. Each method ran in two processes with five warmup iterations and ten measured iterations per process. The results include all samples. One size conversion iteration ran for less than 100 ms. Direct conversion times formed two clusters.

Use the commit and class for each case. Run this command in PowerShell from the repository root.
Replace the filter with the class name between asterisks for the other cases.

```powershell
$env:DOTNET_TieredCompilation = '0'
dotnet run -c Release --project Acolyte.Benchmarks -- --filter "*DurationBenchmarks*" --launchCount 2 --warmupCount 5 --iterationCount 10 --iterationTime 120 --outliers DontRemove --allStats --exporters JSON
```

These runs measure repeated calls on one machine. They exclude startup, contention and file access.
The direct size formula can lose one byte near a midpoint. The helper uses exact arithmetic for that case, which can allocate.
The path baseline gives a different result on trailing separators. The label case does not measure text that needs no changes.
