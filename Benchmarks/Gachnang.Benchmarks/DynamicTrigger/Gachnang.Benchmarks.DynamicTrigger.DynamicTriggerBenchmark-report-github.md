```

BenchmarkDotNet v0.15.4, Windows 11 (10.0.26100.6899/24H2/2024Update/HudsonValley)
Intel Core i9-14900KF 3.20GHz, 1 CPU, 32 logical and 24 physical cores
.NET SDK 9.0.306
  [Host]                  : .NET 9.0.10 (9.0.10, 9.0.1025.47515), X64 RyuJIT x86-64-v3 [AttachedDebugger]
  DynamicTriggerBenchmark : .NET 9.0.10 (9.0.10, 9.0.1025.47515), X64 RyuJIT x86-64-v3

Job=DynamicTriggerBenchmark  

```
| Method                       | Count   | Mean            | Error         | StdDev        | Ratio | RatioSD | Allocated | Alloc Ratio |
|----------------------------- |-------- |----------------:|--------------:|--------------:|------:|--------:|----------:|------------:|
| **ContextWithReflection**        | **10**      |        **186.5 ns** |       **1.01 ns** |       **0.95 ns** |  **1.00** |    **0.01** |         **-** |          **NA** |
| ContextWithTypeMap           | 10      |        245.1 ns |       1.65 ns |       1.54 ns |  1.31 |    0.01 |         - |          NA |
| ContextWithTypeMapFrozen     | 10      |        212.1 ns |       1.06 ns |       0.94 ns |  1.14 |    0.01 |         - |          NA |
| ContextWithTypeMapFrozenEnum | 10      |        196.5 ns |       1.35 ns |       1.20 ns |  1.05 |    0.01 |         - |          NA |
|                              |         |                 |               |               |       |         |           |             |
| **ContextWithReflection**        | **1000**    |     **21,942.1 ns** |     **230.25 ns** |     **215.38 ns** |  **1.00** |    **0.01** |         **-** |          **NA** |
| ContextWithTypeMap           | 1000    |     33,626.2 ns |     256.25 ns |     239.70 ns |  1.53 |    0.02 |         - |          NA |
| ContextWithTypeMapFrozen     | 1000    |     26,795.6 ns |     244.31 ns |     190.74 ns |  1.22 |    0.01 |         - |          NA |
| ContextWithTypeMapFrozenEnum | 1000    |     23,886.8 ns |     130.55 ns |     122.11 ns |  1.09 |    0.01 |         - |          NA |
|                              |         |                 |               |               |       |         |           |             |
| **ContextWithReflection**        | **1000000** | **30,447,303.1 ns** | **488,890.35 ns** | **457,308.33 ns** |  **1.00** |    **0.02** |         **-** |          **NA** |
| ContextWithTypeMap           | 1000000 | 37,817,560.5 ns | 489,212.84 ns | 457,609.99 ns |  1.24 |    0.02 |         - |          NA |
| ContextWithTypeMapFrozen     | 1000000 | 32,830,005.4 ns | 475,195.77 ns | 444,498.42 ns |  1.08 |    0.02 |         - |          NA |
| ContextWithTypeMapFrozenEnum | 1000000 | 31,546,625.0 ns | 393,901.54 ns | 368,455.74 ns |  1.04 |    0.02 |         - |          NA |
