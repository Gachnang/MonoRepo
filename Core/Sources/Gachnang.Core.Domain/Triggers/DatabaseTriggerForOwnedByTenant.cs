using Gachnang.Core.Context;
using Gachnang.Core.Entities;

namespace Gachnang.Core.Triggers;

/// <summary>Defines a trigger for <see cref="IOwnedByTenant" /> entities.</summary>
internal sealed class DatabaseTriggerForOwnedByTenant : DatabaseTrigger<IDatabaseTriggerForOwnedByTenant>,
    IDatabaseTriggerForOwnedByTenant
{
    /// <summary>Initializes a new instance of <see cref="DatabaseTriggerForOwnedByTenant" />.</summary>
    /// <param name="contextSwitch">The context switch to determine if the trigger is enabled.</param>
    public DatabaseTriggerForOwnedByTenant(IContextSwitch<IDatabaseTriggerForOwnedByTenant> contextSwitch) : base(
        contextSwitch)
    {
    }
}