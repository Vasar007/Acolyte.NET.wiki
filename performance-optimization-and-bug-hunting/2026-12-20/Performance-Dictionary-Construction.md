# Checking values during dictionary construction

[PR 305](https://github.com/Vasar007/Acolyte.NET/pull/305) keeps the null protection from [PR 303](https://github.com/Vasar007/Acolyte.NET/pull/303) and avoids the second scan for an exact Dictionary with reference values.
The [original study](https://github.com/Vasar007/Acolyte.NET/wiki/Bug-Hunting-Lifetime-and-Expiry) found that validating the destination added about 31% to the time for a large copy.

## What changed

The constructor now reads the source through a private view. It uses the concrete Dictionary enumerator and exposes the count so ConcurrentDictionary can reserve space.
The view records a null on the same entry the destination reads. It reports the error after the copy so duplicate keys still take precedence.
The [tests](https://github.com/Vasar007/Acolyte.NET/blob/557dcc7935e515bf4c3d763b90eb1afab68cfdcf/Acolyte.NET/Tests/Acolyte.CSharp.Tests/Collections/Concurrent/NullEntryTests.cs) also cover a comparer that changes a later entry.

A preliminary scan of the source would miss that change. A generic iterator can hide the source count.
The previous iterator that preserved the count still used the interface enumerator.
The new code keeps the existing path for subclasses, arrays, other sequences and value types.
The measurements cover construction only. They do not measure subsequent expiry scans or updates.

## Same settings as the original study

With tiered compilation off, a copy of 100,000 entries fell from 7.26 to 5.94 ms (18.1% in this run). With 1,024 entries it fell from 33.55 to 24.57 microseconds. The one-entry and 1,024-entry copies allocated 48 fewer bytes. Both large copies used about 4.87 MB.

![Checked dictionary construction with tiered compilation off](https://github.com/user-attachments/assets/f1d3b9c9-ced3-4b55-b932-6b49fcd7b0c7)

| Operation | Items | Before ns (run medians) | After ns (run medians) | Change | B/op before → after |
| --- | ---: | ---: | ---: | ---: | ---: |
| Copy entries | 1 | 265.0 (250.1 / 279.9) | 182.7 (186.1 / 179.3) | -31.1% | 1544 → 1496 |
| Copy entries | 1024 | 33,551.0 (33,965.1 / 33,136.9) | 24,574.3 (23,910.4 / 25,238.3) | -26.8% | 50992 → 50944 |
| Copy entries | 100000 | 7,255,029.7 (7,332,151.6 / 7,177,907.8) | 5,942,229.7 (6,225,059.4 / 5,659,400.0) | -18.1% | 4870542.5 (4870513–4870572) → 4870250 |

The baseline is [31573f6](https://github.com/Vasar007/Acolyte.NET/commit/31573f6b4a67c6a5f07373aa28e9b61c5603ebc0) and the candidate is [59e3af4](https://github.com/Vasar007/Acolyte.NET/commit/59e3af44b2654a01f11cc7e968b413ce9848bf76).
Only tests changed between the measured candidate and the PR head.
The [merge on master](https://github.com/Vasar007/Acolyte.NET/commit/5a10a27f084b7e65250cd1cec2be4c7cdbb6a592) has the same library and benchmark sources as the candidate.
All four [builds](https://github.com/Vasar007/Acolyte.NET/actions/runs/50640135356) and [C# analysis](https://github.com/Vasar007/Acolyte.NET/actions/runs/50640135383) passed.
This comparison used two processes per version. The two large candidate copies took 6.23 and 5.66 ms. The percentage is an estimate for this host.

## Tiered compilation on

With tiered compilation on, both ABBA cycles favored the candidate at 100,000 entries, by 15.1% and 4.5%. The second cycle was slower on both sides. The combined result of 6.36 vs 5.75 ms falls within the process spread. Treat the size of the gain as inconclusive.

![Checked dictionary construction with tiered compilation on](https://github.com/user-attachments/assets/3ef2548c-6bc7-40cc-bdff-9d3eabdb141d)

| Operation | Items | Before ns (run medians) | After ns (run medians) | Change | B/op before → after |
| --- | ---: | ---: | ---: | ---: | ---: |
| Copy entries | 1 | 226.3 (214.9 / 210.9 / 243.5 / 235.8) | 192.9 (189.9 / 144.2 / 218.0 / 219.4) | -14.8% · unclear | 1544 → 1496 |
| Copy entries | 1024 | 22,708.0 (20,984.5 / 20,958.4 / 22,730.1 / 26,159.0) | 18,748.3 (17,197.0 / 16,962.2 / 18,847.2 / 21,986.6) | -17.4% · unclear | 50992 → 50944 |
| Copy entries | 100000 | 6,358,657.4 (5,508,545.3 / 6,532,007.8 / 6,741,428.1 / 6,652,648.4) | 5,753,384.8 (5,216,217.2 / 5,000,228.1 / 6,651,010.9 / 6,146,082.8) | -9.5% · unclear | 4870392.75 (4870297–4870495) → 4870250 |

## Control without validation

For a separate control we ran the same valid inputs on [6bfaba2](https://github.com/Vasar007/Acolyte.NET/commit/6bfaba23ef80e2acae819e1a516b79a3a591f335), before null validation. At 100,000 entries the unchecked copy took 6.21 ms and the new checked copy took 6.18 ms. The difference is within the spread. This does not establish a speed advantage over the unchecked version.

![Original unchecked copy and new checked copy with tiered compilation off](https://github.com/user-attachments/assets/c76b4160-3a5a-4e59-9384-e48c1a17b05c)

| Operation | Items | Before ns (run medians) | After ns (run medians) | Change | B/op before → after |
| --- | ---: | ---: | ---: | ---: | ---: |
| Copy entries | 1 | 244.2 (275.5 / 212.9) | 199.6 (212.1 / 187.0) | -18.3% · unclear | 1480 → 1496 |
| Copy entries | 1024 | 25,072.5 (25,285.9 / 24,859.2) | 24,701.7 (24,904.0 / 24,499.5) | -1.5% · unclear | 50928 → 50944 |
| Copy entries | 100000 | 6,214,084.4 (6,311,179.7 / 6,116,989.1) | 6,177,074.2 (6,179,312.5 / 6,174,835.9) | -0.6% · unclear | 4870232.5 (4870232–4870233) → 4870250 |

The checked copy still allocated 16 bytes more than the unchecked copy at 1 and 1,024 entries.
Use the paired control above to compare with the original code. Do not combine timings from different runs.
A separate client using the local package measured 1,496, 50,944 and 4,870,208 bytes per copy with a thread allocation counter.
Large object collections can affect the BenchmarkDotNet estimates for the largest input.

## Reproduction

BenchmarkDotNet 0.15.8 ran on Windows 11 x64, Ryzen 9 5900X, SDK 10.0.405 and .NET 10.0.16.
Each cycle used A, B, B, A order with fresh processes for every case. The first comparison and the control each ran once. The tiered comparison ran twice.
We ran ten measured iterations per process at a target of 150 ms and kept all samples.
Bars show the mean of two process medians and the mean allocated bytes per operation.
Whiskers and parentheses show the two time medians. The table gives the allocation range where the estimates differ.
A tilde marks overlapping median ranges or a change no larger than the spread within either version.
This rule flags noisy timing. It is not a significance test.

The [workload](https://github.com/Vasar007/Acolyte.NET/blob/31573f6b4a67c6a5f07373aa28e9b61c5603ebc0/Acolyte.Benchmarks/ConstructionBenchmarks.cs) uses a populated Dictionary with integer keys and reference values.
Each operation creates a new TimeBasedConcurrentDictionary. Input construction and the result checks run outside the timed method.
All revisions used the same benchmark source, Git blob `765c1b7aeee56394392de79a08eb5636185c33b0`.

```shell
dotnet run -c Release --project Acolyte.Benchmarks -- --filter "*ConstructionBenchmarks*" --launchCount 1 --warmupCount 5 --iterationCount 10 --iterationTime 150 --outliers DontRemove --exporters JSON --allStats --envVars DOTNET_TieredCompilation:0 --artifacts BenchmarkDotNet.Artifacts/run-01
```

Change the output folder for each run. For tiered compilation, use `--warmupCount 10` and `--envVars DOTNET_TieredCompilation:1`.
The charts round bytes to the nearest integer. The time columns in the tables use nanoseconds.
All three cases passed a dry run. The data below contains the results after harness overhead correction.

<details>
<summary>Tiering off · 120 measured iterations as CSV</summary>

```csv
run,method,count,iteration,operations,ns_per_op,allocated_B_per_op
checkConstructionA1,Construct,1,1,554896,251.180131,1544
checkConstructionA1,Construct,1,2,554896,247.114865,1544
checkConstructionA1,Construct,1,3,554896,244.310916,1544
checkConstructionA1,Construct,1,4,554896,267.290357,1544
checkConstructionA1,Construct,1,5,554896,249.04802,1544
checkConstructionA1,Construct,1,6,554896,246.553679,1544
checkConstructionA1,Construct,1,7,554896,251.342324,1544
checkConstructionA1,Construct,1,8,554896,248.641998,1544
checkConstructionA1,Construct,1,9,554896,261.126139,1544
checkConstructionA1,Construct,1,10,554896,266.507508,1544
checkConstructionA1,Construct,1024,1,4624,34480.601211,50992
checkConstructionA1,Construct,1024,2,4624,34444.312284,50992
checkConstructionA1,Construct,1024,3,4624,38316.046713,50992
checkConstructionA1,Construct,1024,4,4624,39872.25346,50992
checkConstructionA1,Construct,1024,5,4624,37714.878893,50992
checkConstructionA1,Construct,1024,6,4624,33485.856401,50992
checkConstructionA1,Construct,1024,7,4624,32481.596021,50992
checkConstructionA1,Construct,1024,8,4624,31755.125433,50992
checkConstructionA1,Construct,1024,9,4624,31906.033737,50992
checkConstructionA1,Construct,1024,10,4624,31993.836505,50992
checkConstructionA1,Construct,100000,1,32,6963046.875,4870513
checkConstructionA1,Construct,100000,2,32,7246178.125,4870513
checkConstructionA1,Construct,100000,3,32,7177556.25,4870513
checkConstructionA1,Construct,100000,4,32,7179940.625,4870513
checkConstructionA1,Construct,100000,5,32,7693871.875,4870513
checkConstructionA1,Construct,100000,6,32,7458571.875,4870513
checkConstructionA1,Construct,100000,7,32,7661118.75,4870513
checkConstructionA1,Construct,100000,8,32,8117475.0,4870513
checkConstructionA1,Construct,100000,9,32,7418125.0,4870513
checkConstructionA1,Construct,100000,10,32,7198262.5,4870513
checkConstructionB1,Construct,1,1,821328,166.621192,1496
checkConstructionB1,Construct,1,2,821328,183.012572,1496
checkConstructionB1,Construct,1,3,821328,185.950619,1496
checkConstructionB1,Construct,1,4,821328,178.52618,1496
checkConstructionB1,Construct,1,5,821328,186.309428,1496
checkConstructionB1,Construct,1,6,821328,178.481496,1496
checkConstructionB1,Construct,1,7,821328,241.571029,1496
checkConstructionB1,Construct,1,8,821328,217.839097,1496
checkConstructionB1,Construct,1,9,821328,252.86676,1496
checkConstructionB1,Construct,1,10,821328,280.770228,1496
checkConstructionB1,Construct,1024,1,5856,24651.929645,50944
checkConstructionB1,Construct,1024,2,5856,24210.040984,50944
checkConstructionB1,Construct,1024,3,5856,24084.972678,50944
checkConstructionB1,Construct,1024,4,5856,23495.081967,50944
checkConstructionB1,Construct,1024,5,5856,23442.554645,50944
checkConstructionB1,Construct,1024,6,5856,23735.74112,50944
checkConstructionB1,Construct,1024,7,5856,23607.462432,50944
checkConstructionB1,Construct,1024,8,5856,24184.084699,50944
checkConstructionB1,Construct,1024,9,5856,26061.458333,50944
checkConstructionB1,Construct,1024,10,5856,23267.161885,50944
checkConstructionB1,Construct,100000,1,32,6606059.375,4870250
checkConstructionB1,Construct,100000,2,32,6627621.875,4870250
checkConstructionB1,Construct,100000,3,32,6223400.0,4870250
checkConstructionB1,Construct,100000,4,32,5659118.75,4870250
checkConstructionB1,Construct,100000,5,32,5658612.5,4870250
checkConstructionB1,Construct,100000,6,32,6143787.5,4870250
checkConstructionB1,Construct,100000,7,32,6368181.25,4870250
checkConstructionB1,Construct,100000,8,32,7053803.125,4870250
checkConstructionB1,Construct,100000,9,32,5494081.25,4870250
checkConstructionB1,Construct,100000,10,32,6226718.75,4870250
checkConstructionB2,Construct,1,1,803968,174.5363,1496
checkConstructionB2,Construct,1,2,803968,167.620229,1496
checkConstructionB2,Construct,1,3,803968,159.405598,1496
checkConstructionB2,Construct,1,4,803968,158.638652,1496
checkConstructionB2,Construct,1,5,803968,178.802639,1496
checkConstructionB2,Construct,1,6,803968,189.160514,1496
checkConstructionB2,Construct,1,7,803968,187.870164,1496
checkConstructionB2,Construct,1,8,803968,190.569401,1496
checkConstructionB2,Construct,1,9,803968,179.71673,1496
checkConstructionB2,Construct,1,10,803968,197.535723,1496
checkConstructionB2,Construct,1024,1,4912,30337.438925,50944
checkConstructionB2,Construct,1024,2,4912,26731.37215,50944
checkConstructionB2,Construct,1024,3,4912,25468.526059,50944
checkConstructionB2,Construct,1024,4,4912,24629.662052,50944
checkConstructionB2,Construct,1024,5,4912,24970.419381,50944
checkConstructionB2,Construct,1024,6,4912,26159.995928,50944
checkConstructionB2,Construct,1024,7,4912,25008.061889,50944
checkConstructionB2,Construct,1024,8,4912,26359.324104,50944
checkConstructionB2,Construct,1024,9,4912,24761.074919,50944
checkConstructionB2,Construct,1024,10,4912,24800.285016,50944
checkConstructionB2,Construct,100000,1,32,5695564.0625,4870250
checkConstructionB2,Construct,100000,2,32,5267326.5625,4870250
checkConstructionB2,Construct,100000,3,32,5728989.0625,4870250
checkConstructionB2,Construct,100000,4,32,5623235.9375,4870250
checkConstructionB2,Construct,100000,5,32,5222523.4375,4870250
checkConstructionB2,Construct,100000,6,32,6206814.0625,4870250
checkConstructionB2,Construct,100000,7,32,5710429.6875,4870250
checkConstructionB2,Construct,100000,8,32,5264182.8125,4870250
checkConstructionB2,Construct,100000,9,32,5264379.6875,4870250
checkConstructionB2,Construct,100000,10,32,6122573.4375,4870250
checkConstructionA2,Construct,1,1,538432,264.843564,1544
checkConstructionA2,Construct,1,2,538432,276.075623,1544
checkConstructionA2,Construct,1,3,538432,282.125969,1544
checkConstructionA2,Construct,1,4,538432,269.266593,1544
checkConstructionA2,Construct,1,5,538432,267.511496,1544
checkConstructionA2,Construct,1,6,538432,302.851706,1544
checkConstructionA2,Construct,1,7,538432,287.291524,1544
checkConstructionA2,Construct,1,8,538432,296.361008,1544
checkConstructionA2,Construct,1,9,538432,300.787193,1544
checkConstructionA2,Construct,1,10,538432,277.749929,1544
checkConstructionA2,Construct,1024,1,4672,32495.526541,50992
checkConstructionA2,Construct,1024,2,4672,32651.626712,50992
checkConstructionA2,Construct,1024,3,4672,33996.339897,50992
checkConstructionA2,Construct,1024,4,4672,33178.510274,50992
checkConstructionA2,Construct,1024,5,4672,32895.141267,50992
checkConstructionA2,Construct,1024,6,4672,33610.423801,50992
checkConstructionA2,Construct,1024,7,4672,35032.577055,50992
checkConstructionA2,Construct,1024,8,4672,32934.225171,50992
checkConstructionA2,Construct,1024,9,4672,33322.902397,50992
checkConstructionA2,Construct,1024,10,4672,33095.376712,50992
checkConstructionA2,Construct,100000,1,32,6308637.5,4870572
checkConstructionA2,Construct,100000,2,32,7437859.375,4870572
checkConstructionA2,Construct,100000,3,32,7121478.125,4870572
checkConstructionA2,Construct,100000,4,32,7063190.625,4870572
checkConstructionA2,Construct,100000,5,32,7226675.0,4870572
checkConstructionA2,Construct,100000,6,32,7080390.625,4870572
checkConstructionA2,Construct,100000,7,32,7193493.75,4870572
checkConstructionA2,Construct,100000,8,32,7212709.375,4870572
checkConstructionA2,Construct,100000,9,32,7162456.25,4870572
checkConstructionA2,Construct,100000,10,32,7193359.375,4870572
```

</details>

<details>
<summary>Tiering on · 240 measured iterations as CSV</summary>

```csv
run,method,count,iteration,operations,ns_per_op,allocated_B_per_op
checkConstructionA1,Construct,1,1,632288,220.361607,1544
checkConstructionA1,Construct,1,2,632288,214.264702,1544
checkConstructionA1,Construct,1,3,632288,215.513342,1544
checkConstructionA1,Construct,1,4,632288,205.639202,1544
checkConstructionA1,Construct,1,5,632288,211.446999,1544
checkConstructionA1,Construct,1,6,632288,208.868743,1544
checkConstructionA1,Construct,1,7,632288,205.434549,1544
checkConstructionA1,Construct,1,8,632288,217.089364,1544
checkConstructionA1,Construct,1,9,632288,263.847962,1544
checkConstructionA1,Construct,1,10,632288,237.69896,1544
checkConstructionA1,Construct,1024,1,6976,21009.475344,50992
checkConstructionA1,Construct,1024,2,6976,21069.552752,50992
checkConstructionA1,Construct,1024,3,6976,21243.950688,50992
checkConstructionA1,Construct,1024,4,6976,21161.281537,50992
checkConstructionA1,Construct,1024,5,6976,20590.897362,50992
checkConstructionA1,Construct,1024,6,6976,20537.944381,50992
checkConstructionA1,Construct,1024,7,6976,20603.168005,50992
checkConstructionA1,Construct,1024,8,6976,21007.525803,50992
checkConstructionA1,Construct,1024,9,6976,20852.09289,50992
checkConstructionA1,Construct,1024,10,6976,20961.43922,50992
checkConstructionA1,Construct,100000,1,32,6152318.75,4870495
checkConstructionA1,Construct,100000,2,32,6081309.375,4870495
checkConstructionA1,Construct,100000,3,32,5414828.125,4870495
checkConstructionA1,Construct,100000,4,32,5800484.375,4870495
checkConstructionA1,Construct,100000,5,32,5223318.75,4870495
checkConstructionA1,Construct,100000,6,32,5473087.5,4870495
checkConstructionA1,Construct,100000,7,32,5372596.875,4870495
checkConstructionA1,Construct,100000,8,32,5278993.75,4870495
checkConstructionA1,Construct,100000,9,32,5666187.5,4870495
checkConstructionA1,Construct,100000,10,32,5544003.125,4870495
checkConstructionB1,Construct,1,1,886752,189.228217,1496
checkConstructionB1,Construct,1,2,886752,193.327898,1496
checkConstructionB1,Construct,1,3,886752,212.456809,1496
checkConstructionB1,Construct,1,4,886752,177.404957,1496
checkConstructionB1,Construct,1,5,886752,189.538225,1496
checkConstructionB1,Construct,1,6,886752,190.917641,1496
checkConstructionB1,Construct,1,7,886752,196.04399,1496
checkConstructionB1,Construct,1,8,886752,190.198161,1496
checkConstructionB1,Construct,1,9,886752,179.863254,1496
checkConstructionB1,Construct,1,10,886752,174.754385,1496
checkConstructionB1,Construct,1024,1,8560,17483.609813,50944
checkConstructionB1,Construct,1024,2,8560,17037.827103,50944
checkConstructionB1,Construct,1024,3,8560,16822.383178,50944
checkConstructionB1,Construct,1024,4,8560,16823.247664,50944
checkConstructionB1,Construct,1024,5,8560,16822.126168,50944
checkConstructionB1,Construct,1024,6,8560,16904.123832,50944
checkConstructionB1,Construct,1024,7,8560,17356.133178,50944
checkConstructionB1,Construct,1024,8,8560,17850.350467,50944
checkConstructionB1,Construct,1024,9,8560,17784.766355,50944
checkConstructionB1,Construct,1024,10,8560,17889.193925,50944
checkConstructionB1,Construct,100000,1,32,5175687.5,4870250
checkConstructionB1,Construct,100000,2,32,5259212.5,4870250
checkConstructionB1,Construct,100000,3,32,5179343.75,4870250
checkConstructionB1,Construct,100000,4,32,5247818.75,4870250
checkConstructionB1,Construct,100000,5,32,5215796.875,4870250
checkConstructionB1,Construct,100000,6,32,5216637.5,4870250
checkConstructionB1,Construct,100000,7,32,5149856.25,4870250
checkConstructionB1,Construct,100000,8,32,5243612.5,4870250
checkConstructionB1,Construct,100000,9,32,5197075.0,4870250
checkConstructionB1,Construct,100000,10,32,5312690.625,4870250
checkConstructionB2,Construct,1,1,1079024,140.018109,1496
checkConstructionB2,Construct,1,2,1079024,142.218431,1496
checkConstructionB2,Construct,1,3,1079024,150.414912,1496
checkConstructionB2,Construct,1,4,1079024,157.056192,1496
checkConstructionB2,Construct,1,5,1079024,145.054234,1496
checkConstructionB2,Construct,1,6,1079024,139.108954,1496
checkConstructionB2,Construct,1,7,1079024,140.494929,1496
checkConstructionB2,Construct,1,8,1079024,158.586185,1496
checkConstructionB2,Construct,1,9,1079024,152.854246,1496
checkConstructionB2,Construct,1,10,1079024,143.380221,1496
checkConstructionB2,Construct,1024,1,8800,17172.613636,50944
checkConstructionB2,Construct,1024,2,8800,16717.068182,50944
checkConstructionB2,Construct,1024,3,8800,16970.693182,50944
checkConstructionB2,Construct,1024,4,8800,16953.727273,50944
checkConstructionB2,Construct,1024,5,8800,16746.727273,50944
checkConstructionB2,Construct,1024,6,8800,17094.795455,50944
checkConstructionB2,Construct,1024,7,8800,18346.136364,50944
checkConstructionB2,Construct,1024,8,8800,17664.125,50944
checkConstructionB2,Construct,1024,9,8800,16743.977273,50944
checkConstructionB2,Construct,1024,10,8800,16628.056818,50944
checkConstructionB2,Construct,100000,1,32,5346998.4375,4870250
checkConstructionB2,Construct,100000,2,32,5512798.4375,4870250
checkConstructionB2,Construct,100000,3,32,5738389.0625,4870250
checkConstructionB2,Construct,100000,4,32,4730548.4375,4870250
checkConstructionB2,Construct,100000,5,32,4782645.3125,4870250
checkConstructionB2,Construct,100000,6,32,5252104.6875,4870250
checkConstructionB2,Construct,100000,7,32,4820279.6875,4870250
checkConstructionB2,Construct,100000,8,32,4783576.5625,4870250
checkConstructionB2,Construct,100000,9,32,5180176.5625,4870250
checkConstructionB2,Construct,100000,10,32,4703335.9375,4870250
checkConstructionA2,Construct,1,1,747136,198.34073,1544
checkConstructionA2,Construct,1,2,747136,216.955949,1544
checkConstructionA2,Construct,1,3,747136,208.578224,1544
checkConstructionA2,Construct,1,4,747136,213.018112,1544
checkConstructionA2,Construct,1,5,747136,206.370192,1544
checkConstructionA2,Construct,1,6,747136,211.76854,1544
checkConstructionA2,Construct,1,7,747136,209.988677,1544
checkConstructionA2,Construct,1,8,747136,242.076141,1544
checkConstructionA2,Construct,1,9,747136,230.159302,1544
checkConstructionA2,Construct,1,10,747136,202.259562,1544
checkConstructionA2,Construct,1024,1,6752,21353.643365,50992
checkConstructionA2,Construct,1024,2,6752,21407.153436,50992
checkConstructionA2,Construct,1024,3,6752,21306.457346,50992
checkConstructionA2,Construct,1024,4,6752,21235.722749,50992
checkConstructionA2,Construct,1024,5,6752,20926.718009,50992
checkConstructionA2,Construct,1024,6,6752,20990.165877,50992
checkConstructionA2,Construct,1024,7,6752,20740.773104,50992
checkConstructionA2,Construct,1024,8,6752,20747.778436,50992
checkConstructionA2,Construct,1024,9,6752,20779.280213,50992
checkConstructionA2,Construct,1024,10,6752,20887.440758,50992
checkConstructionA2,Construct,100000,1,32,6178871.875,4870482
checkConstructionA2,Construct,100000,2,32,7326953.125,4870482
checkConstructionA2,Construct,100000,3,32,7031278.125,4870482
checkConstructionA2,Construct,100000,4,32,7646584.375,4870482
checkConstructionA2,Construct,100000,5,32,6621528.125,4870482
checkConstructionA2,Construct,100000,6,32,6366565.625,4870482
checkConstructionA2,Construct,100000,7,32,6442487.5,4870482
checkConstructionA2,Construct,100000,8,32,6870531.25,4870482
checkConstructionA2,Construct,100000,9,32,5385356.25,4870482
checkConstructionA2,Construct,100000,10,32,6150015.625,4870482
checkConstructionA3,Construct,1,1,630880,252.318507,1544
checkConstructionA3,Construct,1,2,630880,261.55608,1544
checkConstructionA3,Construct,1,3,630880,273.559631,1544
checkConstructionA3,Construct,1,4,630880,260.1509,1544
checkConstructionA3,Construct,1,5,630880,242.474797,1544
checkConstructionA3,Construct,1,6,630880,244.465667,1544
checkConstructionA3,Construct,1,7,630880,239.673313,1544
checkConstructionA3,Construct,1,8,630880,230.980535,1544
checkConstructionA3,Construct,1,9,630880,240.420365,1544
checkConstructionA3,Construct,1,10,630880,227.371291,1544
checkConstructionA3,Construct,1024,1,6672,24382.059353,50992
checkConstructionA3,Construct,1024,2,6672,22696.657674,50992
checkConstructionA3,Construct,1024,3,6672,24696.417866,50992
checkConstructionA3,Construct,1024,4,6672,23360.536571,50992
checkConstructionA3,Construct,1024,5,6672,22745.818345,50992
checkConstructionA3,Construct,1024,6,6672,22262.739808,50992
checkConstructionA3,Construct,1024,7,6672,22845.578537,50992
checkConstructionA3,Construct,1024,8,6672,22093.705036,50992
checkConstructionA3,Construct,1024,9,6672,22714.418465,50992
checkConstructionA3,Construct,1024,10,6672,21813.159472,50992
checkConstructionA3,Construct,100000,1,32,6869478.125,4870297
checkConstructionA3,Construct,100000,2,32,6556528.125,4870297
checkConstructionA3,Construct,100000,3,32,7620000.0,4870297
checkConstructionA3,Construct,100000,4,32,6486684.375,4870297
checkConstructionA3,Construct,100000,5,32,7185237.5,4870297
checkConstructionA3,Construct,100000,6,32,6366112.5,4870297
checkConstructionA3,Construct,100000,7,32,6003103.125,4870297
checkConstructionA3,Construct,100000,8,32,6771003.125,4870297
checkConstructionA3,Construct,100000,9,32,7062712.5,4870297
checkConstructionA3,Construct,100000,10,32,6711853.125,4870297
checkConstructionB3,Construct,1,1,714880,252.713113,1496
checkConstructionB3,Construct,1,2,714880,261.048358,1496
checkConstructionB3,Construct,1,3,714880,246.426323,1496
checkConstructionB3,Construct,1,4,714880,193.94185,1496
checkConstructionB3,Construct,1,5,714880,221.138303,1496
checkConstructionB3,Construct,1,6,714880,273.871489,1496
checkConstructionB3,Construct,1,7,714880,202.245482,1496
checkConstructionB3,Construct,1,8,714880,204.634834,1496
checkConstructionB3,Construct,1,9,714880,196.476821,1496
checkConstructionB3,Construct,1,10,714880,214.897675,1496
checkConstructionB3,Construct,1024,1,7968,18788.14006,50944
checkConstructionB3,Construct,1024,2,7968,18540.261044,50944
checkConstructionB3,Construct,1024,3,7968,18323.569277,50944
checkConstructionB3,Construct,1024,4,7968,18875.941265,50944
checkConstructionB3,Construct,1024,5,7968,18864.533133,50944
checkConstructionB3,Construct,1024,6,7968,18829.907129,50944
checkConstructionB3,Construct,1024,7,7968,19480.986446,50944
checkConstructionB3,Construct,1024,8,7968,19333.935743,50944
checkConstructionB3,Construct,1024,9,7968,19179.530622,50944
checkConstructionB3,Construct,1024,10,7968,18621.23494,50944
checkConstructionB3,Construct,100000,1,32,5277670.3125,4870250
checkConstructionB3,Construct,100000,2,32,6566604.6875,4870250
checkConstructionB3,Construct,100000,3,32,6798542.1875,4870250
checkConstructionB3,Construct,100000,4,32,7114145.3125,4870250
checkConstructionB3,Construct,100000,5,32,7138614.0625,4870250
checkConstructionB3,Construct,100000,6,32,6735417.1875,4870250
checkConstructionB3,Construct,100000,7,32,7073657.8125,4870250
checkConstructionB3,Construct,100000,8,32,5602592.1875,4870250
checkConstructionB3,Construct,100000,9,32,5200435.9375,4870250
checkConstructionB3,Construct,100000,10,32,6140517.1875,4870250
checkConstructionB4,Construct,1,1,757344,224.859113,1496
checkConstructionB4,Construct,1,2,757344,232.421594,1496
checkConstructionB4,Construct,1,3,757344,216.646332,1496
checkConstructionB4,Construct,1,4,757344,222.094055,1496
checkConstructionB4,Construct,1,5,757344,187.680763,1496
checkConstructionB4,Construct,1,6,757344,215.381121,1496
checkConstructionB4,Construct,1,7,757344,201.930431,1496
checkConstructionB4,Construct,1,8,757344,225.042913,1496
checkConstructionB4,Construct,1,9,757344,216.444971,1496
checkConstructionB4,Construct,1,10,757344,236.047952,1496
checkConstructionB4,Construct,1024,1,7584,21425.619726,50944
checkConstructionB4,Construct,1024,2,7584,23116.666667,50944
checkConstructionB4,Construct,1024,3,7584,21863.871308,50944
checkConstructionB4,Construct,1024,4,7584,22152.584388,50944
checkConstructionB4,Construct,1024,5,7584,22353.045886,50944
checkConstructionB4,Construct,1024,6,7584,22032.726793,50944
checkConstructionB4,Construct,1024,7,7584,24277.703059,50944
checkConstructionB4,Construct,1024,8,7584,21940.519515,50944
checkConstructionB4,Construct,1024,9,7584,21883.386076,50944
checkConstructionB4,Construct,1024,10,7584,21636.603376,50944
checkConstructionB4,Construct,100000,1,32,6699782.8125,4870250
checkConstructionB4,Construct,100000,2,32,5961092.1875,4870250
checkConstructionB4,Construct,100000,3,32,6157298.4375,4870250
checkConstructionB4,Construct,100000,4,32,5620664.0625,4870250
checkConstructionB4,Construct,100000,5,32,5770757.8125,4870250
checkConstructionB4,Construct,100000,6,32,5770701.5625,4870250
checkConstructionB4,Construct,100000,7,32,6546132.8125,4870250
checkConstructionB4,Construct,100000,8,32,6134867.1875,4870250
checkConstructionB4,Construct,100000,9,32,6219904.6875,4870250
checkConstructionB4,Construct,100000,10,32,6571107.8125,4870250
checkConstructionA4,Construct,1,1,614448,236.247819,1544
checkConstructionA4,Construct,1,2,614448,243.453799,1544
checkConstructionA4,Construct,1,3,614448,244.878004,1544
checkConstructionA4,Construct,1,4,614448,232.042419,1544
checkConstructionA4,Construct,1,5,614448,239.225614,1544
checkConstructionA4,Construct,1,6,614448,253.491264,1544
checkConstructionA4,Construct,1,7,614448,234.721408,1544
checkConstructionA4,Construct,1,8,614448,235.36654,1544
checkConstructionA4,Construct,1,9,614448,234.181249,1544
checkConstructionA4,Construct,1,10,614448,222.192602,1544
checkConstructionA4,Construct,1024,1,6704,24899.761337,50992
checkConstructionA4,Construct,1024,2,6704,25718.048926,50992
checkConstructionA4,Construct,1024,3,6704,26126.610979,50992
checkConstructionA4,Construct,1024,4,6704,26461.127685,50992
checkConstructionA4,Construct,1024,5,6704,26264.558473,50992
checkConstructionA4,Construct,1024,6,6704,25506.622912,50992
checkConstructionA4,Construct,1024,7,6704,25976.342482,50992
checkConstructionA4,Construct,1024,8,6704,26679.9821,50992
checkConstructionA4,Construct,1024,9,6704,26210.26253,50992
checkConstructionA4,Construct,1024,10,6704,26191.452864,50992
checkConstructionA4,Construct,100000,1,32,6688768.75,4870297
checkConstructionA4,Construct,100000,2,32,6642537.5,4870297
checkConstructionA4,Construct,100000,3,32,6126537.5,4870297
checkConstructionA4,Construct,100000,4,32,6647856.25,4870297
checkConstructionA4,Construct,100000,5,32,6804371.875,4870297
checkConstructionA4,Construct,100000,6,32,6861878.125,4870297
checkConstructionA4,Construct,100000,7,32,6573525.0,4870297
checkConstructionA4,Construct,100000,8,32,7033040.625,4870297
checkConstructionA4,Construct,100000,9,32,6657440.625,4870297
checkConstructionA4,Construct,100000,10,32,6543493.75,4870297
```

</details>

<details>
<summary>Unchecked control · 120 measured iterations as CSV</summary>

```csv
run,method,count,iteration,operations,ns_per_op,allocated_B_per_op
checkConstructionA1,Construct,1,1,691152,225.802139,1480
checkConstructionA1,Construct,1,2,691152,252.685516,1480
checkConstructionA1,Construct,1,3,691152,259.698156,1480
checkConstructionA1,Construct,1,4,691152,224.011216,1480
checkConstructionA1,Construct,1,5,691152,246.907337,1480
checkConstructionA1,Construct,1,6,691152,324.793678,1480
checkConstructionA1,Construct,1,7,691152,313.254827,1480
checkConstructionA1,Construct,1,8,691152,291.958064,1480
checkConstructionA1,Construct,1,9,691152,303.98769,1480
checkConstructionA1,Construct,1,10,691152,291.373533,1480
checkConstructionA1,Construct,1024,1,5552,25233.303314,50928
checkConstructionA1,Construct,1024,2,5552,25272.04611,50928
checkConstructionA1,Construct,1024,3,5552,25697.100144,50928
checkConstructionA1,Construct,1024,4,5552,26021.613833,50928
checkConstructionA1,Construct,1024,5,5552,26432.294669,50928
checkConstructionA1,Construct,1024,6,5552,24832.294669,50928
checkConstructionA1,Construct,1024,7,5552,24578.152017,50928
checkConstructionA1,Construct,1024,8,5552,25299.729827,50928
checkConstructionA1,Construct,1024,9,5552,24951.188761,50928
checkConstructionA1,Construct,1024,10,5552,27912.373919,50928
checkConstructionA1,Construct,100000,1,32,6682154.6875,4870233
checkConstructionA1,Construct,100000,2,32,6295795.3125,4870233
checkConstructionA1,Construct,100000,3,32,6533817.1875,4870233
checkConstructionA1,Construct,100000,4,32,6954548.4375,4870233
checkConstructionA1,Construct,100000,5,32,6326564.0625,4870233
checkConstructionA1,Construct,100000,6,32,6111010.9375,4870233
checkConstructionA1,Construct,100000,7,32,6241979.6875,4870233
checkConstructionA1,Construct,100000,8,32,6197073.4375,4870233
checkConstructionA1,Construct,100000,9,32,5818510.9375,4870233
checkConstructionA1,Construct,100000,10,32,7752685.9375,4870233
checkConstructionB1,Construct,1,1,751152,203.577572,1496
checkConstructionB1,Construct,1,2,751152,205.186034,1496
checkConstructionB1,Construct,1,3,751152,209.203197,1496
checkConstructionB1,Construct,1,4,751152,204.697318,1496
checkConstructionB1,Construct,1,5,751152,211.071261,1496
checkConstructionB1,Construct,1,6,751152,216.01966,1496
checkConstructionB1,Construct,1,7,751152,238.283463,1496
checkConstructionB1,Construct,1,8,751152,257.786706,1496
checkConstructionB1,Construct,1,9,751152,213.191871,1496
checkConstructionB1,Construct,1,10,751152,239.002758,1496
checkConstructionB1,Construct,1024,1,6032,25370.872016,50944
checkConstructionB1,Construct,1024,2,6032,25907.742042,50944
checkConstructionB1,Construct,1024,3,6032,25658.156499,50944
checkConstructionB1,Construct,1024,4,6032,25817.42374,50944
checkConstructionB1,Construct,1024,5,6032,24357.543103,50944
checkConstructionB1,Construct,1024,6,6032,24388.411804,50944
checkConstructionB1,Construct,1024,7,6032,24686.372679,50944
checkConstructionB1,Construct,1024,8,6032,25121.535146,50944
checkConstructionB1,Construct,1024,9,6032,24225.165782,50944
checkConstructionB1,Construct,1024,10,6032,24493.849469,50944
checkConstructionB1,Construct,100000,1,32,6110415.625,4870250
checkConstructionB1,Construct,100000,2,32,6161934.375,4870250
checkConstructionB1,Construct,100000,3,32,5748668.75,4870250
checkConstructionB1,Construct,100000,4,32,5288275.0,4870250
checkConstructionB1,Construct,100000,5,32,6227540.625,4870250
checkConstructionB1,Construct,100000,6,32,6160375.0,4870250
checkConstructionB1,Construct,100000,7,32,6232978.125,4870250
checkConstructionB1,Construct,100000,8,32,6668896.875,4870250
checkConstructionB1,Construct,100000,9,32,6196690.625,4870250
checkConstructionB1,Construct,100000,10,32,6242200.0,4870250
checkConstructionB2,Construct,1,1,855472,195.094404,1496
checkConstructionB2,Construct,1,2,855472,205.542905,1496
checkConstructionB2,Construct,1,3,855472,188.735341,1496
checkConstructionB2,Construct,1,4,855472,185.758505,1496
checkConstructionB2,Construct,1,5,855472,185.069412,1496
checkConstructionB2,Construct,1,6,855472,190.730497,1496
checkConstructionB2,Construct,1,7,855472,188.27618,1496
checkConstructionB2,Construct,1,8,855472,182.337353,1496
checkConstructionB2,Construct,1,9,855472,179.532001,1496
checkConstructionB2,Construct,1,10,855472,179.647493,1496
checkConstructionB2,Construct,1024,1,6320,23850.838608,50944
checkConstructionB2,Construct,1024,2,6320,23888.765823,50944
checkConstructionB2,Construct,1024,3,6320,23817.025316,50944
checkConstructionB2,Construct,1024,4,6320,24108.781646,50944
checkConstructionB2,Construct,1024,5,6320,25776.93038,50944
checkConstructionB2,Construct,1024,6,6320,24674.968354,50944
checkConstructionB2,Construct,1024,7,6320,24324.050633,50944
checkConstructionB2,Construct,1024,8,6320,24758.212025,50944
checkConstructionB2,Construct,1024,9,6320,25883.781646,50944
checkConstructionB2,Construct,1024,10,6320,24688.908228,50944
checkConstructionB2,Construct,100000,1,32,6600837.5,4870250
checkConstructionB2,Construct,100000,2,32,6161484.375,4870250
checkConstructionB2,Construct,100000,3,32,6321590.625,4870250
checkConstructionB2,Construct,100000,4,32,5668212.5,4870250
checkConstructionB2,Construct,100000,5,32,6156203.125,4870250
checkConstructionB2,Construct,100000,6,32,6618140.625,4870250
checkConstructionB2,Construct,100000,7,32,6059818.75,4870250
checkConstructionB2,Construct,100000,8,32,6703296.875,4870250
checkConstructionB2,Construct,100000,9,32,6176906.25,4870250
checkConstructionB2,Construct,100000,10,32,6172765.625,4870250
checkConstructionA2,Construct,1,1,695024,210.236193,1480
checkConstructionA2,Construct,1,2,695024,214.377777,1480
checkConstructionA2,Construct,1,3,695024,210.601504,1480
checkConstructionA2,Construct,1,4,695024,216.005203,1480
checkConstructionA2,Construct,1,5,695024,217.695792,1480
checkConstructionA2,Construct,1,6,695024,202.774437,1480
checkConstructionA2,Construct,1,7,695024,230.816778,1480
checkConstructionA2,Construct,1,8,695024,211.06192,1480
checkConstructionA2,Construct,1,9,695024,213.961245,1480
checkConstructionA2,Construct,1,10,695024,211.890093,1480
checkConstructionA2,Construct,1024,1,5952,24828.578629,50928
checkConstructionA2,Construct,1024,2,5952,24770.900538,50928
checkConstructionA2,Construct,1024,3,5952,25527.268145,50928
checkConstructionA2,Construct,1024,4,5952,25857.392473,50928
checkConstructionA2,Construct,1024,5,5952,25747.513441,50928
checkConstructionA2,Construct,1024,6,5952,25496.925403,50928
checkConstructionA2,Construct,1024,7,5952,24739.247312,50928
checkConstructionA2,Construct,1024,8,5952,24445.497312,50928
checkConstructionA2,Construct,1024,9,5952,24889.818548,50928
checkConstructionA2,Construct,1024,10,5952,24534.509409,50928
checkConstructionA2,Construct,100000,1,32,5691775.0,4870232
checkConstructionA2,Construct,100000,2,32,6225884.375,4870232
checkConstructionA2,Construct,100000,3,32,6230865.625,4870232
checkConstructionA2,Construct,100000,4,32,6120746.875,4870232
checkConstructionA2,Construct,100000,5,32,6165528.125,4870232
checkConstructionA2,Construct,100000,6,32,6130868.75,4870232
checkConstructionA2,Construct,100000,7,32,6104253.125,4870232
checkConstructionA2,Construct,100000,8,32,5674568.75,4870232
checkConstructionA2,Construct,100000,9,32,5667378.125,4870232
checkConstructionA2,Construct,100000,10,32,6113231.25,4870232
```

</details>
