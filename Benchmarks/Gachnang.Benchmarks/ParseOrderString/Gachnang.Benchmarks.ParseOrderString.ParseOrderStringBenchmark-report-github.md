```

BenchmarkDotNet v0.14.0, Windows 11 (10.0.22631.4460/23H2/2023Update/SunValley3)
AMD Ryzen 9 5900X, 1 CPU, 24 logical and 12 physical cores
.NET SDK 9.0.202
  [Host]                  : .NET 9.0.3 (9.0.325.11113), X64 RyuJIT AVX2
  ReflectionSaveBenchmark : .NET 9.0.3 (9.0.325.11113), X64 RyuJIT AVX2

Job=ReflectionSaveBenchmark

```

| Method     |     Mean |   Error |   StdDev | Ratio | RatioSD |   Gen0 | Allocated | Alloc Ratio |
|------------|---------:|--------:|---------:|------:|--------:|-------:|----------:|------------:|
| WithString | 407.8 ns | 8.14 ns | 17.88 ns |  1.00 |    0.06 | 0.0739 |   1.21 KB |        1.00 |
| WithSpan   | 245.1 ns | 4.89 ns |  8.82 ns |  0.60 |    0.03 | 0.0687 |   1.13 KB |        0.93 |
