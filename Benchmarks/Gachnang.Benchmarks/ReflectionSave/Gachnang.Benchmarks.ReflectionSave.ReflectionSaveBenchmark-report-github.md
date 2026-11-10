```

BenchmarkDotNet v0.14.0, Windows 11 (10.0.22631.4460/23H2/2023Update/SunValley3)
AMD Ryzen 9 5900X, 1 CPU, 24 logical and 12 physical cores
.NET SDK 9.0.201
  [Host]                  : .NET 9.0.3 (9.0.325.11113), X64 RyuJIT AVX2
  ReflectionSaveBenchmark : .NET 9.0.3 (9.0.325.11113), X64 RyuJIT AVX2

Job=ReflectionSaveBenchmark

```

| Method             | Count      |            Mean |         Error |        StdDev |    Ratio |         Gen0 |     Allocated | Alloc Ratio |
|--------------------|------------|----------------:|--------------:|--------------:|---------:|-------------:|--------------:|------------:|
| **WithReflection** | **1000**   |    **58.11 μs** |  **0.438 μs** |  **0.388 μs** | **1.00** |   **1.5869** |   **27298 B** |    **1.00** |
| WithTypeDict       | 1000       |        15.62 μs |      0.305 μs |      0.682 μs |     0.27 |       0.0305 |         704 B |        0.03 |
| WithTypeDictFrozen | 1000       |        13.75 μs |      0.267 μs |      0.274 μs |     0.24 |       0.0763 |        1496 B |        0.05 |
|                    |            |                 |               |               |          |              |               |             |
| **WithReflection** | **100000** | **5,962.43 μs** | **64.577 μs** | **60.406 μs** | **1.00** | **164.0625** | **2795681 B** |   **1.000** |
| WithTypeDict       | 100000     |     1,706.71 μs |      7.012 μs |      5.474 μs |     0.29 |            - |         707 B |       0.000 |
| WithTypeDictFrozen | 100000     |     1,768.73 μs |      6.394 μs |      5.339 μs |     0.30 |            - |        1501 B |       0.001 |
