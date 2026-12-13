using System.Collections.Frozen;
using BenchmarkDotNet.Attributes;

namespace Gachnang.Benchmarks.ReflectionSave;

/// <summary>
///     Benchmarks for checking interfaces using reflection.
///     <para>
///         This benchmark shows that reflection is still expensive. Saving the interfaces in a dictionary is five times
///         faster and uses a small fraction of memory in comparison to reflection. Reflection should be avoided and
///         otherwise only done once at startup and cached when needed later on.
///     </para>
/// </summary>
[SimpleJob(id: nameof(ReflectionSaveBenchmark))]
[MemoryDiagnoser]
public class ReflectionSaveBenchmark
{
    public IReadOnlyList<object> Objects { get; set; } = null!;

    [Params(1_000, 100_000)]
    // ReSharper disable once UnusedAutoPropertyAccessor.Global
    public int Count { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        Random random = new(42);
        Objects = Enumerable
            .Range(0, Count)
            .Select<int, object>(_ =>
            {
                switch (random.Next(1, 5))
                {
                    case 1:
                        return new TestTypeOne();
                    case 2:
                        return new TestTypeTwo();
                    case 3:
                        return new TestTypeThree();
                    case 4:
                        return new TestTypeFour();
                    case 5:
                        return new TestTypeFive();
                    default:
                        throw new InvalidOperationException();
                }
            })
            .ToList();
    }

    [Benchmark(Baseline = true)]
    public void WithReflection()
    {
        int _ = Objects.Sum(WithReflection);
    }

    private static int WithReflection(object o)
    {
        int hitCount = 0;

        Type[] interfaces = o.GetType().GetInterfaces();
        if (interfaces.Contains(typeof(ITestInterfaceOne)))
        {
            hitCount++;
        }

        if (interfaces.Contains(typeof(ITestInterfaceTwo)))
        {
            hitCount++;
        }

        if (interfaces.Contains(typeof(ITestInterfaceThree)))
        {
            hitCount++;
        }

        if (interfaces.Contains(typeof(ITestInterfaceFour)))
        {
            hitCount++;
        }

        if (interfaces.Contains(typeof(ITestInterfaceFive)))
        {
            hitCount++;
        }

        return hitCount;
    }

    [Benchmark]
    public void WithTypeDict()
    {
        Dictionary<Type, TestInterfaces> dict = new();
        int _ = Objects.Sum(o => WithTypeDict(dict, o));
    }

    private static int WithTypeDict(Dictionary<Type, TestInterfaces> dict, object o)
    {
        if (!dict.TryGetValue(o.GetType(), out TestInterfaces interfaces))
        {
            interfaces = 0;
            Type[] interfacesRef = o.GetType().GetInterfaces();

            if (interfacesRef.Contains(typeof(ITestInterfaceOne)))
            {
                interfaces |= TestInterfaces.ITestInterfaceOne;
            }

            if (interfacesRef.Contains(typeof(ITestInterfaceTwo)))
            {
                interfaces |= TestInterfaces.ITestInterfaceTwo;
            }

            if (interfacesRef.Contains(typeof(ITestInterfaceThree)))
            {
                interfaces |= TestInterfaces.ITestInterfaceThree;
            }

            if (interfacesRef.Contains(typeof(ITestInterfaceFour)))
            {
                interfaces |= TestInterfaces.ITestInterfaceFour;
            }

            if (interfacesRef.Contains(typeof(ITestInterfaceFive)))
            {
                interfaces |= TestInterfaces.ITestInterfaceFive;
            }

            dict.TryAdd(o.GetType(), interfaces);
        }

        int hitCount = 0;
        if ((interfaces & TestInterfaces.ITestInterfaceOne) != 0)
        {
            hitCount++;
        }

        if ((interfaces & TestInterfaces.ITestInterfaceTwo) != 0)
        {
            hitCount++;
        }

        if ((interfaces & TestInterfaces.ITestInterfaceThree) != 0)
        {
            hitCount++;
        }

        if ((interfaces & TestInterfaces.ITestInterfaceFour) != 0)
        {
            hitCount++;
        }

        if ((interfaces & TestInterfaces.ITestInterfaceFive) != 0)
        {
            hitCount++;
        }

        return hitCount;
    }

    [Benchmark]
    public void WithTypeDictFrozen()
    {
        FrozenDictionary<Type, TestInterfaces> dict = CreateFrozenDictionary();
        int _ = Objects.Sum(o => WithTypeDictFrozen(dict, o));
    }

    private static FrozenDictionary<Type, TestInterfaces> CreateFrozenDictionary()
    {
        Dictionary<Type, TestInterfaces> dict = new();
        foreach (Type t in (Type[])
                 [
                     typeof(TestTypeOne), typeof(TestTypeTwo), typeof(TestTypeThree),
                     typeof(TestTypeFour), typeof(TestTypeFive),
                 ])
        {
            TestInterfaces interfaces = 0;
            Type[] interfacesRef = t.GetInterfaces();
            if (interfacesRef.Contains(typeof(ITestInterfaceOne)))
            {
                interfaces |= TestInterfaces.ITestInterfaceOne;
            }

            if (interfacesRef.Contains(typeof(ITestInterfaceTwo)))
            {
                interfaces |= TestInterfaces.ITestInterfaceTwo;
            }

            if (interfacesRef.Contains(typeof(ITestInterfaceThree)))
            {
                interfaces |= TestInterfaces.ITestInterfaceThree;
            }

            if (interfacesRef.Contains(typeof(ITestInterfaceFour)))
            {
                interfaces |= TestInterfaces.ITestInterfaceFour;
            }

            if (interfacesRef.Contains(typeof(ITestInterfaceFive)))
            {
                interfaces |= TestInterfaces.ITestInterfaceFive;
            }

            dict[t] = interfaces;
        }

        return dict.ToFrozenDictionary();
    }

    private static int WithTypeDictFrozen(FrozenDictionary<Type, TestInterfaces> dict, object o)
    {
        if (!dict.TryGetValue(o.GetType(), out TestInterfaces interfaces))
        {
            return 0;
        }

        int hitCount = 0;
        if ((interfaces & TestInterfaces.ITestInterfaceOne) != 0)
        {
            hitCount++;
        }

        if ((interfaces & TestInterfaces.ITestInterfaceTwo) != 0)
        {
            hitCount++;
        }

        if ((interfaces & TestInterfaces.ITestInterfaceThree) != 0)
        {
            hitCount++;
        }

        if ((interfaces & TestInterfaces.ITestInterfaceFour) != 0)
        {
            hitCount++;
        }

        if ((interfaces & TestInterfaces.ITestInterfaceFive) != 0)
        {
            hitCount++;
        }

        return hitCount;
    }
}
