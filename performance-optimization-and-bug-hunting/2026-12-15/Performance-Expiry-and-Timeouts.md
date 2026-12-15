# Faster expiry scans without losing a replacement

A reader finds an expired value. Before cleanup removes it, another writer replaces it under the same key.
Deleting by key alone now removes the new value. The first requirement for a faster scan was to keep that replacement.

- [Source](#source) links the implementation and regression tests.
- [Point table](#point-table) lists the choices that affect correctness.
- [Measurements](#measurements) compares the same workloads in four processes.
- [Limits](#limits) explains why the lookup still depends on the number of entries.

## Source

The December 15, 2026 run compared [d8ea3ae4](https://github.com/Vasar007/Acolyte.NET/commit/d8ea3ae4bc3ce24c240dca4505d00361980e0ad6) with the C# build from `8615d7ae`.
[PR 201](https://github.com/Vasar007/Acolyte.NET/pull/201) contains the fixes and later changes to other paths. The figures below belong to the measured build.
The [dictionary](https://github.com/Vasar007/Acolyte.NET/blob/2c1eeb457d3f13fc84f8b645286d34d391494f1e/Acolyte.NET/Libraries/Acolyte.CSharp/Collections/Concurrent/TimeBasedConcurrentDictionary.cs) tests the age of the current value again before removal.
The [replacement tests](https://github.com/Vasar007/Acolyte.NET/blob/2c1eeb457d3f13fc84f8b645286d34d391494f1e/Acolyte.NET/Tests/Acolyte.CSharp.Tests/Collections/Concurrent/TimeBasedConcurrentDictionaryTests.cs) cover a fresh object that compares equal to the old one.

## Point table

| Point | Verdict | Place or reason |
| --- | --- | --- |
| Remove the expired key | Change | Another thread can install a fresh value between the scan and the removal. |
| Use value equality to detect a replacement | Reject | Two distinct objects can compare equal and have different creation times. |
| Keep a single deadline for the next scan | Defer | A value can change its timestamp without a write to the dictionary. |
| Start a timer for a completed task | Remove | The task already supplies the outcome. A five-minute timer can outlive the caller. |

The dictionary reads the current value and revision under a lock. It reads the timestamp outside that lock.
If the revision changes, cleanup repeats the comparison before removing anything.
A factory that computes an update also runs outside the lock.

## Measurements

Each dictionary held 1,024 live entries with a one-hour lifetime. Each trial counted successful operations.
The collection test scanned 16 non-null strings. The timeout test supplied an integer task that had already finished.

| Work per trial | Median elapsed time, before and after | Median CPU time, before and after | Bytes per call, before and after |
| --- | ---: | ---: | ---: |
| 24,000 lookups | 935.38 → 350.78 ms | 929.69 → 359.38 ms | 160 → 64 |
| 12,000 updates | 458.41 → 174.01 ms | 453.13 → 171.88 ms | 160 → 64 |
| 1,000,000 null scans | 127.23 → 81.63 ms | 125.00 → 78.13 ms | 200 → 32 |
| 30,000 completed tasks | 7.242 → 0.028 ms | Below clock resolution | 408 → 0 |

One lookup took about 39.0 microseconds before the change and 14.6 afterward.
The null scan triggered a median of 11 generation 0 collections before the change and one afterward.
For the [timeout path](https://github.com/Vasar007/Acolyte.NET/blob/2c1eeb457d3f13fc84f8b645286d34d391494f1e/Acolyte.NET/Libraries/Acolyte.CSharp/Threading/Tasks/Extensions/TaskExtensions.cs), a separate count found 30,000 active timers after the original trial and none after the change.

### Method

The same Release probe loaded one library at a time on Windows x64, .NET 8.0.34 and SDK 8.0.428.
The target was .NET Standard 2.1. The processes used `DOTNET_TieredCompilation=0`.
Four new processes ran in the order original, change, change, original. Each process ran three short warmups and five full trials.
The medians use the last four trials of each process, eight per version. A separate earlier series overlapped other builds and did not enter the medians.

## Limits

Cleanup still scans the entries on access. No background worker runs that scan while the dictionary is idle.
The timing used one writer and cannot predict contention. A completed task gives no estimate of the delay on an outstanding request.
The CPU clock advanced in steps of about 15.6 ms. See the [run report](https://github.com/Vasar007/Acolyte.NET/wiki/Performance-Optimization-and-Bug-Hunting-Run-Report#run-of-2026-12-15) for the test matrix and later changes.
