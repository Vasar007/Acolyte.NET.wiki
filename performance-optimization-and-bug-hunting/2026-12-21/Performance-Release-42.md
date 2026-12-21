# Bug hunt and measurements for Acolyte.NET 4.2

The [initial study](https://github.com/Vasar007/Acolyte.NET/wiki/Performance-Helper-Costs) used one input per helper.
[PR 325](https://github.com/Vasar007/Acolyte.NET/pull/325) adds controls from 4.1.0 and more inputs for the affected calls.
The study found two opportunities to reduce allocations. The bug hunt also found two cases where a valid input threw an exception.
The [combined measurements](https://github.com/Vasar007/Acolyte.NET/wiki/Performance-Integrated-42) cover the merged changes.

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

## Unsigned conversion

[PR 327](https://github.com/Vasar007/Acolyte.NET/pull/327) compares the input against the signed limit before the cast.
The old fallback allocated 488 bytes to throw and catch an exception. The new fallback allocated nothing.
The new times are below one nanosecond. Treat the size of the speedup as uncertain at that resolution.

![Unsigned conversion with and without overflow](https://github.com/user-attachments/assets/3fd54343-f734-4f18-908c-5f7ca1a92981)

| Method | Revision | Median ns | Min to max ns | Process medians ns | B/call |
| --- | --- | ---: | ---: | ---: | ---: |
| ByteCount | Before | 3.55 | 2.64 to 4.92 | 4.76 / 2.83 | 0 |
| ByteCount | After | 0.38 | 0.26 to 0.66 | 0.48 / 0.32 | 0 |
| ByteCountFallback | Before | 1922.94 | 1885.32 to 2322.35 | 1933.46 / 1909.23 | 488 |
| ByteCountFallback | After | 0.26 | 0.23 to 0.62 | 0.26 / 0.26 | 0 |

## Text buffers

[PR 328](https://github.com/Vasar007/Acolyte.NET/pull/328) returns clean text unchanged and trims a span before processing the first separator that needs a change.
The mixed label used 56 bytes per call, down from 168. A two-pass trial also used 56 bytes but took about 55 ns per call.
The selected implementation needed one pass over the changed suffix. It uses up to 512 bytes of stack space for short strings.
Longer changed inputs use an array. A long blank input needs no buffer. These results cover the listed inputs only.

![Normalization for clean, mixed and blank inputs](https://github.com/user-attachments/assets/df5d5c33-b9b3-43bc-bde5-32d32cb56b99)

| Method | Revision | Median ns | Min to max ns | Process medians ns | B/call |
| --- | --- | ---: | ---: | ---: | ---: |
| CleanLabel | Before | 42.18 | 37.23 to 52.28 | 42.29 / 40.08 | 160 |
| CleanLabel | After | 13.23 | 11.25 to 14.71 | 13.94 / 13.21 | 0 |
| CleanCode | Before | 32.87 | 29.03 to 54.53 | 31.25 / 34.17 | 128 |
| CleanCode | After | 8.53 | 6.84 to 13.08 | 8.77 / 7.95 | 0 |
| MixedLabel | Before | 44.19 | 41.31 to 64.32 | 44.19 / 44.08 | 168 |
| MixedLabel | After | 33.7 | 30.79 to 41.96 | 34.45 / 30.97 | 56 |
| MixedCode | Before | 49.79 | 43.40 to 83.40 | 79.06 / 44.50 | 160 |
| MixedCode | After | 30.1 | 28.92 to 45.62 | 29.86 / 32.43 | 48 |
| BlankLabel | Before | 1107.54 | 1021.22 to 1435.36 | 1197.81 / 1032.85 | 2120 |
| BlankLabel | After | 365.7 | 337.18 to 405.64 | 338.86 / 390.35 | 0 |

## Bug hunt

### Zero after rounding

A caller can round a negative fraction to zero before it reaches `DataSize.From`.
The original guard rejected `decimal.Round(-0.4m)` because the sign bit was still set.
[PR 326](https://github.com/Vasar007/Acolyte.NET/pull/326) compares the value with zero.
The new test failed on the original code. Both zeros now pass. A negative fraction still throws.

### Bounds in random decimals

On 4.1.0 and the initial candidate, a generator with seed 1 returned the excluded maximum for the interval from zero to 1e-28.
With seed 2128, the final addition overflowed for the interval from `decimal.MaxValue - 1` to `decimal.MaxValue`.
The shared generator uses the same code. Four tests failed on the original implementation.

A first fix changed the last digit of some seeded results in ordinary ranges.
[PR 329](https://github.com/Vasar007/Acolyte.NET/pull/329) keeps the original arithmetic away from the limits.
For the interval from 10.5 to 20.25, the first 100,000 samples with seed 1 matched 4.1.0.
A separate run used seeds 0 through 19,999 on each of seven intervals, from adjacent values to the full range.
All results stayed inside their bounds.

### Rounding in narrow intervals

The upper bound stays exclusive, but rounding can give the remaining values different probabilities.
For example, the interval from `decimal.MaxValue - 10` up to `decimal.MaxValue` contains ten possible values.
On [6bf3015](https://github.com/Vasar007/Acolyte.NET/commit/6bf301561a2ac38fdaf30e8948ea36367bf1a2fc), the lowest value occurred 5,076 times and the highest occurred 14,972 times.
The first value gets roughly half a rounding interval. Samples that round up to the excluded maximum move to the highest valid value.
This example uses one seed on .NET 10.0.16. It illustrates the effect at the decimal limit.

```csharp
using System;
using Acolyte.Basic.Randomness;

var random = new Random(42);
const decimal upper = decimal.MaxValue;
const decimal lower = upper - 10m;
var counts = new int[10];
for (int i = 0; i < 100_000; ++i)
{
    decimal sample = random.NextDecimal(lower, upper);
    ++counts[(int) (sample - lower)];
}

Console.WriteLine(string.Join(", ", counts));
```

In ascending order, the counts were `5076, 10103, 10044, 9974, 9826, 10021, 9886, 10016, 10082, 14972`.

### Other paths

- The duration overloads use the virtual runtime method on the caller's generator. The lock in `ThreadSafeRandom` covers the call.
- The lexical path helper kept drive and network roots separate from parent names. Windows and Linux treat backslashes differently.
- The size tests protect against rounding on either side of a half byte. The decimal display can lose precision. Keep the integer byte count for storage.
- The existing floating-point helpers can propagate NaN for nonfinite bounds. Changing their exception contract needs a separate compatibility decision.
- Text probes covered Unicode separators, blank input, embedded zeros and surrogate pairs. The formatting fallback still handles a null result from `ToString`.

## Cost of the decimal fix

![Decimal range timing](https://github.com/user-attachments/assets/64bc7860-c02b-486c-95c1-62634a73d37f)

| Method | Revision | Median ns | Min to max ns | Process medians ns | B/call |
| --- | --- | ---: | ---: | ---: | ---: |
| DecimalRange | Before | 106.55 | 103.92 to 140.02 | 108.22 / 105.73 | 0 |
| DecimalRange | After | 115.8 | 114.57 to 131.97 | 117.43 / 115.77 | 0 |

The ordinary range runs used zero as the minimum and 100 as the exclusive maximum.
On unchanged 4.1.0 code the two process medians ranged from 103 to 117 ns.
The two revisions ran at different times. This comparison does not establish a regression.
The failing inputs serve as regression tests. They cannot provide an equivalent timing comparison.

## Follow-up samples

The [follow-up data](https://raw.githubusercontent.com/wiki/Vasar007/Acolyte.NET/performance-optimization-and-bug-hunting/2026-12-21/helper-changes.csv) uses the same columns and runtime options as the first study.
The two control runs used benchmark commit 37faaf4. Its tree matches [the benchmark merge](https://github.com/Vasar007/Acolyte.NET/commit/b1fa28b71c31ee80959ae9de42794d24b2e2ac9a).
Use one launch for each control run and two for each candidate. Run each command in its own output directory.

| Run | Source | Filter |
| --- | --- | --- |
| control1 | 37faaf4 | Both groups below |
| after321 | aaa9d4e | `*ExistingHelperBenchmarks.ByteCount*` |
| after322 | 6e30aeb, two-pass trial | `*HelperInputBenchmarks.*Label*` and `*HelperInputBenchmarks.*Code*` |
| control2 | 37faaf4 | Same as control1 |
| textFinal | b272cf0, one-pass suffix | Same as after322 |
| rangeFinal | 0270d1b | `*ExistingHelperBenchmarks.DecimalRange*` |

For the first two trials, copy the corresponding benchmark file from PR 325 into the benchmark project.
The text comparison combines control1 and control2. The selected text strategy ran after those controls.
The decimal comparison uses the `new` run from the first study as its reference.
The byte-count comparison uses the control runs on either side of the change.
The trials used isolated snapshots of the code. Later merges can affect costs.
