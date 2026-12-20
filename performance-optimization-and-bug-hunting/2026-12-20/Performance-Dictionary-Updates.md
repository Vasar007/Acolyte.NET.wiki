# Passing a factory argument to an expiring dictionary

[PR 301](https://github.com/Vasar007/Acolyte.NET/pull/301) removes two delegate wrappers from `AddOrUpdate<TArg>`.
The retry loop still invokes user code outside the lock and checks for a replacement before updating.
[[Performance-Integrated-Checks]] repeats the study after [PR 303](https://github.com/Vasar007/Acolyte.NET/pull/303).
The allocation savings held. The later timings did not establish a general speedup.
[PR 292](https://github.com/Vasar007/Acolyte.NET/pull/292) introduced the clock used by the expiry scan.

![Update, lookup and factory argument costs across live dictionary sizes](https://github.com/user-attachments/assets/755952d3-97e0-4e5f-8d30-2d91a357f552)

Passing the factory argument directly saved **168 bytes per hit** at every size. With one entry the average of the process medians fell from 161.9 to 128.0 ns. With 64 entries it fell from 722.0 to 682.6 ns.

At 1,024 entries every call still scans the dictionary. The argument overload took 2.4% longer in this series, within the variation between processes. The other update path took 0.8% longer. The unchanged lookup moved by up to 4.4% at one entry. Treat small timing differences as uncertain. The decision rests on the allocation change.

## Workload and results

We compared [0f64c1c](https://github.com/Vasar007/Acolyte.NET/commit/0f64c1c4d3f5be47e363a2eb980a89297a9826b4) and [e79d0da](https://github.com/Vasar007/Acolyte.NET/commit/e79d0dabd6348d7dcc39b80567ae27dc01dfde5a).
The integration of [PR 300](https://github.com/Vasar007/Acolyte.NET/pull/300) left the measured code and workload unchanged.
Each call looks up or updates a live key in a dictionary with 1, 64 or 1,024 entries.
Both update methods return the same stored instance. These cases exclude insertions, concurrent writers and expired entries.
The scan can remove other keys. Skipping it on a hit would break that guarantee.

| Operation | Items | Before ns (run medians) | After ns (run medians) | Change | B/op before → after |
| --- | ---: | ---: | ---: | ---: | ---: |
| Lookup | 1 | 103.6 (102.0 / 105.2) | 99.0 (97.4 / 100.6) | -4.4% | 64 → 64 |
| Update | 1 | 139.2 (138.7 / 139.6) | 133.0 (132.7 / 133.3) | -4.4% | 64 → 64 |
| Update with TArg | 1 | 161.9 (152.3 / 171.5) | 128.0 (128.7 / 127.2) | -21.0% | 232 → 64 |
| Lookup | 64 | 670.9 (668.4 / 673.5) | 666.6 (665.4 / 667.7) | -0.6% · unclear | 64 → 64 |
| Update | 64 | 701.9 (696.5 / 707.2) | 692.2 (688.7 / 695.6) | -1.4% · unclear | 64 → 64 |
| Update with TArg | 64 | 722.0 (707.3 / 736.7) | 682.6 (679.9 / 685.3) | -5.5% | 232 → 64 |
| Lookup | 1024 | 10,805.0 (10,786.0 / 10,824.1) | 10,822.1 (10,879.5 / 10,764.8) | +0.2% · unclear | 64 → 64 |
| Update | 1024 | 10,751.3 (10,748.4 / 10,754.2) | 10,837.3 (10,848.3 / 10,826.2) | +0.8% | 64 → 64 |
| Update with TArg | 1024 | 10,783.5 (10,837.6 / 10,729.5) | 11,046.2 (10,844.3 / 11,248.0) | +2.4% · unclear | 232 → 64 |

## Reproduction

BenchmarkDotNet 0.15.8 on Windows 11 x64, Ryzen 9 5900X, SDK 10.0.405, .NET 10.0.16. We ran A, B, B, A in fresh processes. Each result is the mean of two process medians. Parentheses and whiskers show the two medians. A timing is unclear if the ranges overlap or the difference is no larger than the spread within either version. This is a noise check, not a significance test.

```shell
dotnet run -c Release --project Acolyte.Benchmarks -- --filter "*ExpiryBenchmarks*" --launchCount 1 --warmupCount 5 --iterationCount 10 --iterationTime 150 --outliers DontRemove --exporters JSON --allStats --envVars DOTNET_TieredCompilation:0 --artifacts BenchmarkDotNet.Artifacts/run-01
```

Change the output folder for each run. [PR 297](https://github.com/Vasar007/Acolyte.NET/pull/297) adds the workloads.

The four runs used the same benchmark source, Git blob `ef7abc36b9baf7d22da7223f64a5a13003dacd71`.
The [baseline study](https://github.com/Vasar007/Acolyte.NET/wiki/Performance-Lifetime-Baseline) covers the other helpers.

<details>
<summary>All 360 measured iterations as CSV</summary>

```csv
run,method,count,iteration,operations,ns_per_op,allocated_B_per_op
checkExpiryA1,Lookup,1,1,1520256,97.175607,64
checkExpiryA1,Lookup,1,2,1520256,96.934793,64
checkExpiryA1,Lookup,1,3,1520256,97.114499,64
checkExpiryA1,Lookup,1,4,1520256,97.082926,64
checkExpiryA1,Lookup,1,5,1520256,102.073795,64
checkExpiryA1,Lookup,1,6,1520256,102.189894,64
checkExpiryA1,Lookup,1,7,1520256,101.870014,64
checkExpiryA1,Lookup,1,8,1520256,108.069825,64
checkExpiryA1,Lookup,1,9,1520256,103.247545,64
checkExpiryA1,Lookup,1,10,1520256,107.234505,64
checkExpiryA1,Update,1,1,1129664,131.198392,64
checkExpiryA1,Update,1,2,1129664,139.502277,64
checkExpiryA1,Update,1,3,1129664,137.739717,64
checkExpiryA1,Update,1,4,1129664,138.938835,64
checkExpiryA1,Update,1,5,1129664,138.522162,64
checkExpiryA1,Update,1,6,1129664,141.275016,64
checkExpiryA1,Update,1,7,1129664,138.50791,64
checkExpiryA1,Update,1,8,1129664,138.544027,64
checkExpiryA1,Update,1,9,1129664,142.754925,64
checkExpiryA1,Update,1,10,1129664,146.189309,64
checkExpiryA1,UpdateWithArgument,1,1,1011360,149.043268,232
checkExpiryA1,UpdateWithArgument,1,2,1011360,171.399106,232
checkExpiryA1,UpdateWithArgument,1,3,1011360,152.061185,232
checkExpiryA1,UpdateWithArgument,1,4,1011360,167.106075,232
checkExpiryA1,UpdateWithArgument,1,5,1011360,152.624782,232
checkExpiryA1,UpdateWithArgument,1,6,1011360,155.899877,232
checkExpiryA1,UpdateWithArgument,1,7,1011360,151.848699,232
checkExpiryA1,UpdateWithArgument,1,8,1011360,161.326926,232
checkExpiryA1,UpdateWithArgument,1,9,1011360,148.627096,232
checkExpiryA1,UpdateWithArgument,1,10,1011360,146.297263,232
checkExpiryA1,Lookup,64,1,222352,671.732883,64
checkExpiryA1,Lookup,64,2,222352,667.275536,64
checkExpiryA1,Lookup,64,3,222352,667.786887,64
checkExpiryA1,Lookup,64,4,222352,668.394033,64
checkExpiryA1,Lookup,64,5,222352,668.677817,64
checkExpiryA1,Lookup,64,6,222352,666.72056,64
checkExpiryA1,Lookup,64,7,222352,664.934653,64
checkExpiryA1,Lookup,64,8,222352,672.676882,64
checkExpiryA1,Lookup,64,9,222352,669.054247,64
checkExpiryA1,Lookup,64,10,222352,668.350408,64
checkExpiryA1,Update,64,1,215584,695.947751,64
checkExpiryA1,Update,64,2,215584,691.153332,64
checkExpiryA1,Update,64,3,215584,693.550542,64
checkExpiryA1,Update,64,4,215584,697.082344,64
checkExpiryA1,Update,64,5,215584,684.869007,64
checkExpiryA1,Update,64,6,215584,682.68378,64
checkExpiryA1,Update,64,7,215584,699.63077,64
checkExpiryA1,Update,64,8,215584,698.394593,64
checkExpiryA1,Update,64,9,215584,719.097892,64
checkExpiryA1,Update,64,10,215584,721.905151,64
checkExpiryA1,UpdateWithArgument,64,1,212496,715.055342,232
checkExpiryA1,UpdateWithArgument,64,2,212496,709.069818,232
checkExpiryA1,UpdateWithArgument,64,3,212496,706.944131,232
checkExpiryA1,UpdateWithArgument,64,4,212496,701.666855,232
checkExpiryA1,UpdateWithArgument,64,5,212496,704.283845,232
checkExpiryA1,UpdateWithArgument,64,6,212496,711.264683,232
checkExpiryA1,UpdateWithArgument,64,7,212496,706.051408,232
checkExpiryA1,UpdateWithArgument,64,8,212496,703.198648,232
checkExpiryA1,UpdateWithArgument,64,9,212496,722.017356,232
checkExpiryA1,UpdateWithArgument,64,10,212496,707.721087,232
checkExpiryA1,Lookup,1024,1,14064,10673.68103,64
checkExpiryA1,Lookup,1024,2,14064,10944.699232,64
checkExpiryA1,Lookup,1024,3,14064,10781.694397,64
checkExpiryA1,Lookup,1024,4,14064,10653.921359,64
checkExpiryA1,Lookup,1024,5,14064,10668.945535,64
checkExpiryA1,Lookup,1024,6,14064,10806.836604,64
checkExpiryA1,Lookup,1024,7,14064,10806.537969,64
checkExpiryA1,Lookup,1024,8,14064,10781.680176,64
checkExpiryA1,Lookup,1024,9,14064,10790.22682,64
checkExpiryA1,Lookup,1024,10,14064,10818.04963,64
checkExpiryA1,Update,1024,1,14000,10716.446429,64
checkExpiryA1,Update,1024,2,14000,10780.325,64
checkExpiryA1,Update,1024,3,14000,10701.303571,64
checkExpiryA1,Update,1024,4,14000,10706.175,64
checkExpiryA1,Update,1024,5,14000,10703.917857,64
checkExpiryA1,Update,1024,6,14000,10687.617857,64
checkExpiryA1,Update,1024,7,14000,10838.296429,64
checkExpiryA1,Update,1024,8,14000,10801.346429,64
checkExpiryA1,Update,1024,9,14000,10815.953571,64
checkExpiryA1,Update,1024,10,14000,10803.717857,64
checkExpiryA1,UpdateWithArgument,1024,1,13824,10760.51794,232
checkExpiryA1,UpdateWithArgument,1024,2,13824,10787.123843,232
checkExpiryA1,UpdateWithArgument,1024,3,13824,10802.271412,232
checkExpiryA1,UpdateWithArgument,1024,4,13824,10847.395833,232
checkExpiryA1,UpdateWithArgument,1024,5,13824,10878.414352,232
checkExpiryA1,UpdateWithArgument,1024,6,13824,10797.171586,232
checkExpiryA1,UpdateWithArgument,1024,7,13824,10834.027778,232
checkExpiryA1,UpdateWithArgument,1024,8,13824,10849.73235,232
checkExpiryA1,UpdateWithArgument,1024,9,13824,10841.080729,232
checkExpiryA1,UpdateWithArgument,1024,10,13824,10858.02228,232
checkExpiryB1,Lookup,1,1,1462304,99.193123,64
checkExpiryB1,Lookup,1,2,1462304,97.040355,64
checkExpiryB1,Lookup,1,3,1462304,97.329625,64
checkExpiryB1,Lookup,1,4,1462304,97.48568,64
checkExpiryB1,Lookup,1,5,1462304,97.94687,64
checkExpiryB1,Lookup,1,6,1462304,97.59961,64
checkExpiryB1,Lookup,1,7,1462304,96.197439,64
checkExpiryB1,Lookup,1,8,1462304,99.623676,64
checkExpiryB1,Lookup,1,9,1462304,96.306787,64
checkExpiryB1,Lookup,1,10,1462304,96.679145,64
checkExpiryB1,Update,1,1,1105408,134.611202,64
checkExpiryB1,Update,1,2,1105408,132.24547,64
checkExpiryB1,Update,1,3,1105408,132.588148,64
checkExpiryB1,Update,1,4,1105408,131.578476,64
checkExpiryB1,Update,1,5,1105408,131.713811,64
checkExpiryB1,Update,1,6,1105408,131.799752,64
checkExpiryB1,Update,1,7,1105408,141.368436,64
checkExpiryB1,Update,1,8,1105408,134.890918,64
checkExpiryB1,Update,1,9,1105408,135.49133,64
checkExpiryB1,Update,1,10,1105408,132.887043,64
checkExpiryB1,UpdateWithArgument,1,1,1160576,129.970894,64
checkExpiryB1,UpdateWithArgument,1,2,1160576,128.939768,64
checkExpiryB1,UpdateWithArgument,1,3,1160576,128.190399,64
checkExpiryB1,UpdateWithArgument,1,4,1160576,128.752706,64
checkExpiryB1,UpdateWithArgument,1,5,1160576,129.068842,64
checkExpiryB1,UpdateWithArgument,1,6,1160576,128.159466,64
checkExpiryB1,UpdateWithArgument,1,7,1160576,128.675761,64
checkExpiryB1,UpdateWithArgument,1,8,1160576,127.407942,64
checkExpiryB1,UpdateWithArgument,1,9,1160576,127.091548,64
checkExpiryB1,UpdateWithArgument,1,10,1160576,129.415566,64
checkExpiryB1,Lookup,64,1,224608,689.800007,64
checkExpiryB1,Lookup,64,2,224608,682.585215,64
checkExpiryB1,Lookup,64,3,224608,671.450705,64
checkExpiryB1,Lookup,64,4,224608,669.314984,64
checkExpiryB1,Lookup,64,5,224608,663.710108,64
checkExpiryB1,Lookup,64,6,224608,660.813506,64
checkExpiryB1,Lookup,64,7,224608,664.648187,64
checkExpiryB1,Lookup,64,8,224608,661.277426,64
checkExpiryB1,Lookup,64,9,224608,666.214917,64
checkExpiryB1,Lookup,64,10,224608,661.412327,64
checkExpiryB1,Update,64,1,217104,696.718393,64
checkExpiryB1,Update,64,2,217104,686.457412,64
checkExpiryB1,Update,64,3,217104,689.272653,64
checkExpiryB1,Update,64,4,217104,687.984791,64
checkExpiryB1,Update,64,5,217104,688.187919,64
checkExpiryB1,Update,64,6,217104,696.634562,64
checkExpiryB1,Update,64,7,217104,686.883936,64
checkExpiryB1,Update,64,8,217104,687.489636,64
checkExpiryB1,Update,64,9,217104,691.909177,64
checkExpiryB1,Update,64,10,217104,704.422074,64
checkExpiryB1,UpdateWithArgument,64,1,220704,695.434836,64
checkExpiryB1,UpdateWithArgument,64,2,220704,679.395253,64
checkExpiryB1,UpdateWithArgument,64,3,220704,680.041368,64
checkExpiryB1,UpdateWithArgument,64,4,220704,680.239823,64
checkExpiryB1,UpdateWithArgument,64,5,220704,680.581458,64
checkExpiryB1,UpdateWithArgument,64,6,220704,679.276089,64
checkExpiryB1,UpdateWithArgument,64,7,220704,678.552949,64
checkExpiryB1,UpdateWithArgument,64,8,220704,680.508962,64
checkExpiryB1,UpdateWithArgument,64,9,220704,677.815309,64
checkExpiryB1,UpdateWithArgument,64,10,220704,679.79579,64
checkExpiryB1,Lookup,1024,1,13824,10727.217159,64
checkExpiryB1,Lookup,1024,2,13824,10886.150897,64
checkExpiryB1,Lookup,1024,3,13824,11050.640191,64
checkExpiryB1,Lookup,1024,4,13824,11244.505932,64
checkExpiryB1,Lookup,1024,5,13824,10865.143953,64
checkExpiryB1,Lookup,1024,6,13824,10853.606047,64
checkExpiryB1,Lookup,1024,7,13824,10872.811777,64
checkExpiryB1,Lookup,1024,8,13824,10930.949797,64
checkExpiryB1,Lookup,1024,9,13824,10846.321615,64
checkExpiryB1,Lookup,1024,10,13824,10927.586082,64
checkExpiryB1,Update,1024,1,14048,10731.734055,64
checkExpiryB1,Update,1024,2,14048,10693.465262,64
checkExpiryB1,Update,1024,3,14048,10806.43508,64
checkExpiryB1,Update,1024,4,14048,10844.639806,64
checkExpiryB1,Update,1024,5,14048,11024.302392,64
checkExpiryB1,Update,1024,6,14048,10851.993166,64
checkExpiryB1,Update,1024,7,14048,10842.853075,64
checkExpiryB1,Update,1024,8,14048,10900.363041,64
checkExpiryB1,Update,1024,9,14048,11011.3041,64
checkExpiryB1,Update,1024,10,14048,10858.100797,64
checkExpiryB1,UpdateWithArgument,1024,1,13744,10834.400466,64
checkExpiryB1,UpdateWithArgument,1024,2,13744,10817.287544,64
checkExpiryB1,UpdateWithArgument,1024,3,13744,11066.85099,64
checkExpiryB1,UpdateWithArgument,1024,4,13744,10914.988359,64
checkExpiryB1,UpdateWithArgument,1024,5,13744,10902.772119,64
checkExpiryB1,UpdateWithArgument,1024,6,13744,10859.502328,64
checkExpiryB1,UpdateWithArgument,1024,7,13744,10838.394936,64
checkExpiryB1,UpdateWithArgument,1024,8,13744,10786.350407,64
checkExpiryB1,UpdateWithArgument,1024,9,13744,10796.1656,64
checkExpiryB1,UpdateWithArgument,1024,10,13744,10850.261932,64
checkExpiryB2,Lookup,1,1,1547056,99.25717,64
checkExpiryB2,Lookup,1,2,1547056,99.11128,64
checkExpiryB2,Lookup,1,3,1547056,98.063225,64
checkExpiryB2,Lookup,1,4,1547056,99.210694,64
checkExpiryB2,Lookup,1,5,1547056,104.54502,64
checkExpiryB2,Lookup,1,6,1547056,102.817998,64
checkExpiryB2,Lookup,1,7,1547056,102.82918,64
checkExpiryB2,Lookup,1,8,1547056,96.457917,64
checkExpiryB2,Lookup,1,9,1547056,101.944015,64
checkExpiryB2,Lookup,1,10,1547056,102.081825,64
checkExpiryB2,Update,1,1,1099360,133.8758,64
checkExpiryB2,Update,1,2,1099360,132.705756,64
checkExpiryB2,Update,1,3,1099360,133.712342,64
checkExpiryB2,Update,1,4,1099360,133.976859,64
checkExpiryB2,Update,1,5,1099360,132.961541,64
checkExpiryB2,Update,1,6,1099360,133.245434,64
checkExpiryB2,Update,1,7,1099360,133.440911,64
checkExpiryB2,Update,1,8,1099360,133.727623,64
checkExpiryB2,Update,1,9,1099360,132.910966,64
checkExpiryB2,Update,1,10,1099360,133.155654,64
checkExpiryB2,UpdateWithArgument,1,1,1168432,128.311361,64
checkExpiryB2,UpdateWithArgument,1,2,1168432,129.524183,64
checkExpiryB2,UpdateWithArgument,1,3,1168432,127.868631,64
checkExpiryB2,UpdateWithArgument,1,4,1168432,127.39723,64
checkExpiryB2,UpdateWithArgument,1,5,1168432,126.972644,64
checkExpiryB2,UpdateWithArgument,1,6,1168432,127.029044,64
checkExpiryB2,UpdateWithArgument,1,7,1168432,126.520842,64
checkExpiryB2,UpdateWithArgument,1,8,1168432,125.754088,64
checkExpiryB2,UpdateWithArgument,1,9,1168432,125.684849,64
checkExpiryB2,UpdateWithArgument,1,10,1168432,127.651502,64
checkExpiryB2,Lookup,64,1,225856,666.36928,64
checkExpiryB2,Lookup,64,2,225856,666.522474,64
checkExpiryB2,Lookup,64,3,225856,664.619492,64
checkExpiryB2,Lookup,64,4,225856,668.618943,64
checkExpiryB2,Lookup,64,5,225856,668.149175,64
checkExpiryB2,Lookup,64,6,225856,667.287121,64
checkExpiryB2,Lookup,64,7,225856,669.825021,64
checkExpiryB2,Lookup,64,8,225856,669.199401,64
checkExpiryB2,Lookup,64,9,225856,670.474107,64
checkExpiryB2,Lookup,64,10,225856,666.915645,64
checkExpiryB2,Update,64,1,217376,705.731774,64
checkExpiryB2,Update,64,2,217376,695.551257,64
checkExpiryB2,Update,64,3,217376,697.716169,64
checkExpiryB2,Update,64,4,217376,695.683746,64
checkExpiryB2,Update,64,5,217376,704.26197,64
checkExpiryB2,Update,64,6,217376,692.291927,64
checkExpiryB2,Update,64,7,217376,688.425355,64
checkExpiryB2,Update,64,8,217376,689.023857,64
checkExpiryB2,Update,64,9,217376,695.279378,64
checkExpiryB2,Update,64,10,217376,698.128818,64
checkExpiryB2,UpdateWithArgument,64,1,217888,684.109267,64
checkExpiryB2,UpdateWithArgument,64,2,217888,687.213614,64
checkExpiryB2,UpdateWithArgument,64,3,217888,684.829362,64
checkExpiryB2,UpdateWithArgument,64,4,217888,677.942796,64
checkExpiryB2,UpdateWithArgument,64,5,217888,685.122632,64
checkExpiryB2,UpdateWithArgument,64,6,217888,690.22663,64
checkExpiryB2,UpdateWithArgument,64,7,217888,685.518248,64
checkExpiryB2,UpdateWithArgument,64,8,217888,686.868024,64
checkExpiryB2,UpdateWithArgument,64,9,217888,681.311041,64
checkExpiryB2,UpdateWithArgument,64,10,217888,686.577508,64
checkExpiryB2,Lookup,1024,1,13872,10832.136678,64
checkExpiryB2,Lookup,1024,2,13872,10809.147924,64
checkExpiryB2,Lookup,1024,3,13872,10785.589677,64
checkExpiryB2,Lookup,1024,4,13872,10786.38985,64
checkExpiryB2,Lookup,1024,5,13872,10825.562284,64
checkExpiryB2,Lookup,1024,6,13872,10698.493368,64
checkExpiryB2,Lookup,1024,7,13872,10743.92301,64
checkExpiryB2,Lookup,1024,8,13872,10663.49481,64
checkExpiryB2,Lookup,1024,9,13872,10658.391003,64
checkExpiryB2,Lookup,1024,10,13872,10659.393022,64
checkExpiryB2,Update,1024,1,13824,10882.327836,64
checkExpiryB2,Update,1024,2,13824,10962.181713,64
checkExpiryB2,Update,1024,3,13824,10811.378762,64
checkExpiryB2,Update,1024,4,13824,10806.495949,64
checkExpiryB2,Update,1024,5,13824,10826.265914,64
checkExpiryB2,Update,1024,6,13824,10825.202546,64
checkExpiryB2,Update,1024,7,13824,10837.08044,64
checkExpiryB2,Update,1024,8,13824,10835.069444,64
checkExpiryB2,Update,1024,9,13824,10822.627315,64
checkExpiryB2,Update,1024,10,13824,10826.150174,64
checkExpiryB2,UpdateWithArgument,1024,1,13360,11221.085329,64
checkExpiryB2,UpdateWithArgument,1024,2,13360,12141.362275,64
checkExpiryB2,UpdateWithArgument,1024,3,13360,11606.137725,64
checkExpiryB2,UpdateWithArgument,1024,4,13360,11274.902695,64
checkExpiryB2,UpdateWithArgument,1024,5,13360,11201.818862,64
checkExpiryB2,UpdateWithArgument,1024,6,13360,11351.257485,64
checkExpiryB2,UpdateWithArgument,1024,7,13360,11097.522455,64
checkExpiryB2,UpdateWithArgument,1024,8,13360,11383.64521,64
checkExpiryB2,UpdateWithArgument,1024,9,13360,10918.997006,64
checkExpiryB2,UpdateWithArgument,1024,10,13360,11062.919162,64
checkExpiryA2,Lookup,1,1,1438896,107.123065,64
checkExpiryA2,Lookup,1,2,1438896,101.90733,64
checkExpiryA2,Lookup,1,3,1438896,103.386381,64
checkExpiryA2,Lookup,1,4,1438896,101.473248,64
checkExpiryA2,Lookup,1,5,1438896,103.023255,64
checkExpiryA2,Lookup,1,6,1438896,107.208269,64
checkExpiryA2,Lookup,1,7,1438896,104.537889,64
checkExpiryA2,Lookup,1,8,1438896,106.717963,64
checkExpiryA2,Lookup,1,9,1438896,105.918253,64
checkExpiryA2,Lookup,1,10,1438896,112.227048,64
checkExpiryA2,Update,1,1,1091712,133.750568,64
checkExpiryA2,Update,1,2,1091712,133.116152,64
checkExpiryA2,Update,1,3,1091712,135.428575,64
checkExpiryA2,Update,1,4,1091712,145.231251,64
checkExpiryA2,Update,1,5,1091712,143.112194,64
checkExpiryA2,Update,1,6,1091712,136.880239,64
checkExpiryA2,Update,1,7,1091712,139.848238,64
checkExpiryA2,Update,1,8,1091712,139.271804,64
checkExpiryA2,Update,1,9,1091712,147.352965,64
checkExpiryA2,Update,1,10,1091712,169.866503,64
checkExpiryA2,UpdateWithArgument,1,1,885232,166.909409,232
checkExpiryA2,UpdateWithArgument,1,2,885232,169.642591,232
checkExpiryA2,UpdateWithArgument,1,3,885232,166.836886,232
checkExpiryA2,UpdateWithArgument,1,4,885232,166.775772,232
checkExpiryA2,UpdateWithArgument,1,5,885232,167.831879,232
checkExpiryA2,UpdateWithArgument,1,6,885232,173.288528,232
checkExpiryA2,UpdateWithArgument,1,7,885232,177.389148,232
checkExpiryA2,UpdateWithArgument,1,8,885232,175.56183,232
checkExpiryA2,UpdateWithArgument,1,9,885232,174.837387,232
checkExpiryA2,UpdateWithArgument,1,10,885232,178.168604,232
checkExpiryA2,Lookup,64,1,220000,673.3125,64
checkExpiryA2,Lookup,64,2,220000,668.5125,64
checkExpiryA2,Lookup,64,3,220000,668.5125,64
checkExpiryA2,Lookup,64,4,220000,666.689773,64
checkExpiryA2,Lookup,64,5,220000,669.321591,64
checkExpiryA2,Lookup,64,6,220000,679.614318,64
checkExpiryA2,Lookup,64,7,220000,673.603864,64
checkExpiryA2,Lookup,64,8,220000,682.176591,64
checkExpiryA2,Lookup,64,9,220000,679.930227,64
checkExpiryA2,Lookup,64,10,220000,677.307045,64
checkExpiryA2,Update,64,1,216336,708.18218,64
checkExpiryA2,Update,64,2,216336,705.445233,64
checkExpiryA2,Update,64,3,216336,714.462688,64
checkExpiryA2,Update,64,4,216336,706.206549,64
checkExpiryA2,Update,64,5,216336,710.853949,64
checkExpiryA2,Update,64,6,216336,704.970971,64
checkExpiryA2,Update,64,7,216336,705.002866,64
checkExpiryA2,Update,64,8,216336,772.817746,64
checkExpiryA2,Update,64,9,216336,729.364045,64
checkExpiryA2,Update,64,10,216336,705.563568,64
checkExpiryA2,UpdateWithArgument,64,1,212560,709.033449,232
checkExpiryA2,UpdateWithArgument,64,2,212560,706.875,232
checkExpiryA2,UpdateWithArgument,64,3,212560,736.429949,232
checkExpiryA2,UpdateWithArgument,64,4,212560,732.778274,232
checkExpiryA2,UpdateWithArgument,64,5,212560,815.246283,232
checkExpiryA2,UpdateWithArgument,64,6,212560,817.909061,232
checkExpiryA2,UpdateWithArgument,64,7,212560,744.391936,232
checkExpiryA2,UpdateWithArgument,64,8,212560,736.954977,232
checkExpiryA2,UpdateWithArgument,64,9,212560,733.547469,232
checkExpiryA2,UpdateWithArgument,64,10,212560,745.699332,232
checkExpiryA2,Lookup,1024,1,13888,10819.095622,64
checkExpiryA2,Lookup,1024,2,13888,10830.097926,64
checkExpiryA2,Lookup,1024,3,13888,10847.703053,64
checkExpiryA2,Lookup,1024,4,13888,10829.010657,64
checkExpiryA2,Lookup,1024,5,13888,10801.800115,64
checkExpiryA2,Lookup,1024,6,13888,10840.452189,64
checkExpiryA2,Lookup,1024,7,13888,10777.714574,64
checkExpiryA2,Lookup,1024,8,13888,10756.451613,64
checkExpiryA2,Lookup,1024,9,13888,10807.092454,64
checkExpiryA2,Lookup,1024,10,13888,10842.129896,64
checkExpiryA2,Update,1024,1,13856,10903.309036,64
checkExpiryA2,Update,1024,2,13856,10885.432304,64
checkExpiryA2,Update,1024,3,13856,10826.288251,64
checkExpiryA2,Update,1024,4,13856,10831.664983,64
checkExpiryA2,Update,1024,5,13856,10731.693851,64
checkExpiryA2,Update,1024,6,13856,10717.288539,64
checkExpiryA2,Update,1024,7,13856,10758.664117,64
checkExpiryA2,Update,1024,8,13856,10707.949625,64
checkExpiryA2,Update,1024,9,13856,10722.824047,64
checkExpiryA2,Update,1024,10,13856,10749.700491,64
checkExpiryA2,UpdateWithArgument,1024,1,13904,10785.86378,232
checkExpiryA2,UpdateWithArgument,1024,2,13904,10713.172468,232
checkExpiryA2,UpdateWithArgument,1024,3,13904,10722.946634,232
checkExpiryA2,UpdateWithArgument,1024,4,13904,10705.858026,232
checkExpiryA2,UpdateWithArgument,1024,5,13904,10765.028049,232
checkExpiryA2,UpdateWithArgument,1024,6,13904,10735.92851,232
checkExpiryA2,UpdateWithArgument,1024,7,13904,10722.996979,232
checkExpiryA2,UpdateWithArgument,1024,8,13904,10716.171605,232
checkExpiryA2,UpdateWithArgument,1024,9,13904,10775.046749,232
checkExpiryA2,UpdateWithArgument,1024,10,13904,10771.393124,232
```

</details>
