namespace Gachnang.Core.Api.Extensions;

/// <summary>Provides extension methods for the <see cref="ApiAudience" /> enumeration.</summary>
public static class ApiAudienceExtensions
{
    /// <summary>
    ///     Converts the specified <see cref="ApiAudience" /> value to its string representation.
    ///     <para>Is faster than <c>audience.ToString()</c> because it does not utilize <c>enum.ToString()</c>.</para>
    /// </summary>
    /// <param name="audience">The <see cref="ApiAudience" /> value to convert.</param>
    /// <exception cref="ArgumentOutOfRangeException">
    ///     Thrown if the <paramref name="audience" /> value is not a valid
    ///     <see cref="ApiAudience" /> enumeration value.
    /// </exception>
    public static string ToStringFast(this ApiAudience audience)
    {
        return audience switch
               {
                   ApiAudience.Public  => nameof(ApiAudience.Public),
                   ApiAudience.Private => nameof(ApiAudience.Private),
                   _                   => throw new ArgumentOutOfRangeException(nameof(audience), audience, null),
               };
    }

    /// <summary>Tries to parse the specified string to an <see cref="ApiAudience" /> value in a fast, case-insensitive way.</summary>
    /// <param name="value">The string value to parse.</param>
    /// <param name="audience">
    ///     When this method returns, contains the parsed <see cref="ApiAudience" /> value if successful;
    ///     otherwise, the default value.
    /// </param>
    /// <returns><see langword="true" /> if parsing succeeded; otherwise, <see langword="false" />.</returns>
    public static bool TryParseFast(string value, out ApiAudience audience)
    {
        if (value.Length == nameof(ApiAudience.Public).Length &&
            value.Equals(nameof(ApiAudience.Public), StringComparison.OrdinalIgnoreCase))
        {
            audience = ApiAudience.Public;
            return true;
        }

        if (value.Length == nameof(ApiAudience.Private).Length &&
            value.Equals(nameof(ApiAudience.Private), StringComparison.OrdinalIgnoreCase))
        {
            audience = ApiAudience.Private;
            return true;
        }

        audience = default(ApiAudience);
        return false;
    }
}
