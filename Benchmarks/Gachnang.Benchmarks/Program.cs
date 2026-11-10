using BenchmarkDotNet.Configs;
using BenchmarkDotNet.Running;

namespace Gachnang.Benchmarks;

internal class Program
{
    public static void Main(string[] args)
    {
        BenchmarkSwitcher
            .FromAssembly(typeof(Program).Assembly)
            .Run(
                args
#if DEBUG
                ,
                new DebugInProcessConfig()
#endif
            );
    }
}