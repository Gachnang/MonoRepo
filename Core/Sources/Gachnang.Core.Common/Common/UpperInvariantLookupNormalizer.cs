using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Gachnang.Core.StronglyTypedIds;

namespace Gachnang.Core.Common;

/// <summary>
///     Implements <see cref="ILookupNormalizer" /> by converting keys to their upper cased invariant culture
///     representation.
/// </summary>
internal sealed class UpperInvariantLookupNormalizer : ILookupNormalizer
{
    /// <inheritdoc />
    [return: NotNullIfNotNull(nameof(name))]
    public string? NormalizeName(string? name)
    {
        return string.IsNullOrEmpty(name) ? name : name.Normalize().ToUpperInvariant();
    }

    /// <inheritdoc />
    [return: NotNullIfNotNull(nameof(email))]
    public string? NormalizeEmail(string? email)
    {
        return NormalizeName(email);
    }

    /// <inheritdoc />
    [return: NotNullIfNotNull(nameof(cultureCode))]
    public CultureCode? NormalizeCultureCode(CultureCode? cultureCode)
    {
        if (string.IsNullOrEmpty(cultureCode?.Value))
        {
            return cultureCode;
        }

        // languagecode2 is a lowercase two-letter code as defined in ISO 639-1, optional followed by a hyphen and
        // country/regioncode2 contains a value defined in ISO 3166 and usually consists of two uppercase letters
        string normalized = cultureCode.Value.Value.Normalize();
        int positionOfHyphen = normalized.IndexOf('-');
        if (positionOfHyphen < 0)
        {
            // Only language code is present - all lower case
            return CultureCode.Parse(normalized.ToLowerInvariant(), CultureInfo.InvariantCulture);
        }

        // Both language code and country/region code are present - language part lower, region part upper
        string resultWithRegion = string.Create(
            normalized.Length,
            (Normalized: normalized, PositionOfHyphen: positionOfHyphen),
            static (dest, state) =>
            {
                for (int i = 0; i < state.PositionOfHyphen; i++)
                {
                    dest[i] = char.ToLowerInvariant(state.Normalized[i]);
                }

                for (int i = state.PositionOfHyphen; i < state.Normalized.Length; i++)
                {
                    dest[i] = char.ToUpperInvariant(state.Normalized[i]);
                }
            });

        return CultureCode.Parse(resultWithRegion, CultureInfo.InvariantCulture);
    }
}
