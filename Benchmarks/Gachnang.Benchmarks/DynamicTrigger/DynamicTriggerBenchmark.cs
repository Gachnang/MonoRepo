using System.Collections.Frozen;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using BenchmarkDotNet.Attributes;

namespace Gachnang.Benchmarks.DynamicTrigger;

/// <summary>
///     Benchmarks for creating apply triggers based on types.
///     <para>
///         This benchmark determines the performance impact of using <c>If(Entity is ISoftDelete softDelete)...</c>
///         versus a map already created based on the types so no reflection is needed during runtime (HotPaths).
///     </para>
///     <para>
///         Results show that <c>If(Entity is ISoftDelete softDelete)...</c> is always faster than using a type map and
///         also simpler to maintain.
///     </para>
/// </summary>
[SimpleJob(id: nameof(DynamicTriggerBenchmark))]
[MemoryDiagnoser]
[SuppressMessage("ReSharper", "InvalidXmlDocComment")]
[SuppressMessage(
    "ReSharper",
    "UnusedAutoPropertyAccessor.Global",
    Justification
        = "BenchmarkDotNet writes the [Params] value by reflection for each job iteration; the Setup method and the benchmark methods read Count.")]
public class DynamicTriggerBenchmark
{
    private ContextWithReflection _contextWithReflection = null!;
    private ContextWithTypeMap _contextWithTypeMap = null!;
    private ContextWithTypeMapFrozen _contextWithTypeMapFrozen = null!;
    private ContextWithTypeMapFrozenEnum _contextWithTypeMapFrozenEnum = null!;
    private List<EntityEntry> _entityEntries = null!;

    [Params(10, 1_000, 1_000_000)]
    public int Count { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        _contextWithReflection = new();
        _contextWithReflection.Initial();

        _contextWithTypeMap = new();
        _contextWithTypeMap.Initial();

        _contextWithTypeMapFrozen = new();
        _contextWithTypeMapFrozen.Initial();

        _contextWithTypeMapFrozenEnum = new();
        _contextWithTypeMapFrozenEnum.Initial();

        Random random = new(69);
        _entityEntries = Enumerable
            .Range(0, Count)
            .Select<int, EntityEntry>(_ =>
            {
                int rnd = random.Next(1, 6);
                return rnd switch
                       {
                           1 => new EntityEntry<BenchmarkEntityOne>(new()),
                           2 => new EntityEntry<BenchmarkEntityTwo>(new()),
                           3 => new EntityEntry<BenchmarkEntityThree>(new()),
                           4 => new EntityEntry<BenchmarkEntityFour>(new()),
                           5 => new EntityEntry<BenchmarkEntityFive>(new()),
                           _ => throw new InvalidOperationException("Unexpected random number."),
                       };
            })
            .ToList();
    }

    [Benchmark(Baseline = true)]
    public void ContextWithReflection()
    {
        foreach (EntityEntry entityEntry in _entityEntries)
        {
            _contextWithReflection.ApplyTriggers(entityEntry);
        }
    }

    [Benchmark]
    public void ContextWithTypeMap()
    {
        foreach (EntityEntry entityEntry in _entityEntries)
        {
            _contextWithTypeMap.ApplyTriggers(entityEntry);
        }
    }

    [Benchmark]
    public void ContextWithTypeMapFrozen()
    {
        foreach (EntityEntry entityEntry in _entityEntries)
        {
            _contextWithTypeMapFrozen.ApplyTriggers(entityEntry);
        }
    }

    [Benchmark]
    public void ContextWithTypeMapFrozenEnum()
    {
        foreach (EntityEntry entityEntry in _entityEntries)
        {
            _contextWithTypeMapFrozenEnum.ApplyTriggers(entityEntry);
        }
    }
}

public abstract class Context
{
    public virtual void Initial() { }

    public abstract void ApplyTriggers(EntityEntry entityEntry);

    internal void ApplyTriggerSoftDelete(IBenchmarkSoftDelete softDelete)
    {
        softDelete.IsDeleted = true;
    }

    internal void ApplyTriggerDeletionTime(IBenchmarkHasDeletionTime hasDeletionTime)
    {
        hasDeletionTime.DeletionTime = DateTimeOffset.UtcNow;
    }

    internal void ApplyTriggerHasConcurrencyToken(IBenchmarkHasConcurrencyToken hasConcurrencyToken)
    {
        hasConcurrencyToken.ConcurrencyToken = DateTimeOffset.UtcNow.Ticks;
    }

