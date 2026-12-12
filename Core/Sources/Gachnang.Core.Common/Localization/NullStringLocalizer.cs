using Microsoft.Extensions.Localization;

namespace Gachnang.Core.Localization;

internal class NullStringLocalizer : IStringLocalizer
{
    /// <inheritdoc />
    public LocalizedString this[string name] => new(name, name, true);

    /// <inheritdoc />
    public LocalizedString this[string name, params object[] arguments] => new(name, name, true);

    /// <inheritdoc />
    public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures)
    {
        return [];
    }
}

internal sealed class NullStringLocalizer<TResource> : NullStringLocalizer, IStringLocalizer<TResource>;
