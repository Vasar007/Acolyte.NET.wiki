# Failures during cleanup and expiry

## Two failures in public calls

### Cleanup stopped during a warning

If disposal failed and formatting the resource threw a second exception, both scope types skipped the last resource.
The consumer recorded zero cleanup calls for that resource. The same test with an ordinary string representation recorded one.
[PR 302](https://github.com/Vasar007/Acolyte.NET/pull/302) logs the type of the failed resource.
Both scopes now reach the last item in both cases. The tests also check that the warning reaches a listener.
If the listener itself fails, the warning can be lost. Explicit single-item disposal still propagates the original exception.

### A missing value blocked unrelated keys

On the original version, `TryAdd(1, null)` succeeded for a reference value.
The next `ContainsKey(2)` threw `NullReferenceException` during the expiry scan.
The same scan blocked removal. Only `Clear` restored access.

[PR 303](https://github.com/Vasar007/Acolyte.NET/pull/303) rejects a null value before publishing a dictionary or a new entry.
This affects calls without nullable checks. Direct null arguments now fail even on an existing key.
A factory runs only when needed. A null result from a factory raises `InvalidOperationException`.
The original entry survives a failed update.

## Cost of construction

These are the initial results for [PR 303](https://github.com/Vasar007/Acolyte.NET/pull/303).
The [follow-up in PR 305](https://github.com/Vasar007/Acolyte.NET/pull/305) removes the second scan for an exact Dictionary.
See [[Performance-Dictionary-Construction]] for both comparisons with and without tiered compilation.

![Cost of checking initial entries](https://github.com/user-attachments/assets/0f49f674-74b6-45bb-ae8d-afb9015272b4)

Copying 1,024 valid entries took 31.3 instead of 23.9 microseconds. At 100,000 entries the cost rose from 5.47 to 7.16 ms. This is a one-time cost for a populated constructor with reference values. The checks skip the extra pass for value types.

The [baseline](https://github.com/Vasar007/Acolyte.NET/commit/6bfaba23ef80e2acae819e1a516b79a3a591f335) adds the benchmark to the library from [PR 302](https://github.com/Vasar007/Acolyte.NET/pull/302).
The [candidate](https://github.com/Vasar007/Acolyte.NET/commit/0d680585599673588f2619d77e2a8e808212f146) includes the validation from [PR 303](https://github.com/Vasar007/Acolyte.NET/pull/303).
The benchmark copies a dictionary with a known count. Setup constructs the source and checks the result outside the timed call.
Both revisions use the same [benchmark](https://github.com/Vasar007/Acolyte.NET/blob/6bfaba23ef80e2acae819e1a516b79a3a591f335/Acolyte.Benchmarks/ConstructionBenchmarks.cs).
The time for a large copy includes garbage collection. Small allocation differences in that row vary across processes.

| Operation | Items | Before ns (run medians) | After ns (run medians) | Change | B/op before → after |
| --- | ---: | ---: | ---: | ---: | ---: |
| Copy entries | 1 | 191.3 (185.6 / 197.1) | 270.2 (280.3 / 260.2) | +41.2% | 1480 → 1544 |
| Copy entries | 1024 | 23,926.5 (23,574.4 / 24,278.6) | 31,327.2 (31,234.7 / 31,419.6) | +30.9% | 50928 → 50992 |
| Copy entries | 100000 | 5,471,268.8 (5,463,821.9 / 5,478,715.6) | 7,156,509.4 (7,182,546.9 / 7,130,471.9) | +30.8% | 4870232 → 4870552.5 (4870523–4870582) |

## Validation alternatives

A small Release consumer counted allocated bytes on the calling thread after warmup.
It checked the entry count and the last value on each input size. A custom comparer counted calls to GetHashCode on a factory miss.
The draft used an iterator that hid the source count and looked up a missing key twice.

| Operation | Original | Rejected draft | Checked dictionary |
| --- | ---: | ---: | ---: |
| Copy 1 entry, B/op | 1,480 | 1,544 | 1,544 |
| Copy 1,024 entries, B/op | 50,928 | 136,520 | 50,992 |
| Copy 100,000 entries, B/op | 4,870,192 | 12,226,348 | 4,870,256 |
| GetOrAdd hit, B/op | 64 | 64 | 64 |
| GetOrAdd hit with argument, B/op | 64 | 64 | 64 |
| AddOrUpdate hit with argument, B/op | 64 | 64 | 64 |
| GetOrAdd miss and remove, B/op | 168 | 168 | 168 |
| Hash calls on a factory miss | 1 | 2 | 1 |

The consumer used 32 copies for the smaller inputs and four copies for 100,000 entries.
It repeated the other operations 50,000 times and counted the hash calls separately.
These thread counters and BenchmarkDotNet allocation estimates come from separate runs.
The draft is a diagnostic reference only. The original implementation fails the invalid-input cases, so the timings compare valid inputs only.

![Comparison of post-copy and inline validation](https://github.com/user-attachments/assets/8b820c4d-e3f5-44e8-bfd9-0f88c8f86802)

A second implementation validated entries while enumerating the source. It preserved the count with an IReadOnlyCollection wrapper. It was faster for one item but allocated another 48 bytes at 1 and 1,024 entries. The 100,000-entry timings were indistinguishable. We kept the simpler check after construction. The alternative labels are Git blob IDs of the two source files, not commits.

| Operation | Items | Post-copy ns (run medians) | Inline ns (run medians) | Change | B/op post-copy → inline |
| --- | ---: | ---: | ---: | ---: | ---: |
| Copy entries | 1 | 266.5 (271.4 / 261.5) | 237.1 (235.9 / 238.2) | -11.0% | 1544 → 1592 |
| Copy entries | 1024 | 32,122.7 (32,622.9 / 31,622.6) | 35,458.9 (37,426.2 / 33,491.6) | +10.4% · unclear | 50992 → 51040 |
| Copy entries | 100000 | 7,191,112.5 (7,179,907.8 / 7,202,317.2) | 7,200,518.8 (7,218,568.8 / 7,182,468.8) | +0.1% · unclear | 4870406.5 (4870297–4870516) → 4870345.5 (4870345–4870346) |

## Reproduction

BenchmarkDotNet 0.15.8 ran on Windows 11 x64, Ryzen 9 5900X, SDK 10.0.405 and .NET 10.0.16.
Each comparison used four fresh processes per case in A, B, B, A order.
Each process used five warmups and ten measured iterations with a 150 ms target. We kept all samples.
Bars show the mean of the two process medians and the mean allocated bytes per operation.
Whiskers and parentheses show the timing range between processes. The table gives the allocation range when the two estimates differ.
A tilde marks timing differences within either process range or with overlapping ranges.
These checks flag noise. They do not measure statistical significance.

```shell
dotnet run -c Release --project Acolyte.Benchmarks -- --filter "*ConstructionBenchmarks*" --launchCount 1 --warmupCount 5 --iterationCount 10 --iterationTime 150 --outliers DontRemove --exporters JSON --allStats --envVars DOTNET_TieredCompilation:0 --artifacts BenchmarkDotNet.Artifacts/run-01
```

Use a new output directory for each run. Substitute `"*ExpiryBenchmarks*"` or `"*ScopeBenchmarks*"` for the integrated checks.

See [[Performance-Integrated-Checks]] for the impact across the full series.

<details>
<summary>Construction · 120 measured iterations as CSV</summary>

```csv
run,method,count,iteration,operations,ns_per_op,allocated_B_per_op
checkConstructionA1,Construct,1,1,815712,180.077956,1480
checkConstructionA1,Construct,1,2,815712,191.825362,1480
checkConstructionA1,Construct,1,3,815712,189.952765,1480
checkConstructionA1,Construct,1,4,815712,186.717555,1480
checkConstructionA1,Construct,1,5,815712,186.754455,1480
checkConstructionA1,Construct,1,6,815712,185.430949,1480
checkConstructionA1,Construct,1,7,815712,185.68545,1480
checkConstructionA1,Construct,1,8,815712,183.01821,1480
checkConstructionA1,Construct,1,9,815712,183.022868,1480
checkConstructionA1,Construct,1,10,815712,179.202402,1480
checkConstructionA1,Construct,1024,1,6288,23990.283079,50928
checkConstructionA1,Construct,1024,2,6288,23668.909033,50928
checkConstructionA1,Construct,1024,3,6288,23578.196565,50928
checkConstructionA1,Construct,1024,4,6288,23607.061069,50928
checkConstructionA1,Construct,1024,5,6288,23626.717557,50928
checkConstructionA1,Construct,1024,6,6288,23570.547074,50928
checkConstructionA1,Construct,1024,7,6288,23369.338422,50928
checkConstructionA1,Construct,1024,8,6288,23296.851145,50928
checkConstructionA1,Construct,1024,9,6288,23307.474555,50928
checkConstructionA1,Construct,1024,10,6288,23163.024809,50928
checkConstructionA1,Construct,100000,1,32,5668700.0,4870232
checkConstructionA1,Construct,100000,2,32,5678859.375,4870232
checkConstructionA1,Construct,100000,3,32,5286781.25,4870232
checkConstructionA1,Construct,100000,4,32,5174600.0,4870232
checkConstructionA1,Construct,100000,5,32,5231700.0,4870232
checkConstructionA1,Construct,100000,6,32,5640862.5,4870232
checkConstructionA1,Construct,100000,7,32,6196909.375,4870232
checkConstructionA1,Construct,100000,8,32,5132362.5,4870232
checkConstructionA1,Construct,100000,9,32,5220659.375,4870232
checkConstructionA1,Construct,100000,10,32,5667553.125,4870232
checkConstructionB1,Construct,1,1,592640,267.262082,1544
checkConstructionB1,Construct,1,2,592640,290.452889,1544
checkConstructionB1,Construct,1,3,592640,275.313344,1544
checkConstructionB1,Construct,1,4,592640,261.855595,1544
checkConstructionB1,Construct,1,5,592640,267.635664,1544
checkConstructionB1,Construct,1,6,592640,275.435171,1544
checkConstructionB1,Construct,1,7,592640,285.220201,1544
checkConstructionB1,Construct,1,8,592640,319.642279,1544
checkConstructionB1,Construct,1,9,592640,352.572725,1544
checkConstructionB1,Construct,1,10,592640,378.161953,1544
checkConstructionB1,Construct,1024,1,4784,31210.566472,50992
checkConstructionB1,Construct,1024,2,4784,31291.314799,50992
checkConstructionB1,Construct,1024,3,4784,30984.79306,50992
checkConstructionB1,Construct,1024,4,4784,31258.873328,50992
checkConstructionB1,Construct,1024,5,4784,31142.673495,50992
checkConstructionB1,Construct,1024,6,4784,31140.269649,50992
checkConstructionB1,Construct,1024,7,4784,31565.917642,50992
checkConstructionB1,Construct,1024,8,4784,32620.34908,50992
checkConstructionB1,Construct,1024,9,4784,31038.848244,50992
checkConstructionB1,Construct,1024,10,4784,31399.425167,50992
checkConstructionB1,Construct,100000,1,32,7179303.125,4870582
checkConstructionB1,Construct,100000,2,32,7171940.625,4870582
checkConstructionB1,Construct,100000,3,32,7272306.25,4870582
checkConstructionB1,Construct,100000,4,32,7210906.25,4870582
checkConstructionB1,Construct,100000,5,32,7160200.0,4870582
checkConstructionB1,Construct,100000,6,32,7136612.5,4870582
checkConstructionB1,Construct,100000,7,32,7212853.125,4870582
checkConstructionB1,Construct,100000,8,32,7177134.375,4870582
checkConstructionB1,Construct,100000,9,32,7194037.5,4870582
checkConstructionB1,Construct,100000,10,32,7185790.625,4870582
checkConstructionB2,Construct,1,1,562208,276.68105,1544
checkConstructionB2,Construct,1,2,562208,272.628636,1544
checkConstructionB2,Construct,1,3,562208,289.086068,1544
checkConstructionB2,Construct,1,4,562208,258.747119,1544
checkConstructionB2,Construct,1,5,562208,256.729538,1544
checkConstructionB2,Construct,1,6,562208,265.64759,1544
checkConstructionB2,Construct,1,7,562208,255.610913,1544
checkConstructionB2,Construct,1,8,562208,251.99339,1544
checkConstructionB2,Construct,1,9,562208,251.266791,1544
checkConstructionB2,Construct,1,10,562208,261.578633,1544
checkConstructionB2,Construct,1024,1,4816,31337.437708,50992
checkConstructionB2,Construct,1024,2,4816,31454.692691,50992
checkConstructionB2,Construct,1024,3,4816,31483.679402,50992
checkConstructionB2,Construct,1024,4,4816,31270.971761,50992
checkConstructionB2,Construct,1024,5,4816,31707.30897,50992
checkConstructionB2,Construct,1024,6,4816,31537.873754,50992
checkConstructionB2,Construct,1024,7,4816,31614.306478,50992
checkConstructionB2,Construct,1024,8,4816,31233.700166,50992
checkConstructionB2,Construct,1024,9,4816,31384.593023,50992
checkConstructionB2,Construct,1024,10,4816,31231.478405,50992
checkConstructionB2,Construct,100000,1,32,7260137.5,4870523
checkConstructionB2,Construct,100000,2,32,6978543.75,4870523
checkConstructionB2,Construct,100000,3,32,7333806.25,4870523
checkConstructionB2,Construct,100000,4,32,7112237.5,4870523
checkConstructionB2,Construct,100000,5,32,7352087.5,4870523
checkConstructionB2,Construct,100000,6,32,7148706.25,4870523
checkConstructionB2,Construct,100000,7,32,7193878.125,4870523
checkConstructionB2,Construct,100000,8,32,6457659.375,4870523
checkConstructionB2,Construct,100000,9,32,6997462.5,4870523
checkConstructionB2,Construct,100000,10,32,7094631.25,4870523
checkConstructionA2,Construct,1,1,809664,209.199248,1480
checkConstructionA2,Construct,1,2,809664,217.290629,1480
checkConstructionA2,Construct,1,3,809664,208.390271,1480
checkConstructionA2,Construct,1,4,809664,200.705478,1480
checkConstructionA2,Construct,1,5,809664,191.53686,1480
checkConstructionA2,Construct,1,6,809664,189.637183,1480
checkConstructionA2,Construct,1,7,809664,193.541518,1480
checkConstructionA2,Construct,1,8,809664,189.627796,1480
checkConstructionA2,Construct,1,9,809664,189.746734,1480
checkConstructionA2,Construct,1,10,809664,213.089998,1480
checkConstructionA2,Construct,1024,1,6256,24175.959079,50928
checkConstructionA2,Construct,1024,2,6256,24572.314578,50928
checkConstructionA2,Construct,1024,3,6256,24169.932864,50928
checkConstructionA2,Construct,1024,4,6256,24617.391304,50928
checkConstructionA2,Construct,1024,5,6256,24302.509591,50928
checkConstructionA2,Construct,1024,6,6256,24254.699488,50928
checkConstructionA2,Construct,1024,7,6256,24539.56202,50928
checkConstructionA2,Construct,1024,8,6256,24525.415601,50928
checkConstructionA2,Construct,1024,9,6256,23643.925831,50928
checkConstructionA2,Construct,1024,10,6256,23700.047954,50928
checkConstructionA2,Construct,100000,1,32,5681634.375,4870232
checkConstructionA2,Construct,100000,2,32,5647162.5,4870232
checkConstructionA2,Construct,100000,3,32,5228659.375,4870232
checkConstructionA2,Construct,100000,4,32,5691540.625,4870232
checkConstructionA2,Construct,100000,5,32,5310268.75,4870232
checkConstructionA2,Construct,100000,6,32,5210753.125,4870232
checkConstructionA2,Construct,100000,7,32,5275037.5,4870232
checkConstructionA2,Construct,100000,8,32,5710731.25,4870232
checkConstructionA2,Construct,100000,9,32,6210371.875,4870232
checkConstructionA2,Construct,100000,10,32,5255196.875,4870232
```

</details>

<details>
<summary>Alternative · 120 measured iterations as CSV</summary>

```csv
run,method,count,iteration,operations,ns_per_op,allocated_B_per_op
checkConstructionA1,Construct,1,1,577072,253.492892,1544
checkConstructionA1,Construct,1,2,577072,265.238566,1544
checkConstructionA1,Construct,1,3,577072,271.934785,1544
checkConstructionA1,Construct,1,4,577072,287.264934,1544
checkConstructionA1,Construct,1,5,577072,296.70587,1544
checkConstructionA1,Construct,1,6,577072,337.315014,1544
checkConstructionA1,Construct,1,7,577072,285.688701,1544
checkConstructionA1,Construct,1,8,577072,270.962462,1544
checkConstructionA1,Construct,1,9,577072,267.450942,1544
checkConstructionA1,Construct,1,10,577072,263.268795,1544
checkConstructionA1,Construct,1024,1,4784,32589.318562,50992
checkConstructionA1,Construct,1024,2,4784,32553.281773,50992
checkConstructionA1,Construct,1024,3,4784,33163.294314,50992
checkConstructionA1,Construct,1024,4,4784,32369.439799,50992
checkConstructionA1,Construct,1024,5,4784,32917.809365,50992
checkConstructionA1,Construct,1024,6,4784,32285.890468,50992
checkConstructionA1,Construct,1024,7,4784,32459.7199,50992
checkConstructionA1,Construct,1024,8,4784,32656.417224,50992
checkConstructionA1,Construct,1024,9,4784,32803.093645,50992
checkConstructionA1,Construct,1024,10,4784,32836.413043,50992
checkConstructionA1,Construct,100000,1,32,7153925.0,4870297
checkConstructionA1,Construct,100000,2,32,8140871.875,4870297
checkConstructionA1,Construct,100000,3,32,6819459.375,4870297
checkConstructionA1,Construct,100000,4,32,7355731.25,4870297
checkConstructionA1,Construct,100000,5,32,7730303.125,4870297
checkConstructionA1,Construct,100000,6,32,7045262.5,4870297
checkConstructionA1,Construct,100000,7,32,8134750.0,4870297
checkConstructionA1,Construct,100000,8,32,7170093.75,4870297
checkConstructionA1,Construct,100000,9,32,7158037.5,4870297
checkConstructionA1,Construct,100000,10,32,7189721.875,4870297
checkConstructionB1,Construct,1,1,685872,243.145806,1592
checkConstructionB1,Construct,1,2,685872,254.940572,1592
checkConstructionB1,Construct,1,3,685872,229.103244,1592
checkConstructionB1,Construct,1,4,685872,228.168375,1592
checkConstructionB1,Construct,1,5,685872,221.881342,1592
checkConstructionB1,Construct,1,6,685872,225.342484,1592
checkConstructionB1,Construct,1,7,685872,243.240576,1592
checkConstructionB1,Construct,1,8,685872,237.605122,1592
checkConstructionB1,Construct,1,9,685872,234.221108,1592
checkConstructionB1,Construct,1,10,685872,253.433877,1592
checkConstructionB1,Construct,1024,1,4592,33173.69338,51040
checkConstructionB1,Construct,1024,2,4592,40602.918118,51040
checkConstructionB1,Construct,1024,3,4592,42379.333624,51040
checkConstructionB1,Construct,1024,4,4592,38131.859756,51040
checkConstructionB1,Construct,1024,5,4592,44678.723868,51040
checkConstructionB1,Construct,1024,6,4592,39129.551394,51040
checkConstructionB1,Construct,1024,7,4592,36264.917247,51040
checkConstructionB1,Construct,1024,8,4592,36720.579268,51040
checkConstructionB1,Construct,1024,9,4592,35814.089721,51040
checkConstructionB1,Construct,1024,10,4592,34712.870209,51040
checkConstructionB1,Construct,100000,1,32,7203187.5,4870345
checkConstructionB1,Construct,100000,2,32,7245250.0,4870345
checkConstructionB1,Construct,100000,3,32,7213384.375,4870345
checkConstructionB1,Construct,100000,4,32,7115865.625,4870345
checkConstructionB1,Construct,100000,5,32,7257878.125,4870345
checkConstructionB1,Construct,100000,6,32,7223753.125,4870345
checkConstructionB1,Construct,100000,7,32,7116893.75,4870345
checkConstructionB1,Construct,100000,8,32,7254387.5,4870345
checkConstructionB1,Construct,100000,9,32,6555162.5,4870345
checkConstructionB1,Construct,100000,10,32,7528165.625,4870345
checkConstructionB2,Construct,1,1,639776,241.26538,1592
checkConstructionB2,Construct,1,2,639776,238.08583,1592
checkConstructionB2,Construct,1,3,639776,238.362958,1592
checkConstructionB2,Construct,1,4,639776,242.719639,1592
checkConstructionB2,Construct,1,5,639776,274.484194,1592
checkConstructionB2,Construct,1,6,639776,242.849216,1592
checkConstructionB2,Construct,1,7,639776,225.208042,1592
checkConstructionB2,Construct,1,8,639776,224.981556,1592
checkConstructionB2,Construct,1,9,639776,226.385485,1592
checkConstructionB2,Construct,1,10,639776,228.999681,1592
checkConstructionB2,Construct,1024,1,4512,33812.765957,51040
checkConstructionB2,Construct,1024,2,4512,33576.35195,51040
checkConstructionB2,Construct,1024,3,4512,33370.079787,51040
checkConstructionB2,Construct,1024,4,4512,33510.239362,51040
checkConstructionB2,Construct,1024,5,4512,33217.087766,51040
checkConstructionB2,Construct,1024,6,4512,32747.340426,51040
checkConstructionB2,Construct,1024,7,4512,32557.446809,51040
checkConstructionB2,Construct,1024,8,4512,33472.87234,51040
checkConstructionB2,Construct,1024,9,4512,34025.731383,51040
checkConstructionB2,Construct,1024,10,4512,34464.782801,51040
checkConstructionB2,Construct,100000,1,32,7172815.625,4870346
checkConstructionB2,Construct,100000,2,32,7121553.125,4870346
checkConstructionB2,Construct,100000,3,32,7182415.625,4870346
checkConstructionB2,Construct,100000,4,32,6685468.75,4870346
checkConstructionB2,Construct,100000,5,32,7182521.875,4870346
checkConstructionB2,Construct,100000,6,32,7172706.25,4870346
checkConstructionB2,Construct,100000,7,32,7784287.5,4870346
checkConstructionB2,Construct,100000,8,32,9930821.875,4870346
checkConstructionB2,Construct,100000,9,32,9606765.625,4870346
checkConstructionB2,Construct,100000,10,32,9498584.375,4870346
checkConstructionA2,Construct,1,1,597760,265.110078,1544
checkConstructionA2,Construct,1,2,597760,261.926526,1544
checkConstructionA2,Construct,1,3,597760,260.253613,1544
checkConstructionA2,Construct,1,4,597760,261.147116,1544
checkConstructionA2,Construct,1,5,597760,266.4106,1544
checkConstructionA2,Construct,1,6,597760,262.607066,1544
checkConstructionA2,Construct,1,7,597760,256.745015,1544
checkConstructionA2,Construct,1,8,597760,259.994647,1544
checkConstructionA2,Construct,1,9,597760,268.727583,1544
checkConstructionA2,Construct,1,10,597760,258.334449,1544
checkConstructionA2,Construct,1024,1,4752,31458.98569,50992
checkConstructionA2,Construct,1024,2,4752,31579.79798,50992
checkConstructionA2,Construct,1024,3,4752,32279.755892,50992
checkConstructionA2,Construct,1024,4,4752,31700.505051,50992
checkConstructionA2,Construct,1024,5,4752,31745.244108,50992
checkConstructionA2,Construct,1024,6,4752,31511.111111,50992
checkConstructionA2,Construct,1024,7,4752,31495.664983,50992
checkConstructionA2,Construct,1024,8,4752,31629.945286,50992
checkConstructionA2,Construct,1024,9,4752,32281.018519,50992
checkConstructionA2,Construct,1024,10,4752,31615.172559,50992
checkConstructionA2,Construct,100000,1,32,7188096.875,4870516
checkConstructionA2,Construct,100000,2,32,7227784.375,4870516
checkConstructionA2,Construct,100000,3,32,7206746.875,4870516
checkConstructionA2,Construct,100000,4,32,7143078.125,4870516
checkConstructionA2,Construct,100000,5,32,7708150.0,4870516
checkConstructionA2,Construct,100000,6,32,7197887.5,4870516
checkConstructionA2,Construct,100000,7,32,7729706.25,4870516
checkConstructionA2,Construct,100000,8,32,7113662.5,4870516
checkConstructionA2,Construct,100000,9,32,7216612.5,4870516
checkConstructionA2,Construct,100000,10,32,7114912.5,4870516
```

</details>
