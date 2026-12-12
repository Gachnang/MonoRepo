using Gachnang.Core.StronglyTypedIds;

namespace Gachnang.Core.Localization;

/// <summary>Represents a Translation of an <see cref="IMultiLingualObject{TTranslation}" />.</summary>
public interface IObjectTranslation
{
    /// <summary>
    ///     Gets or sets the language of this translation.
    ///     <para>
    ///         Should be in the format languagecode2 (ISO-639-1) and only more specific when needed (languagecode2-country
    ///         or languagecode2-country/region). While searching for translations, the most specific language is searched
    ///         first and then the more general / parent ones.
    ///     </para>
    /// </summary>
    CultureCode CultureCode { get; set; }
}
