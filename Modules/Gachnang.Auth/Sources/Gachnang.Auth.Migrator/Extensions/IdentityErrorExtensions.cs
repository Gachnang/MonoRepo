using Microsoft.AspNetCore.Identity;

namespace Gachnang.Auth.Extensions;

/// <summary>Extension methods for working with <see cref="IdentityError" /> instances.</summary>
public static class IdentityErrorExtensions
{
    /// <summary>Parses a collection of <see cref="IdentityError" /> instances into a single string representation.</summary>
    public static string ParseToString<TIdentityError>(this IEnumerable<TIdentityError> errors)
        where TIdentityError : IdentityError
    {
        return string.Join(
            ", ",
            errors.Select(e => $"{{{nameof(e.Code)}: \"{e.Code}\", {nameof(e.Description)}: \"{e.Description}\"}}"));
    }
}
