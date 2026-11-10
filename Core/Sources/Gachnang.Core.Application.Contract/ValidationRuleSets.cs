using FluentValidation.Internal;

namespace Gachnang.Core;

/// <summary>Defines the validation rule sets for the application.</summary>
public static class ValidationRuleSets
{
    /// <summary>Defines the validation rule set for asking server for some validation or for the server side itself.</summary>
    public const string Server = nameof(Server);

    /// <summary>
    ///     Action to include the rules without a rule set and the <see cref="Server" /> rule set in validation options.
    /// </summary>
    public static void ValidationStrategyIncludingRuleSetServer<TInstance>(ValidationStrategy<TInstance> options)
    {
        // without this the rules defined outside of any rule set would be silently dropped on the server
        options.IncludeRulesNotInRuleSet();
        options.IncludeRuleSets(Server);
    }
}