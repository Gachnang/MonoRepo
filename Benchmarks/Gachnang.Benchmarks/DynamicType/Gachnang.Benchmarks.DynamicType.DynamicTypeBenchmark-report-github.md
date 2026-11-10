```

BenchmarkDotNet v0.14.0, Windows 11 (10.0.22631.4460/23H2/2023Update/SunValley3)
AMD Ryzen 9 5900X, 1 CPU, 24 logical and 12 physical cores
.NET SDK 9.0.201
  [Host]               : .NET 9.0.3 (9.0.325.11113), X64 RyuJIT AVX2
  DynamicTypeBenchmark : .NET 9.0.3 (9.0.325.11113), X64 RyuJIT AVX2

Job=DynamicTypeBenchmark

```

| Method                      | Count    |             Mean |         Error |        StdDev |    Ratio |  RatioSD |       Gen0 |       Gen1 |   Allocated | Alloc Ratio |
|-----------------------------|----------|-----------------:|--------------:|--------------:|---------:|---------:|-----------:|-----------:|------------:|------------:|
| **NonDynamic**              | **1**    |     **29.52 ns** |  **0.616 ns** |  **0.632 ns** | **1.00** | **0.03** | **0.0105** |      **-** |   **176 B** |    **1.00** |
| DynamicType_ConstructorInfo | 1        |         56.12 ns |      0.460 ns |      0.384 ns |     1.90 |     0.04 |     0.0162 |          - |       272 B |        1.55 |
| DynamicType_Delegate        | 1        |         39.79 ns |      0.168 ns |      0.157 ns |     1.35 |     0.03 |     0.0143 |          - |       240 B |        1.36 |
|                             |          |                  |               |               |          |          |            |            |             |             |
| **NonDynamic**              | **100**  |    **801.40 ns** | **15.703 ns** | **17.454 ns** | **1.00** | **0.03** | **0.1993** | **0.0048** |  **3344 B** |    **1.00** |
| DynamicType_ConstructorInfo | 100      |      2,012.04 ns |     30.070 ns |     28.128 ns |     2.51 |     0.06 |     0.3929 |     0.0076 |      6608 B |        1.98 |
| DynamicType_Delegate        | 100      |        825.25 ns |     16.964 ns |     24.329 ns |     1.03 |     0.04 |     0.2031 |     0.0048 |      3408 B |        1.02 |
|                             |          |                  |               |               |          |          |            |            |             |             |
| **NonDynamic**              | **1000** | **10,412.17 ns** | **65.947 ns** | **58.460 ns** | **1.00** | **0.01** | **3.2501** | **1.0681** | **54544 B** |    **1.00** |
| DynamicType_ConstructorInfo | 1000     |     22,867.30 ns |    249.571 ns |    233.449 ns |     2.20 |     0.02 |     5.1575 |     1.7090 |     86608 B |        1.59 |
| DynamicType_Delegate        | 1000     |     10,813.98 ns |    214.870 ns |    271.742 ns |     1.04 |     0.03 |     3.2501 |     1.0681 |     54608 B |        1.00 |
