# F# collections and tasks in Acolyte.NET 4.3

[PR 354](https://github.com/Vasar007/Acolyte.NET/pull/354) removes a lazy sequence from three F# functions. A skip in a list now needs no memory.
The study also measures the functions that [PR 349](https://github.com/Vasar007/Acolyte.NET/pull/349) and [PR 350](https://github.com/Vasar007/Acolyte.NET/pull/350) add. They stay as they are.
[[Bug-Hunting-FSharp-43]] describes the search for errors in the same code.

## Skip and append

`ListEx.skipSafe`, `ArrayEx.skipSafe` and `ArrayEx.appendSingleton` passed each item through a lazy sequence and collected the items again.
The list function now returns the rest of the same list. The array functions copy the array directly.

![Time and allocated bytes per call before and after the change, for 16 and 1,024 items](https://raw.githubusercontent.com/wiki/Vasar007/Acolyte.NET/performance-optimization-and-bug-hunting/2026-12-22/fsharp-copies.png)

| Case | Items | Version | Median | Process medians | Sample range | Allocated |
| --- | ---: | --- | ---: | ---: | ---: | ---: |
| List, skip half | 16 | Before | 221 ns | 238 ns / 203 ns | 195 ns to 260 ns | 448 B |
| List, skip half | 16 | After | 5.7 ns | 6.9 ns / 4.6 ns | 4.1 ns to 10.5 ns | 0 B |
| List, skip past the end | 16 | Before | 125 ns | 124 ns / 125 ns | 111 ns to 176 ns | 192 B |
| List, skip past the end | 16 | After | 11.0 ns | 10.2 ns / 11.8 ns | 8.6 ns to 17.2 ns | 0 B |
| Array, skip half | 16 | Before | 185 ns | 171 ns / 200 ns | 154 ns to 266 ns | 256 B |
| Array, skip half | 16 | After | 15.7 ns | 15.8 ns / 15.7 ns | 11.8 ns to 22.3 ns | 56 B |
| Array, skip none | 16 | Before | 267 ns | 245 ns / 288 ns | 233 ns to 329 ns | 344 B |
| Array, skip none | 16 | After | 20.2 ns | 19.0 ns / 21.4 ns | 16.2 ns to 24.9 ns | 88 B |
| Array, append | 16 | Before | 143 ns | 125 ns / 162 ns | 121 ns to 199 ns | 464 B |
| Array, append | 16 | After | 27.9 ns | 27.9 ns / 28.0 ns | 20.9 ns to 36.7 ns | 128 B |
| List, append (control) | 16 | Before | 156 ns | 153 ns / 159 ns | 137 ns to 198 ns | 568 B |
| List, append (control) | 16 | After | 181 ns | 175 ns / 187 ns | 150 ns to 226 ns | 544 B |
| List, skip half | 1,024 | Before | 10.76 µs | 9.75 µs / 11.76 µs | 9.50 µs to 13.96 µs | 16,576 B |
| List, skip half | 1,024 | After | 515 ns | 513 ns / 516 ns | 467 ns to 595 ns | 0 B |
| List, skip past the end | 1,024 | Before | 4.27 µs | 3.75 µs / 4.79 µs | 3.61 µs to 5.39 µs | 192 B |
| List, skip past the end | 1,024 | After | 1.05 µs | 1.02 µs / 1.08 µs | 982 ns to 1.23 µs | 0 B |
| Array, skip half | 1,024 | Before | 7.53 µs | 6.55 µs / 8.51 µs | 6.29 µs to 9.03 µs | 4,432 B |
| Array, skip half | 1,024 | After | 181 ns | 164 ns / 199 ns | 146 ns to 283 ns | 2,072 B |
| Array, skip none | 1,024 | Before | 11.83 µs | 10.29 µs / 13.37 µs | 9.84 µs to 16.31 µs | 8,552 B |
| Array, skip none | 1,024 | After | 347 ns | 310 ns / 383 ns | 243 ns to 578 ns | 4,120 B |
| Array, append | 1,024 | Before | 4.70 µs | 4.04 µs / 5.35 µs | 3.84 µs to 6.04 µs | 20,768 B |
| Array, append | 1,024 | After | 331 ns | 395 ns / 268 ns | 197 ns to 474 ns | 4,160 B |
| List, append (control) | 1,024 | Before | 8.42 µs | 7.54 µs / 9.31 µs | 7.36 µs to 11.35 µs | 32,824 B |
| List, append (control) | 1,024 | After | 8.24 µs | 8.23 µs / 8.25 µs | 7.70 µs to 12.02 µs | 32,800 B |

The median column is the mean of the two process medians. The range covers all 16 samples.
All five changed cases are faster at both sizes, and the ranges before and after do not overlap.
An array copy still needs memory for its result. The change removes the extra buffers.

`ListEx.appendSingleton` is the control case. Only its null check changed, which saves 24 bytes per call.
Its time ranges overlap, so this run shows no clear difference in time.
A trial with `List.append` gave the same allocations and no clear gain, so the function stays as it is.

## Optional aggregates

The `try` functions return `None` for an empty sequence. They read the source once.
The study compares them with the standard functions, which throw for an empty source.
It also covers the common check with `Seq.isEmpty`, which starts the source twice.

![Time and allocated bytes per call for max, minBy and average](https://raw.githubusercontent.com/wiki/Vasar007/Acolyte.NET/performance-optimization-and-bug-hunting/2026-12-22/fsharp-aggregates.png)

| Case | Items | Version | Median | Process medians | Sample range | Allocated |
| --- | ---: | --- | ---: | ---: | ---: | ---: |
| max | 16 | Seq | 159 ns | 155 ns / 162 ns | 151 ns to 170 ns | 96 B |
| max | 16 | Seq.isEmpty, then Seq | 193 ns | 188 ns / 199 ns | 180 ns to 203 ns | 216 B |
| max | 16 | SeqEx | 173 ns | 174 ns / 171 ns | 166 ns to 185 ns | 120 B |
| minBy | 16 | Seq | 164 ns | 162 ns / 166 ns | 160 ns to 175 ns | 96 B |
| minBy | 16 | SeqEx | 173 ns | 167 ns / 180 ns | 161 ns to 195 ns | 120 B |
| average | 16 | Seq | 162 ns | 160 ns / 165 ns | 152 ns to 168 ns | 96 B |
| average | 16 | SeqEx | 169 ns | 168 ns / 170 ns | 165 ns to 174 ns | 120 B |
| max | 1,024 | Seq | 8.45 µs | 8.45 µs / 8.44 µs | 8.16 µs to 9.18 µs | 96 B |
| max | 1,024 | Seq.isEmpty, then Seq | 9.12 µs | 8.67 µs / 9.57 µs | 8.62 µs to 11.07 µs | 216 B |
| max | 1,024 | SeqEx | 8.75 µs | 8.76 µs / 8.73 µs | 8.01 µs to 12.36 µs | 120 B |
| minBy | 1,024 | Seq | 9.50 µs | 10.41 µs / 8.59 µs | 8.31 µs to 11.08 µs | 96 B |
| minBy | 1,024 | SeqEx | 8.91 µs | 9.17 µs / 8.65 µs | 8.35 µs to 9.66 µs | 120 B |
| average | 1,024 | Seq | 8.20 µs | 8.30 µs / 8.10 µs | 7.85 µs to 8.60 µs | 96 B |
| average | 1,024 | SeqEx | 9.07 µs | 9.14 µs / 9.01 µs | 8.38 µs to 9.38 µs | 120 B |

- The optional result costs 24 bytes per call. The check with `Seq.isEmpty` costs 120 bytes more than `Seq.max`.
- For `max` and `minBy`, the ranges of the standard and the new functions overlap.
- For 1,024 items, `tryAverage` was 10 to 11% slower than `Seq.average` in both processes. A checked item counter is a likely reason. The study did not isolate it.

No change follows from these results. The checked counter protects the result, and the other differences are small or unclear.

## Tasks

`Option.mapTask` applies a function that returns a task. The study compares it with a match written by hand and with `Option.mapAsync` between two conversions.

![Time and allocated bytes per call for a completed task, a pending task and None](https://raw.githubusercontent.com/wiki/Vasar007/Acolyte.NET/performance-optimization-and-bug-hunting/2026-12-22/fsharp-tasks.png)

| Case | Items | Version | Median | Process medians | Sample range | Allocated |
| --- | ---: | --- | ---: | ---: | ---: | ---: |
| Some, completed task | | Match written by hand | 25.2 ns | 22.8 ns / 27.5 ns | 22.3 ns to 29.6 ns | 120 B |
| Some, completed task | | mapTask | 26.5 ns | 27.5 ns / 25.5 ns | 22.6 ns to 34.0 ns | 120 B |
| Some, completed task | | mapAsync with conversions | 200 ns | 220 ns / 181 ns | 178 ns to 238 ns | 1,016 B |
| Some, pending task | | Match written by hand | 1.12 µs | 1.13 µs / 1.10 µs | 1.07 µs to 1.17 µs | 270 B |
| Some, pending task | | mapTask | 1.06 µs | 1.05 µs / 1.07 µs | 1.02 µs to 1.20 µs | 278 B |
| Some, pending task | | mapAsync with conversions | 1.32 µs | 1.58 µs / 1.06 µs | 983 ns to 1.62 µs | 1,391 B |
| None | | mapTask | 10.2 ns | 10.7 ns / 9.6 ns | 9.5 ns to 10.9 ns | 24 B |
| None | | mapAsync with conversions | 119 ns | 128 ns / 110 ns | 110 ns to 136 ns | 696 B |

- `mapTask` costs about the same as the match written by hand.
- For a completed task, the conversions through `Async` take more than seven times as long and allocate 1,016 instead of 120 bytes.
- For a pending task, the two processes of the `Async` version differ by half. This study shows a difference in memory there and no reliable difference in time.

## Reproduction

The files contain every sample in nanoseconds per call and the allocated bytes.
They cover
[skip and append](https://raw.githubusercontent.com/wiki/Vasar007/Acolyte.NET/performance-optimization-and-bug-hunting/2026-12-22/fsharp-copies.csv), [aggregates](https://raw.githubusercontent.com/wiki/Vasar007/Acolyte.NET/performance-optimization-and-bug-hunting/2026-12-22/fsharp-aggregates.csv) and [tasks](https://raw.githubusercontent.com/wiki/Vasar007/Acolyte.NET/performance-optimization-and-bug-hunting/2026-12-22/fsharp-tasks.csv).

The machine ran Windows 11 on a Ryzen 9 5900X with .NET 10.0.16, SDK 10.0.405 and BenchmarkDotNet 0.15.8.
Tiered compilation was off and no outliers were removed. Each setup checks the results before the timer starts.

The skip and append study compares [6fa00c1](https://github.com/Vasar007/Acolyte.NET/commit/6fa00c1) with [3fe6cd5](https://github.com/Vasar007/Acolyte.NET/commit/3fe6cd5).
Later commits of the pull request leave the measured library code as it was.
The order was before, after, after, before. Each run used a new process from its own folder.

```powershell
$env:DOTNET_TieredCompilation = '0'
dotnet run -c Release --project Acolyte.Benchmarks -- --filter "*CollectionCopyBenchmarks*" --launchCount 1 --warmupCount 4 --iterationCount 8 --iterationTime 150 --outliers DontRemove --allStats --exporters JSON
```

The other two studies use the library from 3fe6cd5.
They run this [benchmark source](https://raw.githubusercontent.com/wiki/Vasar007/Acolyte.NET/performance-optimization-and-bug-hunting/2026-12-22/fsharp-api-benchmarks.fs).
Build it as a console project for .NET 10 with FSharp.Core 8.0.403 and BenchmarkDotNet 0.15.8.
Both processes used three warmup iterations and six measured iterations of 100 ms.

## Limits

- One machine and one runtime version. Other activity on the machine can affect the times.
- The items are integers and floats. A source or a callback that does real work hides most of these differences.
- The results do not cover the first call or parallel callers. They do not predict the total gain in an application.
