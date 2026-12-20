# Resource ownership and concurrency in Acolyte.NET 4.1

A release attempt added 88 bytes over cleanup alone in the synchronous scope.
Updating a live dictionary key with a factory argument used 168 bytes more than the other update overload.
These observations led to [issue 295](https://github.com/Vasar007/Acolyte.NET/issues/295) and [issue 296](https://github.com/Vasar007/Acolyte.NET/issues/296).

[PR 297](https://github.com/Vasar007/Acolyte.NET/pull/297) adds the benchmarks.
The [library under test](https://github.com/Vasar007/Acolyte.NET/tree/fa3ae5565f7617fa05f4e18a0d728c2157b6946b/Acolyte.NET/Libraries/Acolyte.CSharp) includes [scope transfers](https://github.com/Vasar007/Acolyte.NET/pull/284), [async cleanup](https://github.com/Vasar007/Acolyte.NET/pull/285),
[lazy reset guarantees](https://github.com/Vasar007/Acolyte.NET/pull/291), [expiry scans](https://github.com/Vasar007/Acolyte.NET/pull/292) and [atomic transitions](https://github.com/Vasar007/Acolyte.NET/pull/293).

![Allocated bytes, atomic pairs and lazy reads on fa3ae55](https://github.com/user-attachments/assets/b32aef85-bfd1-445a-bc56-50e0f184f3c3)

See [[Performance-Scope-Release]] for the [PR 300](https://github.com/Vasar007/Acolyte.NET/pull/300) comparison.
See [[Performance-Dictionary-Updates]] for the [PR 301](https://github.com/Vasar007/Acolyte.NET/pull/301) comparison.
[[Performance-Integrated-Checks]] repeats the measurements after [PR 302](https://github.com/Vasar007/Acolyte.NET/pull/302) and [PR 303](https://github.com/Vasar007/Acolyte.NET/pull/303).

## What the measurements mean

- Each scope operation creates the scope, captures existing objects and finishes cleanup.
  A release removes the middle object. A miss looks for an object outside the scope.
  Async callbacks complete inline. These times exclude I/O and object construction.
- Each dictionary operation visits live entries and targets an existing key. Setup gives both update paths the same stored object.
  The scan still reads each creation time. A lookup took about 11 microseconds with 1,024 entries.
  Skipping other keys would change cleanup behavior. These cases exclude expired entries and concurrent writers.
- Each atomic pair sets and clears a flag on one thread. The ranges overlap and all three paths allocate zero bytes.
  The [concurrency tests](https://github.com/Vasar007/Acolyte.NET/blob/fa3ae55/Acolyte.NET/Tests/Acolyte.CSharp.Tests/Threading/InterlockedTests.cs) check the winner under contention.
- A cached read of System.Lazy is close to the harness overhead. A cached read of ResetableLazy also takes a lock.
  The lock coordinates factory calls with reset in every mode. Keep that guarantee. Reset and read includes a new result object.

## Method

The [reproduction command](https://github.com/Vasar007/Acolyte.NET/blob/037790c95e18dffde8ba665d574ebc11e53b888d/Acolyte.Benchmarks/README.md#resource-ownership-and-concurrency) selects all 27 cases.
The host ran Windows 11 x64 on an AMD Ryzen 9 5900X with SDK 10.0.405, .NET 10.0.16 and BenchmarkDotNet 0.15.8.
The Release process ran without a debugger and with tiered compilation off.
The dry run checked setup. Each measured case ran in one fresh process with five warmups and ten measured iterations.
The target was 120 ms per iteration. One miss iteration took 96.7 ms, below the recommended 100 ms. We retained all samples.

The table gives warm medians, the minimum and maximum, and managed bytes per operation.
The figures describe this workload. They do not predict a change in application latency.

| Operation | Items | Median ns (range) | B/op |
| --- | ---: | ---: | ---: |
| Cleanup | 1 | 25.8 (24.4–31.1) | 152 |
| Release hit | 1 | 36.4 (34.2–45.6) | 240 |
| Release miss | 1 | 34.9 (33.9–45.3) | 240 |
| Async release | 1 | 71.8 (68.0–99.3) | 208 |
| Cleanup | 16 | 206.8 (203.5–212.4) | 392 |
| Release hit | 16 | 267.1 (263.5–329.5) | 480 |
| Release miss | 16 | 299.2 (269.2–319.1) | 480 |
| Async release | 16 | 460.4 (455.7–483.8) | 448 |
| Cleanup | 128 | 1,266.7 (1,253.7–1,306.5) | 2256 |
| Release hit | 128 | 1,735.2 (1,711.3–1,828.2) | 2344 |
| Release miss | 128 | 1,692.4 (1,563.4–2,346.9) | 2344 |
| Async release | 128 | 2,921.9 (2,890.7–3,021.3) | 2312 |
| Lookup | 1 | 101.2 (96.8–159.7) | 64 |
| Update | 1 | 140.1 (131.1–154.3) | 64 |
| Update with TArg | 1 | 153.6 (146.3–170.7) | 232 |
| Lookup | 64 | 692.9 (687.4–698.3) | 64 |
| Update | 64 | 715.1 (700.1–856.6) | 64 |
| Update with TArg | 64 | 779.7 (732.2–891.4) | 232 |
| Lookup | 1024 | 11,136.2 (11,011.0–11,401.1) | 64 |
| Update | 1024 | 11,741.4 (11,058.2–13,349.2) | 64 |
| Update with TArg | 1024 | 11,206.8 (10,970.4–13,947.6) | 232 |
| Interlocked | — | 2.30 (2.10–2.59) | 0 |
| TrySet | — | 2.37 (2.17–2.54) | 0 |
| Switch | — | 2.33 (2.15–2.81) | 0 |
| System.Lazy read | — | 0.84 (0.81–1.81) | 0 |
| ResetableLazy read | — | 7.07 (7.05–9.21) | 0 |
| Reset and read | — | 44.6 (43.9–45.9) | 96 |

<details>
<summary>All 270 measured iterations as CSV</summary>

```csv
run,method,count,iteration,operations,ns_per_op,allocated_B_per_op
base1,Cleanup,1,1,4928576,25.208955,152
base1,Cleanup,1,2,4928576,24.361956,152
base1,Cleanup,1,3,4928576,25.427558,152
base1,Cleanup,1,4,4928576,24.559518,152
base1,Cleanup,1,5,4928576,26.223609,152
base1,Cleanup,1,6,4928576,26.296267,152
base1,Cleanup,1,7,4928576,25.46903,152
base1,Cleanup,1,8,4928576,31.137239,152
base1,Cleanup,1,9,4928576,29.330754,152
base1,Cleanup,1,10,4928576,28.790314,152
base1,Release,1,1,3324240,37.03081,240
base1,Release,1,2,3324240,36.512135,240
base1,Release,1,3,3324240,38.738057,240
base1,Release,1,4,3324240,35.960761,240
base1,Release,1,5,3324240,36.384798,240
base1,Release,1,6,3324240,34.16784,240
base1,Release,1,7,3324240,35.390044,240
base1,Release,1,8,3324240,36.047457,240
base1,Release,1,9,3324240,37.451778,240
base1,Release,1,10,3324240,45.643425,240
base1,Miss,1,1,3290848,34.138374,240
base1,Miss,1,2,3290848,33.899803,240
base1,Miss,1,3,3290848,34.083039,240
base1,Miss,1,4,3290848,35.798979,240
base1,Miss,1,5,3290848,35.196278,240
base1,Miss,1,6,3290848,35.071872,240
base1,Miss,1,7,3290848,34.030195,240
base1,Miss,1,8,3290848,34.800361,240
base1,Miss,1,9,3290848,45.253473,240
base1,Miss,1,10,3290848,41.172974,240
base1,ReleaseAsync,1,1,1740032,70.775336,208
base1,ReleaseAsync,1,2,1740032,71.334119,208
base1,ReleaseAsync,1,3,1740032,76.979303,208
base1,ReleaseAsync,1,4,1740032,68.341531,208
base1,ReleaseAsync,1,5,1740032,68.566871,208
base1,ReleaseAsync,1,6,1740032,68.040099,208
base1,ReleaseAsync,1,7,1740032,72.319618,208
base1,ReleaseAsync,1,8,1740032,99.326938,208
base1,ReleaseAsync,1,9,1740032,85.129785,208
base1,ReleaseAsync,1,10,1740032,84.32503,208
base1,Cleanup,16,1,570848,210.80743,392
base1,Cleanup,16,2,570848,205.80715,392
base1,Cleanup,16,3,570848,211.298629,392
base1,Cleanup,16,4,570848,205.766859,392
base1,Cleanup,16,5,570848,207.154269,392
base1,Cleanup,16,6,570848,203.456086,392
base1,Cleanup,16,7,570848,206.414492,392
base1,Cleanup,16,8,570848,203.934848,392
base1,Cleanup,16,9,570848,207.362731,392
base1,Cleanup,16,10,570848,212.444118,392
base1,Release,16,1,437232,266.241721,480
base1,Release,16,2,437232,265.475994,480
base1,Release,16,3,437232,268.01698,480
base1,Release,16,4,437232,264.437187,480
base1,Release,16,5,437232,270.689474,480
base1,Release,16,6,437232,263.505645,480
base1,Release,16,7,437232,263.459445,480
base1,Release,16,8,437232,278.01236,480
base1,Release,16,9,437232,329.545642,480
base1,Release,16,10,437232,304.724723,480
base1,Miss,16,1,357456,305.267781,480
base1,Miss,16,2,357456,316.27501,480
base1,Miss,16,3,357456,296.836254,480
base1,Miss,16,4,357456,282.50442,480
base1,Miss,16,5,357456,319.064165,480
base1,Miss,16,6,357456,306.093897,480
base1,Miss,16,7,357456,301.027539,480
base1,Miss,16,8,357456,269.231178,480
base1,Miss,16,9,357456,277.718377,480
base1,Miss,16,10,357456,297.309319,480
base1,ReleaseAsync,16,1,262176,459.75547,448
base1,ReleaseAsync,16,2,262176,461.823165,448
base1,ReleaseAsync,16,3,262176,483.807633,448
base1,ReleaseAsync,16,4,262176,462.703489,448
base1,ReleaseAsync,16,5,262176,455.712003,448
base1,ReleaseAsync,16,6,262176,458.379676,448
base1,ReleaseAsync,16,7,262176,460.638846,448
base1,ReleaseAsync,16,8,262176,460.246361,448
base1,ReleaseAsync,16,9,262176,457.024861,448
base1,ReleaseAsync,16,10,262176,474.357493,448
base1,Cleanup,128,1,93216,1266.626438,2256
base1,Cleanup,128,2,93216,1301.491697,2256
base1,Cleanup,128,3,93216,1306.516585,2256
base1,Cleanup,128,4,93216,1257.900468,2256
base1,Cleanup,128,5,93216,1256.247318,2256
base1,Cleanup,128,6,93216,1271.763968,2256
base1,Cleanup,128,7,93216,1260.187629,2256
base1,Cleanup,128,8,93216,1291.214491,2256
base1,Cleanup,128,9,93216,1266.677931,2256
base1,Cleanup,128,10,93216,1253.698399,2256
base1,Release,128,1,69312,1788.858351,2344
base1,Release,128,2,69312,1780.731331,2344
base1,Release,128,3,69312,1729.441511,2344
base1,Release,128,4,69312,1711.275825,2344
base1,Release,128,5,69312,1711.717307,2344
base1,Release,128,6,69312,1718.538637,2344
base1,Release,128,7,69312,1736.740391,2344
base1,Release,128,8,69312,1733.587979,2344
base1,Release,128,9,69312,1742.903826,2344
base1,Release,128,10,69312,1828.210844,2344
base1,Miss,128,1,81408,2346.938262,2344
base1,Miss,128,2,81408,1965.351685,2344
base1,Miss,128,3,81408,1732.209979,2344
base1,Miss,128,4,81408,1598.084341,2344
base1,Miss,128,5,81408,1727.489313,2344
base1,Miss,128,6,81408,1566.997715,2344
base1,Miss,128,7,81408,1657.222263,2344
base1,Miss,128,8,81408,1576.527491,2344
base1,Miss,128,9,81408,1563.354339,2344
base1,Miss,128,10,81408,1831.841465,2344
base1,ReleaseAsync,128,1,40352,2933.078906,2312
base1,ReleaseAsync,128,2,40352,2910.651269,2312
base1,ReleaseAsync,128,3,40352,2908.448156,2312
base1,ReleaseAsync,128,4,40352,2892.662074,2312
base1,ReleaseAsync,128,5,40352,2890.699346,2312
base1,ReleaseAsync,128,6,40352,2958.482851,2312
base1,ReleaseAsync,128,7,40352,3021.314929,2312
base1,ReleaseAsync,128,8,40352,2946.089413,2312
base1,ReleaseAsync,128,9,40352,2894.406721,2312
base1,ReleaseAsync,128,10,40352,2933.078906,2312
base1,Lookup,1,1,1217776,98.62951,64
base1,Lookup,1,2,1217776,96.824416,64
base1,Lookup,1,3,1217776,98.506581,64
base1,Lookup,1,4,1217776,102.251112,64
base1,Lookup,1,5,1217776,97.153376,64
base1,Lookup,1,6,1217776,101.099586,64
base1,Lookup,1,7,1217776,101.737306,64
base1,Lookup,1,8,1217776,101.258483,64
base1,Lookup,1,9,1217776,149.547413,64
base1,Lookup,1,10,1217776,159.680146,64
base1,Update,1,1,910144,151.877121,64
base1,Update,1,2,910144,140.271265,64
base1,Update,1,3,910144,140.014053,64
base1,Update,1,4,910144,135.087689,64
base1,Update,1,5,910144,131.07283,64
base1,Update,1,6,910144,132.788603,64
base1,Update,1,7,910144,135.029017,64
base1,Update,1,8,910144,145.315521,64
base1,Update,1,9,910144,154.306406,64
base1,Update,1,10,910144,144.773849,64
base1,UpdateWithArgument,1,1,789392,163.532503,232
base1,UpdateWithArgument,1,2,789392,170.723734,232
base1,UpdateWithArgument,1,3,789392,155.131354,232
base1,UpdateWithArgument,1,4,789392,154.620708,232
base1,UpdateWithArgument,1,5,789392,152.559121,232
base1,UpdateWithArgument,1,6,789392,152.464492,232
base1,UpdateWithArgument,1,7,789392,154.961983,232
base1,UpdateWithArgument,1,8,789392,148.093279,232
base1,UpdateWithArgument,1,9,789392,146.261997,232
base1,UpdateWithArgument,1,10,789392,147.909974,232
base1,Lookup,64,1,172208,697.014657,64
base1,Lookup,64,2,172208,692.981743,64
base1,Lookup,64,3,172208,687.353665,64
base1,Lookup,64,4,172208,695.072238,64
base1,Lookup,64,5,172208,691.804678,64
base1,Lookup,64,6,172208,692.625778,64
base1,Lookup,64,7,172208,691.319219,64
base1,Lookup,64,8,172208,692.776178,64
base1,Lookup,64,9,172208,698.275341,64
base1,Lookup,64,10,172208,694.54555,64
base1,Update,64,1,165968,729.517738,64
base1,Update,64,2,165968,715.924154,64
base1,Update,64,3,165968,714.25335,64
base1,Update,64,4,165968,704.332763,64
base1,Update,64,5,165968,702.608937,64
base1,Update,64,6,165968,700.082546,64
base1,Update,64,7,165968,856.627784,64
base1,Update,64,8,165968,740.730743,64
base1,Update,64,9,165968,717.652801,64
base1,Update,64,10,165968,713.807481,64
base1,UpdateWithArgument,64,1,166496,772.378015,232
base1,UpdateWithArgument,64,2,166496,736.952539,232
base1,UpdateWithArgument,64,3,166496,732.23651,232
base1,UpdateWithArgument,64,4,166496,738.087101,232
base1,UpdateWithArgument,64,5,166496,744.916695,232
base1,UpdateWithArgument,64,6,166496,858.874988,232
base1,UpdateWithArgument,64,7,166496,891.388682,232
base1,UpdateWithArgument,64,8,166496,840.500973,232
base1,UpdateWithArgument,64,9,166496,786.949536,232
base1,UpdateWithArgument,64,10,166496,825.021922,232
base1,Lookup,1024,1,11008,11371.716025,64
base1,Lookup,1024,2,11008,11159.906432,64
base1,Lookup,1024,3,11008,11048.369368,64
base1,Lookup,1024,4,11008,11075.794876,64
base1,Lookup,1024,5,11008,11010.951126,64
base1,Lookup,1024,6,11008,11112.577217,64
base1,Lookup,1024,7,11008,11194.908249,64
base1,Lookup,1024,8,11008,11313.422057,64
base1,Lookup,1024,9,11008,11095.053597,64
base1,Lookup,1024,10,11008,11401.130996,64
base1,Update,1024,1,10800,11239.671296,64
base1,Update,1024,2,10800,11533.921296,64
base1,Update,1024,3,10800,11058.208333,64
base1,Update,1024,4,10800,11451.550926,64
base1,Update,1024,5,10800,11674.467593,64
base1,Update,1024,6,10800,12314.939815,64
base1,Update,1024,7,10800,11808.24537,64
base1,Update,1024,8,10800,12139.00463,64
base1,Update,1024,9,10800,13349.162037,64
base1,Update,1024,10,10800,12307.680556,64
base1,UpdateWithArgument,1024,1,10752,11610.974702,232
base1,UpdateWithArgument,1024,2,10752,11277.725074,232
base1,UpdateWithArgument,1024,3,10752,11193.731399,232
base1,UpdateWithArgument,1024,4,10752,11065.876116,232
base1,UpdateWithArgument,1024,5,10752,11219.921875,232
base1,UpdateWithArgument,1024,6,10752,10985.239955,232
base1,UpdateWithArgument,1024,7,10752,10970.442708,232
base1,UpdateWithArgument,1024,8,10752,11146.55878,232
base1,UpdateWithArgument,1024,9,10752,11705.654762,232
base1,UpdateWithArgument,1024,10,10752,13947.609747,232
base1,DirectPair,-,1,35872944,2.099959,0
base1,DirectPair,-,2,35872944,2.150208,0
base1,DirectPair,-,3,35872944,2.400135,0
base1,DirectPair,-,4,35872944,2.591357,0
base1,DirectPair,-,5,35872944,2.305612,0
base1,DirectPair,-,6,35872944,2.31327,0
base1,DirectPair,-,7,35872944,2.325758,0
base1,DirectPair,-,8,35872944,2.269136,0
base1,DirectPair,-,9,35872944,2.29415,0
base1,DirectPair,-,10,35872944,2.288845,0
base1,FlagPair,-,1,34826528,2.37498,0
base1,FlagPair,-,2,34826528,2.168537,0
base1,FlagPair,-,3,34826528,2.339475,0
base1,FlagPair,-,4,34826528,2.541287,0
base1,FlagPair,-,5,34826528,2.493039,0
base1,FlagPair,-,6,34826528,2.36081,0
base1,FlagPair,-,7,34826528,2.364967,0
base1,FlagPair,-,8,34826528,2.369108,0
base1,FlagPair,-,9,34826528,2.393041,0
base1,FlagPair,-,10,34826528,2.34972,0
base1,SwitchPair,-,1,35161888,2.149748,0
base1,SwitchPair,-,2,35161888,2.173626,0
base1,SwitchPair,-,3,35161888,2.18521,0
base1,SwitchPair,-,4,35161888,2.164523,0
base1,SwitchPair,-,5,35161888,2.26756,0
base1,SwitchPair,-,6,35161888,2.390142,0
base1,SwitchPair,-,7,35161888,2.447329,0
base1,SwitchPair,-,8,35161888,2.754198,0
base1,SwitchPair,-,9,35161888,2.805791,0
base1,SwitchPair,-,10,35161888,2.571793,0
base1,ReadLazy,-,1,40917936,0.828974,0
base1,ReadLazy,-,2,40917936,0.806382,0
base1,ReadLazy,-,3,40917936,0.86791,0
base1,ReadLazy,-,4,40917936,0.831709,0
base1,ReadLazy,-,5,40917936,0.822928,0
base1,ReadLazy,-,6,40917936,1.152827,0
base1,ReadLazy,-,7,40917936,0.851849,0
base1,ReadLazy,-,8,40917936,1.156104,0
base1,ReadLazy,-,9,40917936,1.806944,0
base1,ReadLazy,-,10,40917936,0.831513,0
base1,Read,-,1,12611440,7.052898,0
base1,Read,-,2,12611440,7.051598,0
base1,Read,-,3,12611440,7.075608,0
base1,Read,-,4,12611440,7.102321,0
base1,Read,-,5,12611440,7.588412,0
base1,Read,-,6,12611440,7.046293,0
base1,Read,-,7,12611440,7.068059,0
base1,Read,-,8,12611440,7.050876,0
base1,Read,-,9,12611440,9.205618,0
base1,Read,-,10,12611440,7.94397,0
base1,ResetAndRead,-,1,2556688,45.451166,96
base1,ResetAndRead,-,2,2556688,45.875738,96
base1,ResetAndRead,-,3,2556688,44.772123,96
base1,ResetAndRead,-,4,2556688,44.739542,96
base1,ResetAndRead,-,5,2556688,45.073763,96
base1,ResetAndRead,-,6,2556688,44.515307,96
base1,ResetAndRead,-,7,2556688,44.466963,96
base1,ResetAndRead,-,8,2556688,43.900683,96
base1,ResetAndRead,-,9,2556688,44.30918,96
base1,ResetAndRead,-,10,2556688,44.359597,96
```

</details>

[[Performance-Optimization-and-Bug-Hunting-Run-Report]]
