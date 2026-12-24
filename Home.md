Welcome to the Acolyte.NET wiki!

## Performance Optimization and Bug Hunting

The review found lost dictionary entries, unnecessary timers and tests that passed even with a missing argument guard.

- [[Performance-Everyday-Helpers-43]] compares the common C# helpers before and after 4.3.
- [[Bug-Hunting-Core-43]] lists the corrected errors of the C# library for 4.3.
- [[Performance-FSharp-43]] compares F# skip and append with 4.2.0 and measures the new functions for 4.3.
- [[Bug-Hunting-FSharp-43]] explains a read after the end of a source.
- [[Performance-Unified-Scope]] compares one scope with the earlier pair of APIs and tests two storage strategies.
- [[Performance-Dictionary-Construction]] compares the new checked copy with both earlier versions.
- [[Performance-Integrated-Checks]] compares the full series of changes for 4.1.
- [[Bug-Hunting-Lifetime-and-Expiry]] covers two failures and the cost of checking dictionary entries.
- [[Performance-Lifetime-Baseline]] measures resource cleanup, expiry, lazy reads and atomic operations.
- [[Performance-Enum-Validation]] compares four ways to validate enum values.
- [[Performance-Collection-Guards]] measures memory use for arrays and dictionaries.
- [[Performance-Optimization-and-Bug-Hunting]] groups the studies by date.
- [[Performance-Optimization-and-Bug-Hunting-Run-Report]] lists the changes, tests and remaining questions.

The [repository](https://github.com/Vasar007/Acolyte.NET) contains the source code and the current build instructions.
