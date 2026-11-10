using Gachnang.Core.Context;
using Gachnang.Core.Entities;

namespace Gachnang.Core.Triggers;

/// <summary>Defines a trigger for <see cref="IHasDeleter" /> entities.</summary>
internal sealed class DatabaseTriggerForHasDeleter : DatabaseTrigger<IDatabaseTriggerForHasDeleter>,
    IDatabaseTriggerForHasDeleter
{
    /// <summary>Initializes a new instance of <see cref="DatabaseTriggerForHasDeleter" />.</summary>
    /// <param name="contextSwitch">The context switch to determine if the trigger is enabled.</param>
    public DatabaseTriggerForHasDeleter(IContextSwitch<IDatabaseTriggerForHasDeleter> contextSwitch) : base(
        contextSwitch)
    {
    }
}