using System.Diagnostics.CodeAnalysis;
using Gachnang.Core.StronglyTypedIds;

namespace Gachnang.Core.Common;

/// <summary>Provides an abstraction for normalizing keys (emails/names) for lookup purposes.</summary>
public interface ILookupNormalizer
{
    /// <summary>Returns a normalized representation of the specified <paramref name="name" />.</summary>
    /// <param name="name">The key to normalize.</param>
    [return: NotNullIfNotNull(nameof(name))]
    string? NormalizeName(string? name);

    /// <summary>Returns a normalized representation of the specified <paramref name="email" />.</summary>
    /// <param name="email">The email to normalize.</param>
    [return: NotNullIfNotNull(nameof(email))]
    string? NormalizeEmail(string? email);

    /// <summary>Returns a normalized representation of the specified <paramref name="cultureCode" />.</summary>
    /// <param name="cultureCode">The cultureCode to normalize.</param>
    [return: NotNullIfNotNull(nameof(cultureCode))]
    CultureCode? NormalizeCultureCode(CultureCode? cultureCode);
}
