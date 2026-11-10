using Gachnang.Core.Context;
using Gachnang.Core.Entities;

namespace Gachnang.Core.Triggers;

/// <summary>Defines a trigger for <see cref="IOwnedByUser" /> entities.</summary>
internal sealed class DatabaseTriggerForOwnedByUser : DatabaseTrigger<IDatabaseTriggerForOwnedByUser>,
    IDatabaseTriggerForOwnedByUser
{
    /// <summary>Initializes a new instance of <see cref="DatabaseTriggerForOwnedByUser" />.</summary>
    /// <param name="contextSwitch">The context switch to determine if the trigger is enabled.</param>
    public DatabaseTriggerForOwnedByUser(IContextSwitch<IDatabaseTriggerForOwnedByUser> contextSwitch) : base(
        contextSwitch)
    {
    }
}