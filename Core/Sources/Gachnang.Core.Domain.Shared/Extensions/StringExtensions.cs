namespace Gachnang.Core.Extensions;

/// <summary>Extensions for <see cref="string" />.</summary>
public static class StringExtensions
{
    /// <summary>Lowercases the first letter of the given string.</summary>
    public static string LowercaseFirstLetter(this string input)
    {
        if (string.IsNullOrEmpty(input) || char.IsLower(input, 0))
        {
            return input;
        }

        return char.ToLowerInvariant(input[0]) + input[1..];
    }
}
