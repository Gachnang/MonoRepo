using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Linq.Expressions;
using System.Reflection;
using System.Reflection.Emit;
using BenchmarkDotNet.Attributes;

namespace Gachnang.Benchmarks.DynamicType;

/// <summary>
///     Benchmarks for creating dynamic types.
///     <para>
///         A dynamic type is a type created at runtime using <see cref="System.Reflection.Emit" />. It is used to create
///         <see cref="Gachnang.Core.Entities.IHistoryEntry{TKey}" /> inside
///         <see cref="Gachnang.Core.Entities.HasHistoryHelper.CreateHistoryEntryType" /> to allow creation of entities for
///         history tracking.
///     </para>
///     <para>
///         This benchmark determines the performance impact of using dynamic types. The performance impact is about 1%
///         when we use <see cref="DynamicType_Delegate" /> and over 100% when we use
///         <see cref="DynamicType_ConstructorInfo" /> in comparison to <see cref="NonDynamicType" />. The memory impact is
///         about 60 bytes in summary for <see cref="DynamicType_Delegate" /> regardless of the number of objects created.
///     </para>
///     <para>
///         Results show that <see cref="DynamicType_Delegate" /> could be used in production code without impact on
///         performance and memory.
///     </para>
/// </summary>
[SimpleJob(id: nameof(DynamicTypeBenchmark))]
[MemoryDiagnoser]
[SuppressMessage("ReSharper", "InvalidXmlDocComment")]
[SuppressMessage(
    "ReSharper",
    "UnusedAutoPropertyAccessor.Global",
    Justification
        = "BenchmarkDotNet writes the [Params] value by reflection for each job iteration; the Setup method and the benchmark methods read Count.")]
public class DynamicTypeBenchmark
{
    private ConstructorInfo _dynamicTypeConstructor = null!;
    private Func<string, IDynamicTypeInterface> _dynamicTypeDelegate = null!;

    // ReSharper disable once UnusedAutoPropertyAccessor.Local
    private IReadOnlyList<IDynamicTypeInterface> Objects { get; set; } = null!;

    [Params(1, 100, 1_000)]
    public int Count { get; set; }

    /// <summary>Creates <see cref="NonDynamicType" /> but dynamically.</summary>
    /// <returns>The created <see cref="Type" /> and its <see cref="ConstructorInfo" />.</returns>
    private static (Type, ConstructorInfo) CreateDynamicType()
    {
        ModuleBuilder moduleBuilder = AssemblyBuilder
            .DefineDynamicAssembly(new("DynamicAssembly"), AssemblyBuilderAccess.Run)
            .DefineDynamicModule("MainModule");

        // Define a new type that implements IHistoryEntry<TKey, THistoryAction>
        TypeBuilder typeBuilder = moduleBuilder.DefineType(
            "DynamicType",
            TypeAttributes.Public | TypeAttributes.Class | TypeAttributes.Sealed,
            null,
            [typeof(IDynamicTypeInterface)]);

        // Define property
        FieldBuilder fieldBuilder = typeBuilder.DefineField(
            $"_{nameof(IDynamicTypeInterface.Name).ToLower(CultureInfo.InvariantCulture)}",
            typeof(string),
            FieldAttributes.Private);

        PropertyBuilder propertyBuilder = typeBuilder.DefineProperty(
            nameof(IDynamicTypeInterface.Name),
            PropertyAttributes.HasDefault,
            typeof(string),
            null);

        MethodBuilder getMethodBuilder = typeBuilder.DefineMethod(
            $"get_{nameof(IDynamicTypeInterface.Name)}",
            MethodAttributes.Public |
            MethodAttributes.SpecialName |
            MethodAttributes.HideBySig |
            MethodAttributes.Virtual,
            typeof(string),
            Type.EmptyTypes);

        ILGenerator getIl = getMethodBuilder.GetILGenerator();
        getIl.Emit(OpCodes.Ldarg_0);
        getIl.Emit(OpCodes.Ldfld, fieldBuilder);
        getIl.Emit(OpCodes.Ret);

        MethodBuilder setMethodBuilder = typeBuilder.DefineMethod(
            $"set_{nameof(IDynamicTypeInterface.Name)}",
            MethodAttributes.Public |
            MethodAttributes.SpecialName |
            MethodAttributes.HideBySig |
            MethodAttributes.Virtual,
            null,
            [typeof(string)]);

        ILGenerator setIl = setMethodBuilder.GetILGenerator();
        setIl.Emit(OpCodes.Ldarg_0);
        setIl.Emit(OpCodes.Ldarg_1);
        setIl.Emit(OpCodes.Stfld, fieldBuilder);
        setIl.Emit(OpCodes.Ret);

        propertyBuilder.SetGetMethod(getMethodBuilder);
        propertyBuilder.SetSetMethod(setMethodBuilder);

        // parameterized constructor
        ConstructorBuilder constructorBuilder = typeBuilder.DefineConstructor(
            MethodAttributes.Public,
            CallingConventions.Standard,
            [
                fieldBuilder.FieldType,
            ]);

        ILGenerator il = constructorBuilder.GetILGenerator();
        il.Emit(OpCodes.Ldarg_0);
        il.Emit(OpCodes.Ldarg_1);
        il.Emit(OpCodes.Stfld, fieldBuilder);
        il.Emit(OpCodes.Ret);

        Type type = typeBuilder.CreateType();
        return (type, type.GetConstructor([typeof(string)])!);
    }

    /// <summary>Creates a delegate that can be used to create an instance of the dynamic type.</summary>
    /// <param name="ctor">The <see cref="ConstructorInfo" /> of the dynamic type.</param>
    private static Func<string, IDynamicTypeInterface> BuildConstructorDelegate(ConstructorInfo ctor)
    {
        // Create a lambda like: (string value) => (IDynamicTypeInterface)new DynamicType(value)
        ParameterExpression param = Expression.Parameter(typeof(string), "value");
        NewExpression newExp = Expression.New(ctor, param);
        Expression<Func<string, IDynamicTypeInterface>> lambda
            = Expression.Lambda<Func<string, IDynamicTypeInterface>>(newExp, param);

        return lambda.Compile();
    }

    [GlobalSetup]
    public void Setup()
    {
        (Type _, _dynamicTypeConstructor) = CreateDynamicType();
        _dynamicTypeDelegate = BuildConstructorDelegate(_dynamicTypeConstructor);
    }

    [Benchmark(Baseline = true)]
    public void NonDynamic()
    {
        Objects = Enumerable
            .Range(0, Count)
            .Select<int, IDynamicTypeInterface>(index => new NonDynamicType(index.ToString()))
            .ToList();
    }

    [Benchmark]
    public void DynamicType_ConstructorInfo()
    {
        Objects = Enumerable
            .Range(0, Count)
            .Select(index => (_dynamicTypeConstructor.Invoke([index.ToString()]) as IDynamicTypeInterface)!)
            .ToList();
    }

    [Benchmark]
    public void DynamicType_Delegate()
    {
        Objects = Enumerable.Range(0, Count).Select(index => _dynamicTypeDelegate(index.ToString())).ToList();
    }

    public interface IDynamicTypeInterface
    {
        string Name { get; set; }
    }

    public sealed class NonDynamicType : IDynamicTypeInterface
    {
        public NonDynamicType(string name)
        {
            Name = name;
        }

        public string Name { get; set; }
    }
}