    internal void ApplyTriggerCreationTime(IBenchmarkHasCreationTime hasCreationTime)
    {
        hasCreationTime.CreationTime = DateTimeOffset.UtcNow;
    }
}

public sealed class ContextWithReflection : Context
{
    /// <inheritdoc />
    public override void ApplyTriggers(EntityEntry entityEntry)
    {
        if (entityEntry.Entity is IBenchmarkSoftDelete softDelete)
        {
            ApplyTriggerSoftDelete(softDelete);
        }

        if (entityEntry.Entity is IBenchmarkHasDeletionTime hasDeletionTime)
        {
            ApplyTriggerDeletionTime(hasDeletionTime);
        }

        if (entityEntry.Entity is IBenchmarkHasConcurrencyToken hasConcurrencyToken)
        {
            ApplyTriggerHasConcurrencyToken(hasConcurrencyToken);
        }

        if (entityEntry.Entity is IBenchmarkHasCreationTime hasCreationTime)
        {
            ApplyTriggerCreationTime(hasCreationTime);
        }
    }
}

public sealed class ContextWithTypeMap : Context
{
    private readonly Dictionary<Type, IReadOnlyList<Action<Context, object>>> _triggerMap = new();

    /// <inheritdoc />
    public override void Initial()
    {
        base.Initial();
        _triggerMap.Clear();
        InitialType(typeof(BenchmarkEntityOne));
        InitialType(typeof(BenchmarkEntityTwo));
        InitialType(typeof(BenchmarkEntityThree));
        InitialType(typeof(BenchmarkEntityFour));
        InitialType(typeof(BenchmarkEntityFive));
    }

    private void InitialType(Type type)
    {
        Type[] interfaces = type.GetInterfaces();
        List<Action<Context, object>> triggers = new(4);

        if (interfaces.Contains(typeof(IBenchmarkSoftDelete)))
        {
            triggers.Add(static (c, e) => c.ApplyTriggerSoftDelete((IBenchmarkSoftDelete)e));
        }

        if (interfaces.Contains(typeof(IBenchmarkHasDeletionTime)))
        {
            triggers.Add(static (c, e) => c.ApplyTriggerDeletionTime((IBenchmarkHasDeletionTime)e));
        }

        if (interfaces.Contains(typeof(IBenchmarkHasConcurrencyToken)))
        {
            triggers.Add(static (c, e) => c.ApplyTriggerHasConcurrencyToken((IBenchmarkHasConcurrencyToken)e));
        }

        if (interfaces.Contains(typeof(IBenchmarkHasCreationTime)))
        {
            triggers.Add(static (c, e) => c.ApplyTriggerCreationTime((IBenchmarkHasCreationTime)e));
        }

        triggers.TrimExcess();
        _triggerMap[type] = triggers.AsReadOnly();
    }

    /// <inheritdoc />
    public override void ApplyTriggers(EntityEntry entityEntry)
    {
        if (_triggerMap.TryGetValue(entityEntry.EntityType, out IReadOnlyList<Action<Context, object>>? triggers))
        {
            // ReSharper disable once ForCanBeConvertedToForeach
            // don't use foreach to avoid enumerator allocation
            for (int index = 0; index < triggers.Count; index++)
            {
                triggers[index](this, entityEntry.Entity);
            }
        }
    }
}

public sealed class ContextWithTypeMapFrozen : Context
{
    private IReadOnlyDictionary<Type, Action<Context, object>[]> _triggerMap = null!;

