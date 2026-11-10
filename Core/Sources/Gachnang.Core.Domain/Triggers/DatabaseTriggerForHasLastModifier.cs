using Gachnang.Core.Context;
using Gachnang.Core.Entities;

namespace Gachnang.Core.Triggers;

/// <summary>Defines a trigger for <see cref="IHasLastModifier" /> entities.</summary>
internal sealed class DatabaseTriggerForHasLastModifier : DatabaseTrigger<IDatabaseTriggerForHasLastModifier>,
    IDatabaseTriggerForHasLastModifier
{
    /// <summary>Initializes a new instance of <see cref="DatabaseTriggerForHasDeleter" />.</summary>
    /// <param name="contextSwitch">The context switch to determine if the trigger is enabled.</param>
    public DatabaseTriggerForHasLastModifier(IContextSwitch<IDatabaseTriggerForHasLastModifier> contextSwitch) : base(
        contextSwitch)
    {
    }
}