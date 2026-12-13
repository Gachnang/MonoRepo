using Gachnang.Core.Localization;
using StronglyTypedIds;

namespace Gachnang.Core.StronglyTypedIds;

/// <summary>
///     Defines the identifier of a language.
///     <para>
///         languagecode2 is a lowercase two-letter code as defined in ISO 639-1, optional followed by a hyphen and
///         country/regioncode2 contains a value defined in ISO 3166 and usually consists of two uppercase letters.
///     </para>
/// </summary>
[StronglyTypedId(Template.String)]
public readonly partial struct CultureCode
{
    /// <summary>Represents the German language identifier <see cref="LocalizationConsts.CultureCodeDe" />.</summary>
    public static readonly CultureCode De = new(LocalizationConsts.CultureCodeDe);

    /// <summary>Represents the Italian language identifier <see cref="LocalizationConsts.CultureCodeIt" />.</summary>
    public static readonly CultureCode It = new(LocalizationConsts.CultureCodeIt);

    /// <summary>Represents the French language identifier <see cref="LocalizationConsts.CultureCodeFr" />.</summary>
    public static readonly CultureCode Fr = new(LocalizationConsts.CultureCodeFr);

    /// <summary>Represents the English language identifier <see cref="LocalizationConsts.CultureCodeEn" />.</summary>
    public static readonly CultureCode En = new(LocalizationConsts.CultureCodeEn);
}