    /// <inheritdoc />
    public override void Initial()
    {
        base.Initial();

        Dictionary<Type, Action<Context, object>[]> dic = new(5)
        {
            [typeof(BenchmarkEntityOne)] = GetTriggersForType(typeof(BenchmarkEntityOne)),
            [typeof(BenchmarkEntityTwo)] = GetTriggersForType(typeof(BenchmarkEntityTwo)),
            [typeof(BenchmarkEntityThree)] = GetTriggersForType(typeof(BenchmarkEntityThree)),
            [typeof(BenchmarkEntityFour)] = GetTriggersForType(typeof(BenchmarkEntityFour)),
            [typeof(BenchmarkEntityFive)] = GetTriggersForType(typeof(BenchmarkEntityFive)),
        };

        dic.TrimExcess();
        _triggerMap = dic.ToFrozenDictionary();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private Action<Context, object>[] GetTriggersForType(Type type)
    {
        List<Action<Context, object>> triggers = new(4);

        if (type.IsAssignableTo(typeof(IBenchmarkSoftDelete)))
        {
            triggers.Add(static (c, e) => c.ApplyTriggerSoftDelete((IBenchmarkSoftDelete)e));
        }

        if (type.IsAssignableTo(typeof(IBenchmarkHasDeletionTime)))
        {
            triggers.Add(static (c, e) => c.ApplyTriggerDeletionTime((IBenchmarkHasDeletionTime)e));
        }

        if (type.IsAssignableTo(typeof(IBenchmarkHasConcurrencyToken)))
        {
            triggers.Add(static (c, e) => c.ApplyTriggerHasConcurrencyToken((IBenchmarkHasConcurrencyToken)e));
        }

        if (type.IsAssignableTo(typeof(IBenchmarkHasCreationTime)))
        {
            triggers.Add(static (c, e) => c.ApplyTriggerCreationTime((IBenchmarkHasCreationTime)e));
        }

        return triggers.ToArray();
    }

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override void ApplyTriggers(EntityEntry entityEntry)
    {
        if (_triggerMap.TryGetValue(entityEntry.EntityType, out Action<Context, object>[]? triggers))
        {
            // ReSharper disable once ForCanBeConvertedToForeach
            for (int index = 0; index < triggers.Length; index++)
            {
                triggers[index](this, entityEntry.Entity);
            }
        }
    }
}

public sealed class ContextWithTypeMapFrozenEnum : Context
{
    private IReadOnlyDictionary<Type, TriggerType> _triggerMap = null!;

    /// <inheritdoc />
    public override void Initial()
    {
        base.Initial();

        Dictionary<Type, TriggerType> dic = new(5)
        {
            [typeof(BenchmarkEntityOne)] = GetTriggersForType(typeof(BenchmarkEntityOne)),
            [typeof(BenchmarkEntityTwo)] = GetTriggersForType(typeof(BenchmarkEntityTwo)),
            [typeof(BenchmarkEntityThree)] = GetTriggersForType(typeof(BenchmarkEntityThree)),
            [typeof(BenchmarkEntityFour)] = GetTriggersForType(typeof(BenchmarkEntityFour)),
            [typeof(BenchmarkEntityFive)] = GetTriggersForType(typeof(BenchmarkEntityFive)),
        };

        dic.TrimExcess();
        _triggerMap = dic.ToFrozenDictionary();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private TriggerType GetTriggersForType(Type type)
    {
        TriggerType triggers = 0;

        if (type.IsAssignableTo(typeof(IBenchmarkSoftDelete)))
        {
            triggers |= TriggerType.SoftDelete;
        }

        if (type.IsAssignableTo(typeof(IBenchmarkHasDeletionTime)))
        {
            triggers |= TriggerType.DeletionTime;
        }

        if (type.IsAssignableTo(typeof(IBenchmarkHasConcurrencyToken)))
        {
            triggers |= TriggerType.ConcurrencyToken;
        }

        if (type.IsAssignableTo(typeof(IBenchmarkHasCreationTime)))
        {
            triggers |= TriggerType.CreationTime;
        }

        return triggers;
    }

    // Define static methods for function pointers
    private static void ApplyTriggerSoftDeletePtr(Context context, object entity)
    {
        context.ApplyTriggerSoftDelete((IBenchmarkSoftDelete)entity);
    }

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override void ApplyTriggers(EntityEntry entityEntry)
    {
        if (_triggerMap.TryGetValue(entityEntry.EntityType, out TriggerType triggerType))
        {
            if ((triggerType & TriggerType.SoftDelete) != 0)
            {
                ApplyTriggerSoftDeletePtr(this, entityEntry.Entity);
            }

            if ((triggerType & TriggerType.DeletionTime) != 0)
            {
                ApplyTriggerDeletionTime((IBenchmarkHasDeletionTime)entityEntry.Entity);
            }

            if ((triggerType & TriggerType.ConcurrencyToken) != 0)
            {
                ApplyTriggerHasConcurrencyToken((IBenchmarkHasConcurrencyToken)entityEntry.Entity);
            }

            if ((triggerType & TriggerType.CreationTime) != 0)
            {
                ApplyTriggerCreationTime((IBenchmarkHasCreationTime)entityEntry.Entity);
            }
        }
    }

    [Flags]
    private enum TriggerType
    {
        SoftDelete = 1,
        DeletionTime = 2,
        ConcurrencyToken = 4,
        CreationTime = 8,
    }
}
