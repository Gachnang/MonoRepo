using Gachnang.Core.Context;
using Gachnang.Core.Entities;

namespace Gachnang.Core.Triggers;

/// <summary>Defines a trigger for <see cref="ISoftDelete" /> and <see cref="IHasDeletionTime" />. entities.</summary>
internal sealed class DatabaseTriggerForSoftDelete : DatabaseTrigger<IDatabaseTriggerForSoftDelete>,
    IDatabaseTriggerForSoftDelete
{
    /// <summary>Initializes a new instance of the <see cref="DatabaseTriggerForSoftDelete" /> class.</summary>
    /// <param name="contextSwitch">The context switch to determine if the trigger is enabled.</param>
    public DatabaseTriggerForSoftDelete(IContextSwitch<IDatabaseTriggerForSoftDelete> contextSwitch) : base(
        contextSwitch)
    {
    }
}