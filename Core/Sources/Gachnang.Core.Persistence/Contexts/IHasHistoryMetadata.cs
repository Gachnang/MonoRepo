using System.Reflection.Emit;

namespace Gachnang.Core.Contexts;

/// <summary>Represents metadata for entities with history tracking.</summary>
public interface IHasHistoryMetadata
{
    /// <summary>Gets the <see cref="ModuleBuilder" /> where all the dynamic types for history are created.</summary>
    ModuleBuilder ModuleBuilder { get; }

    /// <summary>Provides access to the assembly builder used to create dynamic assemblies.</summary>
    AssemblyBuilder AssemblyBuilder { get; }
}
