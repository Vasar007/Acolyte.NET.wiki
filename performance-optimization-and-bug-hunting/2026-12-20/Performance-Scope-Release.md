# Releasing a resource without a predicate allocation

[PR 300](https://github.com/Vasar007/Acolyte.NET/pull/300) changes the two scope types from [PR 284](https://github.com/Vasar007/Acolyte.NET/pull/284) and [PR 285](https://github.com/Vasar007/Acolyte.NET/pull/285).
A single pass removes every registration of the target instance. The other resources keep their order.
See [[Performance-Integrated-Checks]] for the results after the [cleanup fix in PR 302](https://github.com/Vasar007/Acolyte.NET/pull/302).
See [[Performance-Unified-Scope]] for the later [move to a single scope](https://github.com/Vasar007/Acolyte.NET/pull/311).

![Full scope timing and allocations for one, 16 and 128 items](https://github.com/user-attachments/assets/46211b0b-6006-4436-b154-5a2b706241a4)

Each release attempt saved **88 bytes** at all three sizes. With 16 resources, the full synchronous hit fell from 294.7 to 242.9 ns. The async case fell from 483.8 to 415.1 ns with callbacks that complete inline.

Cleanup without a release took 2.1 ns longer for one resource (+9.1%). The control calls no changed method. The earlier series showed the opposite direction. We cannot attribute that difference to the change. The async timing at 128 resources is also inconclusive.

## Workload and results

We compared [0f64c1c](https://github.com/Vasar007/Acolyte.NET/commit/0f64c1c4d3f5be47e363a2eb980a89297a9826b4) and [67faf05](https://github.com/Vasar007/Acolyte.NET/commit/67faf05b295e6d3e309bbd517a6a7be6083889c3).
Each call creates one scope, registers existing objects, optionally releases one and completes cleanup.
A hit targets the middle item. A miss targets an object outside the scope. The async case uses completed callbacks.
These measurements exclude I/O and creation of the resources. The duplicate tests check order separately.

| Operation | Items | Before ns (run medians) | After ns (run medians) | Change | B/op before → after |
| --- | ---: | ---: | ---: | ---: | ---: |
| Cleanup | 1 | 22.8 (22.7 / 22.8) | 24.9 (24.2 / 25.5) | +9.1% | 152 → 152 |
| Release hit | 1 | 34.6 (34.9 / 34.4) | 28.4 (29.9 / 26.9) | -17.9% | 240 → 152 |
| Release miss | 1 | 34.3 (34.4 / 34.2) | 26.5 (28.1 / 24.8) | -22.8% | 240 → 152 |
| Async release | 1 | 74.3 (70.2 / 78.5) | 62.7 (62.0 / 63.4) | -15.7% | 208 → 120 |
| Cleanup | 16 | 210.4 (206.7 / 214.1) | 211.1 (210.1 / 212.0) | +0.3% · unclear | 392 → 392 |
| Release hit | 16 | 294.7 (294.3 / 295.0) | 242.9 (247.6 / 238.2) | -17.6% | 480 → 392 |
| Release miss | 16 | 276.8 (257.8 / 295.7) | 226.7 (232.0 / 221.4) | -18.1% | 480 → 392 |
| Async release | 16 | 483.8 (474.0 / 493.6) | 415.1 (414.8 / 415.5) | -14.2% | 448 → 360 |
| Cleanup | 128 | 1,271.2 (1,285.7 / 1,256.7) | 1,299.5 (1,280.5 / 1,318.5) | +2.2% · unclear | 2256 → 2256 |
| Release hit | 128 | 2,018.4 (2,061.8 / 1,975.0) | 1,458.8 (1,389.2 / 1,528.4) | -27.7% | 2344 → 2256 |
| Release miss | 128 | 1,629.5 (1,663.9 / 1,595.0) | 1,421.9 (1,419.9 / 1,424.0) | -12.7% | 2344 → 2256 |
| Async release | 128 | 2,877.9 (2,885.2 / 2,870.7) | 2,797.2 (2,727.3 / 2,867.0) | -2.8% · unclear | 2312 → 2224 |

## Reproduction

BenchmarkDotNet 0.15.8 on Windows 11 x64, Ryzen 9 5900X, SDK 10.0.405, .NET 10.0.16. We ran A, B, B, A in fresh processes. Each result is the mean of two process medians. Parentheses and whiskers show the two medians. A timing is unclear if the ranges overlap or the difference is no larger than the spread within either version. This is a noise check, not a significance test.

```shell
dotnet run -c Release --project Acolyte.Benchmarks -- --filter "*ScopeBenchmarks*" --launchCount 1 --warmupCount 5 --iterationCount 10 --iterationTime 150 --outliers DontRemove --exporters JSON --allStats --envVars DOTNET_TieredCompilation:0 --artifacts BenchmarkDotNet.Artifacts/run-01
```

Change the output folder for each run. [PR 297](https://github.com/Vasar007/Acolyte.NET/pull/297) adds the workloads.

The four runs used the same benchmark source, Git blob `d772d443cbd57557f1740845805d3a3550e71616`.
The [baseline study](https://github.com/Vasar007/Acolyte.NET/wiki/Performance-Lifetime-Baseline) covers the other helpers.

<details>
<summary>Exploratory measurements</summary>

![Initial scope measurements before the clean revision check](https://github.com/user-attachments/assets/37012357-a3d5-4b75-b3f3-d972bba0e0b8)

The first two ABBA cycles used four processes per version and a 120 ms target.
The label test-295 identifies the working tree. Use the clean revision comparison above for the decision.
The 88 byte difference was the same in all three cycles.
</details>

<details>
<summary>All 480 measured iterations as CSV</summary>

```csv
run,method,count,iteration,operations,ns_per_op,allocated_B_per_op
checkScopeA1,Cleanup,1,1,6401472,22.784822,152
checkScopeA1,Cleanup,1,2,6401472,22.683298,152
checkScopeA1,Cleanup,1,3,6401472,22.31732,152
checkScopeA1,Cleanup,1,4,6401472,22.411064,152
checkScopeA1,Cleanup,1,5,6401472,22.344845,152
checkScopeA1,Cleanup,1,6,6401472,22.245993,152
checkScopeA1,Cleanup,1,7,6401472,22.787837,152
checkScopeA1,Cleanup,1,8,6401472,22.797647,152
checkScopeA1,Cleanup,1,9,6401472,22.948003,152
checkScopeA1,Cleanup,1,10,6401472,23.397134,152
checkScopeA1,Release,1,1,4244448,33.989862,240
checkScopeA1,Release,1,2,4244448,35.098086,240
checkScopeA1,Release,1,3,4244448,35.066892,240
checkScopeA1,Release,1,4,4244448,34.797081,240
checkScopeA1,Release,1,5,4244448,34.662458,240
checkScopeA1,Release,1,6,4244448,34.802712,240
checkScopeA1,Release,1,7,4244448,35.624632,240
checkScopeA1,Release,1,8,4244448,33.756639,240
checkScopeA1,Release,1,9,4244448,34.974937,240
checkScopeA1,Release,1,10,4244448,40.689649,240
checkScopeA1,Miss,1,1,4333808,33.787261,240
checkScopeA1,Miss,1,2,4333808,34.089997,240
checkScopeA1,Miss,1,3,4333808,34.54807,240
checkScopeA1,Miss,1,4,4333808,33.882465,240
checkScopeA1,Miss,1,5,4333808,34.233635,240
checkScopeA1,Miss,1,6,4333808,33.231168,240
checkScopeA1,Miss,1,7,4333808,34.600979,240
checkScopeA1,Miss,1,8,4333808,35.357681,240
checkScopeA1,Miss,1,9,4333808,35.754099,240
checkScopeA1,Miss,1,10,4333808,40.51527,240
checkScopeA1,ReleaseAsync,1,1,2140848,69.812429,208
checkScopeA1,ReleaseAsync,1,2,2140848,70.061676,208
checkScopeA1,ReleaseAsync,1,3,2140848,68.895923,208
checkScopeA1,ReleaseAsync,1,4,2140848,69.335376,208
checkScopeA1,ReleaseAsync,1,5,2140848,68.948099,208
checkScopeA1,ReleaseAsync,1,6,2140848,70.363426,208
checkScopeA1,ReleaseAsync,1,7,2140848,71.982971,208
checkScopeA1,ReleaseAsync,1,8,2140848,74.163042,208
checkScopeA1,ReleaseAsync,1,9,2140848,90.165159,208
checkScopeA1,ReleaseAsync,1,10,2140848,75.984423,208
checkScopeA1,Cleanup,16,1,746720,203.698441,392
checkScopeA1,Cleanup,16,2,746720,203.365385,392
checkScopeA1,Cleanup,16,3,746720,203.519124,392
checkScopeA1,Cleanup,16,4,746720,205.027453,392
checkScopeA1,Cleanup,16,5,746720,204.121625,392
checkScopeA1,Cleanup,16,6,746720,213.803969,392
checkScopeA1,Cleanup,16,7,746720,220.462556,392
checkScopeA1,Cleanup,16,8,746720,240.968368,392
checkScopeA1,Cleanup,16,9,746720,209.128187,392
checkScopeA1,Cleanup,16,10,746720,208.276596,392
checkScopeA1,Release,16,1,532768,291.885023,480
checkScopeA1,Release,16,2,532768,290.990262,480
checkScopeA1,Release,16,3,532768,290.02793,480
checkScopeA1,Release,16,4,532768,288.088999,480
checkScopeA1,Release,16,5,532768,287.258431,480
checkScopeA1,Release,16,6,532768,325.399799,480
checkScopeA1,Release,16,7,532768,339.708466,480
checkScopeA1,Release,16,8,532768,357.47849,480
checkScopeA1,Release,16,9,532768,325.632545,480
checkScopeA1,Release,16,10,532768,296.812496,480
checkScopeA1,Miss,16,1,602496,243.989836,480
checkScopeA1,Miss,16,2,602496,248.216752,480
checkScopeA1,Miss,16,3,602496,253.452637,480
checkScopeA1,Miss,16,4,602496,249.445142,480
checkScopeA1,Miss,16,5,602496,263.546148,480
checkScopeA1,Miss,16,6,602496,280.459787,480
checkScopeA1,Miss,16,7,602496,270.660718,480
checkScopeA1,Miss,16,8,602496,254.70443,480
checkScopeA1,Miss,16,9,602496,265.497032,480
checkScopeA1,Miss,16,10,602496,260.958579,480
checkScopeA1,ReleaseAsync,16,1,316592,461.940289,448
checkScopeA1,ReleaseAsync,16,2,316592,469.853313,448
checkScopeA1,ReleaseAsync,16,3,316592,466.019988,448
checkScopeA1,ReleaseAsync,16,4,316592,466.328903,448
checkScopeA1,ReleaseAsync,16,5,316592,479.201938,448
checkScopeA1,ReleaseAsync,16,6,316592,463.980454,448
checkScopeA1,ReleaseAsync,16,7,316592,478.077147,448
checkScopeA1,ReleaseAsync,16,8,316592,487.99717,448
checkScopeA1,ReleaseAsync,16,9,316592,487.906833,448
checkScopeA1,ReleaseAsync,16,10,316592,493.699778,448
checkScopeA1,Cleanup,128,1,120384,1262.923644,2256
checkScopeA1,Cleanup,128,2,120384,1265.110812,2256
checkScopeA1,Cleanup,128,3,120384,1266.813696,2256
checkScopeA1,Cleanup,128,4,120384,1257.331539,2256
checkScopeA1,Cleanup,128,5,120384,1445.886497,2256
checkScopeA1,Cleanup,128,6,120384,1289.757775,2256
checkScopeA1,Cleanup,128,7,120384,1281.553196,2256
checkScopeA1,Cleanup,128,8,120384,1294.91876,2256
checkScopeA1,Cleanup,128,9,120384,1296.447202,2256
checkScopeA1,Cleanup,128,10,120384,1335.071936,2256
checkScopeA1,Release,128,1,80992,1904.115839,2344
checkScopeA1,Release,128,2,80992,1888.238962,2344
checkScopeA1,Release,128,3,80992,1908.918782,2344
checkScopeA1,Release,128,4,80992,1935.255951,2344
checkScopeA1,Release,128,5,80992,2070.426091,2344
checkScopeA1,Release,128,6,80992,2053.114505,2344
checkScopeA1,Release,128,7,80992,2086.767212,2344
checkScopeA1,Release,128,8,80992,2097.831267,2344
checkScopeA1,Release,128,9,80992,2092.003531,2344
checkScopeA1,Release,128,10,80992,2136.922782,2344
checkScopeA1,Miss,128,1,96208,1798.728796,2344
checkScopeA1,Miss,128,2,96208,1658.051306,2344
checkScopeA1,Miss,128,3,96208,1690.319932,2344
checkScopeA1,Miss,128,4,96208,1669.668843,2344
checkScopeA1,Miss,128,5,96208,1604.548478,2344
checkScopeA1,Miss,128,6,96208,1555.597248,2344
checkScopeA1,Miss,128,7,96208,1594.915184,2344
checkScopeA1,Miss,128,8,96208,1741.233577,2344
checkScopeA1,Miss,128,9,96208,1708.262307,2344
checkScopeA1,Miss,128,10,96208,1653.984076,2344
checkScopeA1,ReleaseAsync,128,1,53232,2864.087391,2312
checkScopeA1,ReleaseAsync,128,2,53232,2836.128644,2312
checkScopeA1,ReleaseAsync,128,3,53232,2830.8818,2312
checkScopeA1,ReleaseAsync,128,4,53232,2889.316576,2312
checkScopeA1,ReleaseAsync,128,5,53232,2845.904719,2312
checkScopeA1,ReleaseAsync,128,6,53232,2881.0396,2312
checkScopeA1,ReleaseAsync,128,7,53232,2906.152314,2312
checkScopeA1,ReleaseAsync,128,8,53232,3380.267508,2312
checkScopeA1,ReleaseAsync,128,9,53232,3092.549594,2312
checkScopeA1,ReleaseAsync,128,10,53232,3156.13165,2312
checkScopeB1,Cleanup,1,1,6128048,22.574937,152
checkScopeB1,Cleanup,1,2,6128048,23.655624,152
checkScopeB1,Cleanup,1,3,6128048,23.820913,152
checkScopeB1,Cleanup,1,4,6128048,25.591934,152
checkScopeB1,Cleanup,1,5,6128048,27.057099,152
checkScopeB1,Cleanup,1,6,6128048,23.872218,152
checkScopeB1,Cleanup,1,7,6128048,27.551416,152
checkScopeB1,Cleanup,1,8,6128048,25.1109,152
checkScopeB1,Cleanup,1,9,6128048,23.946973,152
checkScopeB1,Cleanup,1,10,6128048,24.54142,152
checkScopeB1,Release,1,1,5174800,29.412306,152
checkScopeB1,Release,1,2,5174800,29.946626,152
checkScopeB1,Release,1,3,5174800,29.915011,152
checkScopeB1,Release,1,4,5174800,30.114574,152
checkScopeB1,Release,1,5,5174800,30.024793,152
checkScopeB1,Release,1,6,5174800,35.549471,152
checkScopeB1,Release,1,7,5174800,28.969835,152
checkScopeB1,Release,1,8,5174800,30.061954,152
checkScopeB1,Release,1,9,5174800,28.728627,152
checkScopeB1,Release,1,10,5174800,29.162113,152
checkScopeB1,Miss,1,1,5336192,28.449239,152
checkScopeB1,Miss,1,2,5336192,30.919727,152
checkScopeB1,Miss,1,3,5336192,27.587013,152
checkScopeB1,Miss,1,4,5336192,28.940038,152
checkScopeB1,Miss,1,5,5336192,28.536904,152
checkScopeB1,Miss,1,6,5336192,26.059951,152
checkScopeB1,Miss,1,7,5336192,28.653579,152
checkScopeB1,Miss,1,8,5336192,27.846412,152
checkScopeB1,Miss,1,9,5336192,26.904598,152
checkScopeB1,Miss,1,10,5336192,26.795531,152
checkScopeB1,ReleaseAsync,1,1,2334288,61.396152,120
checkScopeB1,ReleaseAsync,1,2,2334288,61.939486,120
checkScopeB1,ReleaseAsync,1,3,2334288,62.226769,120
checkScopeB1,ReleaseAsync,1,4,2334288,62.036775,120
checkScopeB1,ReleaseAsync,1,5,2334288,61.685405,120
checkScopeB1,ReleaseAsync,1,6,2334288,61.36278,120
checkScopeB1,ReleaseAsync,1,7,2334288,61.386855,120
checkScopeB1,ReleaseAsync,1,8,2334288,63.43536,120
checkScopeB1,ReleaseAsync,1,9,2334288,63.460121,120
checkScopeB1,ReleaseAsync,1,10,2334288,64.121479,120
checkScopeB1,Cleanup,16,1,736016,200.104617,392
checkScopeB1,Cleanup,16,2,736016,206.852161,392
checkScopeB1,Cleanup,16,3,736016,208.578346,392
checkScopeB1,Cleanup,16,4,736016,207.137209,392
checkScopeB1,Cleanup,16,5,736016,212.090906,392
checkScopeB1,Cleanup,16,6,736016,221.704148,392
checkScopeB1,Cleanup,16,7,736016,211.554776,392
checkScopeB1,Cleanup,16,8,736016,206.611269,392
checkScopeB1,Cleanup,16,9,736016,211.611704,392
checkScopeB1,Cleanup,16,10,736016,217.073949,392
checkScopeB1,Release,16,1,640992,235.850681,392
checkScopeB1,Release,16,2,640992,237.14789,392
checkScopeB1,Release,16,3,640992,237.564587,392
checkScopeB1,Release,16,4,640992,235.635858,392
checkScopeB1,Release,16,5,640992,251.706886,392
checkScopeB1,Release,16,6,640992,247.288422,392
checkScopeB1,Release,16,7,640992,257.96063,392
checkScopeB1,Release,16,8,640992,262.031351,392
checkScopeB1,Release,16,9,640992,247.905122,392
checkScopeB1,Release,16,10,640992,258.054703,392
checkScopeB1,Miss,16,1,636640,226.677793,392
checkScopeB1,Miss,16,2,636640,228.98679,392
checkScopeB1,Miss,16,3,636640,235.327265,392
checkScopeB1,Miss,16,4,636640,223.593946,392
checkScopeB1,Miss,16,5,636640,222.8125,392
checkScopeB1,Miss,16,6,636640,234.555557,392
checkScopeB1,Miss,16,7,636640,231.38422,392
checkScopeB1,Miss,16,8,636640,233.987104,392
checkScopeB1,Miss,16,9,636640,232.670976,392
checkScopeB1,Miss,16,10,636640,233.305243,392
checkScopeB1,ReleaseAsync,16,1,362160,412.078639,360
checkScopeB1,ReleaseAsync,16,2,362160,417.261984,360
checkScopeB1,ReleaseAsync,16,3,362160,412.370223,360
checkScopeB1,ReleaseAsync,16,4,362160,419.586371,360
checkScopeB1,ReleaseAsync,16,5,362160,410.393472,360
checkScopeB1,ReleaseAsync,16,6,362160,405.636183,360
checkScopeB1,ReleaseAsync,16,7,362160,407.868622,360
checkScopeB1,ReleaseAsync,16,8,362160,453.949359,360
checkScopeB1,ReleaseAsync,16,9,362160,585.914513,360
checkScopeB1,ReleaseAsync,16,10,362160,459.089629,360
checkScopeB1,Cleanup,128,1,119232,1278.142613,2256
checkScopeB1,Cleanup,128,2,119232,1264.78546,2256
checkScopeB1,Cleanup,128,3,119232,1261.280529,2256
checkScopeB1,Cleanup,128,4,119232,1282.272377,2256
checkScopeB1,Cleanup,128,5,119232,1278.705381,2256
checkScopeB1,Cleanup,128,6,119232,1275.48393,2256
checkScopeB1,Cleanup,128,7,119232,1301.07857,2256
checkScopeB1,Cleanup,128,8,119232,1346.303845,2256
checkScopeB1,Cleanup,128,9,119232,1337.245035,2256
checkScopeB1,Cleanup,128,10,119232,1371.961386,2256
checkScopeB1,Release,128,1,106304,1386.58423,2256
checkScopeB1,Release,128,2,106304,1391.85026,2256
checkScopeB1,Release,128,3,106304,1369.634727,2256
checkScopeB1,Release,128,4,106304,1367.261345,2256
checkScopeB1,Release,128,5,106304,1366.86437,2256
checkScopeB1,Release,128,6,106304,1374.710735,2256
checkScopeB1,Release,128,7,106304,1398.398461,2256
checkScopeB1,Release,128,8,106304,1422.393795,2256
checkScopeB1,Release,128,9,106304,1441.300892,2256
checkScopeB1,Release,128,10,106304,1420.243359,2256
checkScopeB1,Miss,128,1,111424,1370.600589,2256
checkScopeB1,Miss,128,2,111424,1371.505241,2256
checkScopeB1,Miss,128,3,111424,1430.326501,2256
checkScopeB1,Miss,128,4,111424,1417.516872,2256
checkScopeB1,Miss,128,5,111424,1390.729107,2256
checkScopeB1,Miss,128,6,111424,1451.47006,2256
checkScopeB1,Miss,128,7,111424,1432.337737,2256
checkScopeB1,Miss,128,8,111424,1484.687321,2256
checkScopeB1,Miss,128,9,111424,1409.589496,2256
checkScopeB1,Miss,128,10,111424,1422.187321,2256
checkScopeB1,ReleaseAsync,128,1,58272,2675.059205,2224
checkScopeB1,ReleaseAsync,128,2,58272,2649.250927,2224
checkScopeB1,ReleaseAsync,128,3,58272,2653.714477,2224
checkScopeB1,ReleaseAsync,128,4,58272,2779.618856,2224
checkScopeB1,ReleaseAsync,128,5,58272,2670.547604,2224
checkScopeB1,ReleaseAsync,128,6,58272,2641.780787,2224
checkScopeB1,ReleaseAsync,128,7,58272,2780.45116,2224
checkScopeB1,ReleaseAsync,128,8,58272,3045.921712,2224
checkScopeB1,ReleaseAsync,128,9,58272,2809.14247,2224
checkScopeB1,ReleaseAsync,128,10,58272,2787.272618,2224
checkScopeB2,Cleanup,1,1,6015984,24.762391,152
checkScopeB2,Cleanup,1,2,6015984,25.223397,152
checkScopeB2,Cleanup,1,3,6015984,25.720705,152
checkScopeB2,Cleanup,1,4,6015984,29.102429,152
checkScopeB2,Cleanup,1,5,6015984,27.358126,152
checkScopeB2,Cleanup,1,6,6015984,24.149757,152
checkScopeB2,Cleanup,1,7,6015984,28.776315,152
checkScopeB2,Cleanup,1,8,6015984,25.14331,152
checkScopeB2,Cleanup,1,9,6015984,24.645253,152
checkScopeB2,Cleanup,1,10,6015984,25.949712,152
checkScopeB2,Release,1,1,5260400,26.237796,152
checkScopeB2,Release,1,2,5260400,26.418732,152
checkScopeB2,Release,1,3,5260400,26.177173,152
checkScopeB2,Release,1,4,5260400,26.552125,152
checkScopeB2,Release,1,5,5260400,31.209965,152
checkScopeB2,Release,1,6,5260400,29.771766,152
checkScopeB2,Release,1,7,5260400,27.250893,152
checkScopeB2,Release,1,8,5260400,27.915025,152
checkScopeB2,Release,1,9,5260400,26.909836,152
checkScopeB2,Release,1,10,5260400,26.908923,152
checkScopeB2,Miss,1,1,5852880,24.8627,152
checkScopeB2,Miss,1,2,5852880,24.570041,152
checkScopeB2,Miss,1,3,5852880,26.818062,152
checkScopeB2,Miss,1,4,5852880,25.789799,152
checkScopeB2,Miss,1,5,5852880,25.545629,152
checkScopeB2,Miss,1,6,5852880,24.770199,152
checkScopeB2,Miss,1,7,5852880,24.540534,152
checkScopeB2,Miss,1,8,5852880,24.564949,152
checkScopeB2,Miss,1,9,5852880,24.500929,152
checkScopeB2,Miss,1,10,5852880,25.554599,152
checkScopeB2,ReleaseAsync,1,1,2458416,62.472584,120
checkScopeB2,ReleaseAsync,1,2,2458416,63.428687,120
checkScopeB2,ReleaseAsync,1,3,2458416,65.86607,120
checkScopeB2,ReleaseAsync,1,4,2458416,61.864591,120
checkScopeB2,ReleaseAsync,1,5,2458416,63.347294,120
checkScopeB2,ReleaseAsync,1,6,2458416,61.858652,120
checkScopeB2,ReleaseAsync,1,7,2458416,63.48836,120
checkScopeB2,ReleaseAsync,1,8,2458416,63.018383,120
checkScopeB2,ReleaseAsync,1,9,2458416,65.988506,120
checkScopeB2,ReleaseAsync,1,10,2458416,66.277839,120
checkScopeB2,Cleanup,16,1,750576,205.243373,392
checkScopeB2,Cleanup,16,2,750576,207.783689,392
checkScopeB2,Cleanup,16,3,750576,206.570354,392
checkScopeB2,Cleanup,16,4,750576,209.421364,392
checkScopeB2,Cleanup,16,5,750576,232.045589,392
checkScopeB2,Cleanup,16,6,750576,214.653479,392
checkScopeB2,Cleanup,16,7,750576,230.355953,392
checkScopeB2,Cleanup,16,8,750576,230.294401,392
checkScopeB2,Cleanup,16,9,750576,227.53532,392
checkScopeB2,Cleanup,16,10,750576,208.208829,392
checkScopeB2,Release,16,1,633632,235.298407,392
checkScopeB2,Release,16,2,633632,234.238012,392
checkScopeB2,Release,16,3,633632,232.23906,392
checkScopeB2,Release,16,4,633632,232.490152,392
checkScopeB2,Release,16,5,633632,233.87108,392
checkScopeB2,Release,16,6,633632,254.689315,392
checkScopeB2,Release,16,7,633632,244.716176,392
checkScopeB2,Release,16,8,633632,243.528894,392
checkScopeB2,Release,16,9,633632,241.157959,392
checkScopeB2,Release,16,10,633632,241.502165,392
checkScopeB2,Miss,16,1,677824,220.359562,392
checkScopeB2,Miss,16,2,677824,219.36004,392
checkScopeB2,Miss,16,3,677824,219.929657,392
checkScopeB2,Miss,16,4,677824,218.97823,392
checkScopeB2,Miss,16,5,677824,221.752992,392
checkScopeB2,Miss,16,6,677824,221.139116,392
checkScopeB2,Miss,16,7,677824,228.491172,392
checkScopeB2,Miss,16,8,677824,232.651101,392
checkScopeB2,Miss,16,9,677824,226.864791,392
checkScopeB2,Miss,16,10,677824,225.926347,392
checkScopeB2,ReleaseAsync,16,1,369680,403.757304,360
checkScopeB2,ReleaseAsync,16,2,369680,404.32942,360
checkScopeB2,ReleaseAsync,16,3,369680,403.211156,360
checkScopeB2,ReleaseAsync,16,4,369680,401.639797,360
checkScopeB2,ReleaseAsync,16,5,369680,407.658245,360
checkScopeB2,ReleaseAsync,16,6,369680,425.785815,360
checkScopeB2,ReleaseAsync,16,7,369680,425.059781,360
checkScopeB2,ReleaseAsync,16,8,369680,424.547446,360
checkScopeB2,ReleaseAsync,16,9,369680,426.04063,360
checkScopeB2,ReleaseAsync,16,10,369680,423.253354,360
checkScopeB2,Cleanup,128,1,114336,1325.752169,2256
checkScopeB2,Cleanup,128,2,114336,1346.099216,2256
checkScopeB2,Cleanup,128,3,114336,1272.105024,2256
checkScopeB2,Cleanup,128,4,114336,1269.508291,2256
checkScopeB2,Cleanup,128,5,114336,1349.985132,2256
checkScopeB2,Cleanup,128,6,114336,1282.877659,2256
checkScopeB2,Cleanup,128,7,114336,1307.492828,2256
checkScopeB2,Cleanup,128,8,114336,1320.21673,2256
checkScopeB2,Cleanup,128,9,114336,1316.722642,2256
checkScopeB2,Cleanup,128,10,114336,1324.599426,2256
checkScopeB2,Release,128,1,100640,1485.530107,2256
checkScopeB2,Release,128,2,100640,1518.997913,2256
checkScopeB2,Release,128,3,100640,1581.463136,2256
checkScopeB2,Release,128,4,100640,1526.123311,2256
checkScopeB2,Release,128,5,100640,1702.820449,2256
checkScopeB2,Release,128,6,100640,1781.962937,2256
checkScopeB2,Release,128,7,100640,1529.132055,2256
checkScopeB2,Release,128,8,100640,1532.583963,2256
checkScopeB2,Release,128,9,100640,1527.739964,2256
checkScopeB2,Release,128,10,100640,1523.760433,2256
checkScopeB2,Miss,128,1,105008,1386.681015,2256
checkScopeB2,Miss,128,2,105008,1382.655607,2256
checkScopeB2,Miss,128,3,105008,1398.945795,2256
checkScopeB2,Miss,128,4,105008,1410.520151,2256
checkScopeB2,Miss,128,5,105008,1403.615915,2256
checkScopeB2,Miss,128,6,105008,1509.866867,2256
checkScopeB2,Miss,128,7,105008,1473.169663,2256
checkScopeB2,Miss,128,8,105008,1529.144446,2256
checkScopeB2,Miss,128,9,105008,1465.163607,2256
checkScopeB2,Miss,128,10,105008,1437.492382,2256
checkScopeB2,ReleaseAsync,128,1,57680,2602.743585,2224
checkScopeB2,ReleaseAsync,128,2,57680,2597.036234,2224
checkScopeB2,ReleaseAsync,128,3,57680,2686.864598,2224
checkScopeB2,ReleaseAsync,128,4,57680,2881.743239,2224
checkScopeB2,ReleaseAsync,128,5,57680,2836.328883,2224
checkScopeB2,ReleaseAsync,128,6,57680,2932.663835,2224
checkScopeB2,ReleaseAsync,128,7,57680,2893.919036,2224
checkScopeB2,ReleaseAsync,128,8,57680,2865.066748,2224
checkScopeB2,ReleaseAsync,128,9,57680,2892.299757,2224
checkScopeB2,ReleaseAsync,128,10,57680,2868.958911,2224
checkScopeA2,Cleanup,1,1,6306368,22.526302,152
checkScopeA2,Cleanup,1,2,6306368,23.078712,152
checkScopeA2,Cleanup,1,3,6306368,23.23078,152
checkScopeA2,Cleanup,1,4,6306368,22.702029,152
checkScopeA2,Cleanup,1,5,6306368,22.505022,152
checkScopeA2,Cleanup,1,6,6306368,22.454755,152
checkScopeA2,Cleanup,1,7,6306368,23.541879,152
checkScopeA2,Cleanup,1,8,6306368,23.597045,152
checkScopeA2,Cleanup,1,9,6306368,22.967237,152
checkScopeA2,Cleanup,1,10,6306368,22.445844,152
checkScopeA2,Release,1,1,3919200,33.778246,240
checkScopeA2,Release,1,2,3919200,34.625357,240
checkScopeA2,Release,1,3,3919200,34.482598,240
checkScopeA2,Release,1,4,3919200,34.172459,240
checkScopeA2,Release,1,5,3919200,34.270489,240
checkScopeA2,Release,1,6,3919200,34.525924,240
checkScopeA2,Release,1,7,3919200,35.805062,240
checkScopeA2,Release,1,8,3919200,36.471703,240
checkScopeA2,Release,1,9,3919200,34.055113,240
checkScopeA2,Release,1,10,3919200,34.045468,240
checkScopeA2,Miss,1,1,4445728,36.0103,240
checkScopeA2,Miss,1,2,4445728,35.300428,240
checkScopeA2,Miss,1,3,4445728,34.168465,240
checkScopeA2,Miss,1,4,4445728,33.027594,240
checkScopeA2,Miss,1,5,4445728,32.865506,240
checkScopeA2,Miss,1,6,4445728,33.554369,240
checkScopeA2,Miss,1,7,4445728,34.23554,240
checkScopeA2,Miss,1,8,4445728,34.320678,240
checkScopeA2,Miss,1,9,4445728,40.042801,240
checkScopeA2,Miss,1,10,4445728,32.872614,240
checkScopeA2,ReleaseAsync,1,1,1950032,77.00248,208
checkScopeA2,ReleaseAsync,1,2,1950032,76.299261,208
checkScopeA2,ReleaseAsync,1,3,1950032,75.682194,208
checkScopeA2,ReleaseAsync,1,4,1950032,75.868037,208
checkScopeA2,ReleaseAsync,1,5,1950032,79.438337,208
checkScopeA2,ReleaseAsync,1,6,1950032,79.52731,208
checkScopeA2,ReleaseAsync,1,7,1950032,84.034724,208
checkScopeA2,ReleaseAsync,1,8,1950032,88.251988,208
checkScopeA2,ReleaseAsync,1,9,1950032,78.182255,208
checkScopeA2,ReleaseAsync,1,10,1950032,78.786143,208
checkScopeA2,Cleanup,16,1,738432,215.63448,392
checkScopeA2,Cleanup,16,2,738432,209.780995,392
checkScopeA2,Cleanup,16,3,738432,208.97889,392
checkScopeA2,Cleanup,16,4,738432,209.96842,392
checkScopeA2,Cleanup,16,5,738432,224.653049,392
checkScopeA2,Cleanup,16,6,738432,220.420973,392
checkScopeA2,Cleanup,16,7,738432,213.20108,392
checkScopeA2,Cleanup,16,8,738432,212.363359,392
checkScopeA2,Cleanup,16,9,738432,215.071665,392
checkScopeA2,Cleanup,16,10,738432,273.938968,392
checkScopeA2,Release,16,1,537248,281.081828,480
checkScopeA2,Release,16,2,537248,282.837442,480
checkScopeA2,Release,16,3,537248,283.559455,480
checkScopeA2,Release,16,4,537248,284.306224,480
checkScopeA2,Release,16,5,537248,296.199055,480
checkScopeA2,Release,16,6,537248,294.126269,480
checkScopeA2,Release,16,7,537248,298.050342,480
checkScopeA2,Release,16,8,537248,296.533165,480
checkScopeA2,Release,16,9,537248,295.81562,480
checkScopeA2,Release,16,10,537248,301.510569,480
checkScopeA2,Miss,16,1,537920,278.657979,480
checkScopeA2,Miss,16,2,537920,278.175007,480
checkScopeA2,Miss,16,3,537920,295.008737,480
checkScopeA2,Miss,16,4,537920,278.952632,480
checkScopeA2,Miss,16,5,537920,276.731112,480
checkScopeA2,Miss,16,6,537920,296.472896,480
checkScopeA2,Miss,16,7,537920,298.723044,480
checkScopeA2,Miss,16,8,537920,384.286511,480
checkScopeA2,Miss,16,9,537920,406.468248,480
checkScopeA2,Miss,16,10,537920,302.452037,480
checkScopeA2,ReleaseAsync,16,1,324480,490.17998,448
checkScopeA2,ReleaseAsync,16,2,324480,485.674926,448
checkScopeA2,ReleaseAsync,16,3,324480,482.840237,448
checkScopeA2,ReleaseAsync,16,4,324480,484.79105,448
checkScopeA2,ReleaseAsync,16,5,324480,498.039941,448
checkScopeA2,ReleaseAsync,16,6,324480,499.288708,448
checkScopeA2,ReleaseAsync,16,7,324480,496.98533,448
checkScopeA2,ReleaseAsync,16,8,324480,497.6205,448
checkScopeA2,ReleaseAsync,16,9,324480,483.739522,448
checkScopeA2,ReleaseAsync,16,10,324480,533.54105,448
checkScopeA2,Cleanup,128,1,121824,1241.016138,2256
checkScopeA2,Cleanup,128,2,121824,1227.946464,2256
checkScopeA2,Cleanup,128,3,121824,1258.677683,2256
checkScopeA2,Cleanup,128,4,121824,1254.710484,2256
checkScopeA2,Cleanup,128,5,121824,1234.435333,2256
checkScopeA2,Cleanup,128,6,121824,1249.310891,2256
checkScopeA2,Cleanup,128,7,121824,1299.919146,2256
checkScopeA2,Cleanup,128,8,121824,1844.215015,2256
checkScopeA2,Cleanup,128,9,121824,1909.14475,2256
checkScopeA2,Cleanup,128,10,121824,1262.783606,2256
checkScopeA2,Release,128,1,78560,1915.899949,2344
checkScopeA2,Release,128,2,78560,1892.396894,2344
checkScopeA2,Release,128,3,78560,1888.040988,2344
checkScopeA2,Release,128,4,78560,1924.732688,2344
checkScopeA2,Release,128,5,78560,1960.724287,2344
checkScopeA2,Release,128,6,78560,2066.221996,2344
checkScopeA2,Release,128,7,78560,2061.15835,2344
checkScopeA2,Release,128,8,78560,1997.274695,2344
checkScopeA2,Release,128,9,78560,1989.367363,2344
checkScopeA2,Release,128,10,78560,2004.900713,2344
checkScopeA2,Miss,128,1,98640,1548.020073,2344
checkScopeA2,Miss,128,2,98640,1551.606853,2344
checkScopeA2,Miss,128,3,98640,1555.540349,2344
checkScopeA2,Miss,128,4,98640,1584.3897,2344
checkScopeA2,Miss,128,5,98640,1680.54339,2344
checkScopeA2,Miss,128,6,98640,1600.268654,2344
checkScopeA2,Miss,128,7,98640,1589.829684,2344
checkScopeA2,Miss,128,8,98640,1623.821979,2344
checkScopeA2,Miss,128,9,98640,1736.625101,2344
checkScopeA2,Miss,128,10,98640,1623.097121,2344
checkScopeA2,ReleaseAsync,128,1,53920,2861.037648,2312
checkScopeA2,ReleaseAsync,128,2,53920,2839.566951,2312
checkScopeA2,ReleaseAsync,128,3,53920,2795.368138,2312
checkScopeA2,ReleaseAsync,128,4,53920,2830.227188,2312
checkScopeA2,ReleaseAsync,128,5,53920,2816.17118,2312
checkScopeA2,ReleaseAsync,128,6,53920,2880.345883,2312
checkScopeA2,ReleaseAsync,128,7,53920,2965.293954,2312
checkScopeA2,ReleaseAsync,128,8,53920,3002.228301,2312
checkScopeA2,ReleaseAsync,128,9,53920,3046.391877,2312
checkScopeA2,ReleaseAsync,128,10,53920,3000.994993,2312
```

</details>
