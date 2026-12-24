# Everyday helpers in Acolyte.NET 4.3

Three pull requests make the common C# helpers faster: [PR 375](https://github.com/Vasar007/Acolyte.NET/pull/375) for sequences, [PR 376](https://github.com/Vasar007/Acolyte.NET/pull/376) for enums, tasks and random numbers, and [PR 377](https://github.com/Vasar007/Acolyte.NET/pull/377) for small helpers.
The study compares 94 calls. 60 are faster, 34 show no proven difference and none is slower. 49 calls allocate less, and 29 of them allocate nothing now. One call allocates more: `CancelIfFaulted` for a pending pooled value task needs 343 bytes instead of 256.
[[Bug-Hunting-Core-43]] describes the errors that the same review found.

"Faster" means that the ranges of all samples before and after do not overlap. Each time is the mean of two process medians.
If a time is near 1 ns, its ratio is only a rough value.

## Sequences

![Time and allocated bytes of LINQ helpers before and after the change](https://raw.githubusercontent.com/wiki/Vasar007/Acolyte.NET/performance-optimization-and-bug-hunting/2026-12-24/linq-helpers.png)

| Call | Time before | Time after | Result | Allocated |
| --- | ---: | ---: | --- | ---: |
| IndexOf, array of 1,024 numbers | 7.17 µs (7.06 µs to 7.38 µs) | 45.6 ns (40.1 ns to 54.4 ns) | 157 times faster | 416 B → 0 B |
| IndexOf, list of 1,024 numbers | 7.95 µs (7.44 µs to 8.68 µs) | 42.5 ns (40.9 ns to 55.2 ns) | more than 100 times faster | 424 B → 0 B |
| IndexOf, list of 1,024 strings | 10.77 µs (10.50 µs to 11.07 µs) | 1.06 µs (1.04 µs to 1.12 µs) | 10 times faster | 440 B → 0 B |
| ForEach, 1,024 items | 2.05 µs (1.96 µs to 2.17 µs) | 296 ns (291 ns to 445 ns) | 6.9 times faster | 88 B → 0 B |
| MinMax, array of 1,024 numbers | 625 ns (564 ns to 751 ns) | 77.2 ns (74.0 ns to 85.5 ns) | 8.1 times faster | 0 B |
| MinMax, list of 1,024 numbers | 761 ns (701 ns to 1.10 µs) | 216 ns (208 ns to 226 ns) | 3.5 times faster | 0 B |
| MinMax with a selector, 4 items | 12.7 ns (12.5 ns to 13.6 ns) | 4.7 ns (4.3 ns to 7.1 ns) | 2.7 times faster | 48 B → 0 B |
| MinMax with a selector, 1,024 items | 917 ns (892 ns to 1.10 µs) | 599 ns (565 ns to 672 ns) | 1.5 times faster | 48 B → 0 B |
| MaxBy, 16 items | 22.2 ns (21.5 ns to 36.0 ns) | 16.1 ns (15.1 ns to 17.0 ns) | 1.4 times faster | 24 B → 0 B |
| ToSingleString, 1 number | 23.8 ns (18.9 ns to 33.5 ns) | 13.0 ns (11.9 ns to 15.2 ns) | 1.8 times faster | 80 B → 64 B |
| ToSingleString, 16 numbers | 276 ns (232 ns to 344 ns) | 221 ns (203 ns to 241 ns) | No proven difference | 752 B → 256 B |
| ToSingleString, 1,024 numbers | 19.04 µs (15.84 µs to 22.04 µs) | 16.27 µs (15.46 µs to 17.33 µs) | No proven difference | 70,360 B → 37,416 B |

`IndexOf` and `MinMax` for `int` and `long` use the vector code of .NET. `MinMax` for `double` and `float` does not, because NaN gives another result there.
The first study of `ToSingleString` was too noisy. A separate run replaced its values for lists of numbers.

## Enums, tasks and random numbers

![Time and allocated bytes of enum, task and random helpers before and after the change](https://raw.githubusercontent.com/wiki/Vasar007/Acolyte.NET/performance-optimization-and-bug-hunting/2026-12-24/enum-task-random-helpers.png)

| Call | Time before | Time after | Result | Allocated |
| --- | ---: | ---: | --- | ---: |
| GetDescription | 754 ns (709 ns to 904 ns) | 3.0 ns (2.5 ns to 3.9 ns) | more than 100 times faster | 392 B → 0 B |
| GetValues | 85.8 ns (75.3 ns to 114 ns) | 1.8 ns (1.2 ns to 2.4 ns) | 48 times faster | 168 B → 0 B |
| Flags of an enum type | 360 ns (298 ns to 521 ns) | 12.3 ns (9.6 ns to 15.1 ns) | 29 times faster | 1,088 B → 48 B |
| Test for one flag | 222 ns (191 ns to 295 ns) | 1.7 ns (1.1 ns to 2.5 ns) | 128 times faster | 704 B → 0 B |
| Split a value into flags | 283 ns (247 ns to 379 ns) | 23.9 ns (18.2 ns to 31.6 ns) | 12 times faster | 976 B → 120 B |
| IsDefined | 13.3 ns (10.4 ns to 20.2 ns) | 1.1 ns (0.7 ns to 1.8 ns) | 12 times faster | 24 B → 0 B |
| Wrap a failed task | 1.79 µs (1.68 µs to 2.46 µs) | 88.4 ns (84.1 ns to 105 ns) | 20 times faster | 448 B → 112 B |
| Wait with a time limit | 351 ns (345 ns to 368 ns) | 377 ns (355 ns to 420 ns) | No proven difference | 1,000 B |
| Wait of zero length | 33.4 ns (32.0 ns to 35.4 ns) | 21.3 ns (19.7 ns to 23.0 ns) | 1.6 times faster | 192 B → 72 B |
| StaticRandom, up to 8 threads | 84.2 ns (58.5 ns to 117 ns) | 0.4 ns (0.4 ns to 0.5 ns) | more than 100 times faster | 0 B |
| StaticRandom.NextInt64 | 10.8 ns (8.9 ns to 14.7 ns) | 3.6 ns (3.3 ns to 6.5 ns) | 3.0 times faster | 32 B → 0 B |

The helpers read the data of an enum type once. A wait with a time limit uses the earlier code, so its time shows no change.

## Bits, dates, dictionaries and wrappers

![Time and allocated bytes of bit, date, dictionary and wrapper helpers before and after the change](https://raw.githubusercontent.com/wiki/Vasar007/Acolyte.NET/performance-optimization-and-bug-hunting/2026-12-24/small-helpers.png)

| Call | Time before | Time after | Result | Allocated |
| --- | ---: | ---: | --- | ---: |
| ReverseBits, ulong | 22.8 ns (22.1 ns to 25.0 ns) | 0.8 ns (0.6 ns to 1.9 ns) | 27 times faster | 0 B |
| ToBinaryString, 200 bits | 502 ns (447 ns to 559 ns) | 269 ns (247 ns to 303 ns) | 1.9 times faster | 1,992 B → 424 B |
| PositiveReverse | 126 ns (122 ns to 142 ns) | 50.2 ns (46.3 ns to 54.7 ns) | 2.5 times faster | 512 B → 168 B |
| IsTheSameDay | 5.9 ns (5.5 ns to 6.8 ns) | 0.7 ns (0.7 ns to 1.0 ns) | 8.0 times faster | 0 B |
| IsTheSameTimeExcludeMs | 5.0 ns (4.9 ns to 5.1 ns) | 0.5 ns (0.5 ns to 0.6 ns) | 9.4 times faster | 0 B |
| IsAddedNotGotten, existing key | 6.2 ns (5.8 ns to 10.4 ns) | 2.0 ns (1.9 ns to 2.3 ns) | 3.1 times faster | 40 B → 0 B |
| GetOrAdd with an argument, existing key | 5.7 ns (5.3 ns to 8.8 ns) | 2.8 ns (2.7 ns to 3.3 ns) | 2.0 times faster | 32 B → 0 B |
| Tuple to a sequence | 38.0 ns (36.4 ns to 43.4 ns) | 14.5 ns (14.3 ns to 18.4 ns) | 2.6 times faster | 192 B → 64 B |
| With and a default value | 2.1 ns (2.0 ns to 2.5 ns) | 0.4 ns (0.3 ns to 1.0 ns) | 5.2 times faster | 24 B → 0 B |

[PR 393](https://github.com/Vasar007/Acolyte.NET/pull/393) changed the rounding of dates later, so the date cases ran again on that code.

## Cost of the first call

The first call compiles the method. The table shows the median of 31 new processes in milliseconds.

| First call | Before | After |
| --- | ---: | ---: |
| Flags of an enum type | 8.3 | 2.8 |
| `IndexOf` in a list | 4.5 | 1.4 |
| `IsDefined` | 0.7 | 0.8 |
| `ReverseBits` | 0.5 | 0.7 |
| `GetDescription` | 2.1 | 2.9 |
| Wrap a failed task | 2.3 | 3.3 |
| `MinMax` of an array of 1,024 numbers | 0.9 | 4.3 |

The last five rows are a real cost. `GetDescription` needs about 1,100 calls for the first enum type of a process before it saves time, and about 530 calls for each further type.

## Rejected ideas

- `Task.WaitAsync` makes a wait with a time limit faster, but it hides a late failure of the task.
- An early end of the expiry scan makes a lookup in `TimeBasedConcurrentDictionary` about 340 times faster. The prototype can return an expired entry. [Issue 385](https://github.com/Vasar007/Acolyte.NET/issues/385) asks for a decision.
- Changes of `ToOctalString`, `FormatString`, `Result.Equals` and the F# function `appendSingleton` for lists showed no gain.

## Reproduction

[All samples](https://raw.githubusercontent.com/wiki/Vasar007/Acolyte.NET/performance-optimization-and-bug-hunting/2026-12-24/everyday-helpers.csv) are in nanoseconds per call.
Before is [a3cb535](https://github.com/Vasar007/Acolyte.NET/commit/a3cb535b8c951735486c5bcdf7f68e3d4bde66f6). After is the code of the three pull requests.
The order was before, after, after, before, with a new process each time. Other load above 30% of the processor rejected a part of a run, and this part ran again.
The machine ran Windows 11 on a Ryzen 9 5900X with .NET 10.0.16, SDK 10.0.405 and BenchmarkDotNet 0.15.8.

```powershell
dotnet run -c Release --project Acolyte.Benchmarks -- --filter "*SequenceSearchBenchmarks*" --launchCount 1 --warmupCount 12 --iterationCount 10 --iterationTime 100 --outliers DontRemove --allStats --exporters JSON
```

The [benchmark guide](https://github.com/Vasar007/Acolyte.NET/blob/master/Acolyte.Benchmarks/README.md#everyday-helpers) lists the other filters.

## Limits

- The numbers come from one computer with Windows. No timing run used Linux or an ARM processor.
- The study does not predict the gain of a whole application.
- `IsAddedNotGotten` changed again in [PR 397](https://github.com/Vasar007/Acolyte.NET/pull/397) after this measurement. An existing key takes the same path.
