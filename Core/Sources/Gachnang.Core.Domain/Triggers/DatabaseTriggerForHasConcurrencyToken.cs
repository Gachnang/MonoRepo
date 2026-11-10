using Gachnang.Core.Context;
using Gachnang.Core.Entities;

namespace Gachnang.Core.Triggers;

/// <summary>Defines a trigger for <see cref="IHasConcurrencyToken" /> entities.</summary>
internal sealed class DatabaseTriggerForHasConcurrencyToken : DatabaseTrigger<IDatabaseTriggerForHasConcurrencyToken>,
    IDatabaseTriggerForHasConcurrencyToken
{
    /// <summary>Initializes a new instance of the <see cref="DatabaseTriggerForHasConcurrencyToken" /> class.</summary>
    /// <param name="contextSwitch">The context switch to determine if the trigger is enabled.</param>
    public DatabaseTriggerForHasConcurrencyToken(IContextSwitch<IDatabaseTriggerForHasConcurrencyToken> contextSwitch) :
        base(contextSwitch)
    {
    }
}