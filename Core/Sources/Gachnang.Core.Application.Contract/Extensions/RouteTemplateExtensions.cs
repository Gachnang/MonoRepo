using System.Buffers;
using Gachnang.Core.Api;

namespace Gachnang.Core.Extensions;

/// <summary>Extensions for <see cref="RouteString" />.</summary>
public static class RouteTemplateExtensions
{
    /// <inheritdoc cref="Format(RouteString,int,System.Collections.Generic.IEnumerable{string})" />
    public static string Format(this RouteString routeString, params IEnumerable<string> values)
    {
        return routeString.Format(1024, values);
    }

#pragma warning disable MA0051 // Method is too long - Performance is more important than a few lines of code more...
    /// <summary>
    ///     Formats a route template by replacing placeholders with provided values.
    ///     <para>
    ///         For best performance it is recommended to provide an initial buffer size that is large enough to hold the
    ///         result. Normally, the default buffer size of 1024 characters will be enough for most cases, but could be a
    ///         waste of memory...
    ///     </para>
    /// </summary>
    /// <param name="routeString">Specifies the template containing placeholders to be replaced.</param>
    /// <param name="initialBufferSize">
    ///     Specifies the initial buffer size to be used for the result. The buffer will be resized
    ///     if it is not enough.
    /// </param>
    /// <param name="values">Contains the values that will replace the placeholders in the template in the right order.</param>
    /// <exception cref="FormatException">Thrown when there are unmatched braces or insufficient values for the placeholders.</exception>
    public static string Format(this RouteString routeString, int initialBufferSize, params IEnumerable<string> values)
    {
        if (initialBufferSize < routeString.BasePath.Length + 1 + routeString.Pattern.Length)
        {
            initialBufferSize = routeString.BasePath.Length + 1 + routeString.Pattern.Length;
        }

        string path = routeString;

        // now format the path with the values
        char[] result = ArrayPool<char>.Shared.Rent(initialBufferSize);
        try
        {
            int resultIndex = 0;
            bool insideBraces = false;

            using IEnumerator<string> valuesEnumerator = values.GetEnumerator();

            foreach (char character in path)
            {
                switch (character)
                {
                    case '{' when insideBraces:
                        throw new FormatException("Nested braces are not supported.");
                    case '{':
                        insideBraces = true;
                        break;
                    case '}' when !insideBraces:
                        throw new FormatException("Unmatched closing brace.");
                    case '}':
                        {
                            if (valuesEnumerator.MoveNext())
                            {
                                if (resultIndex + valuesEnumerator.Current.Length > result.Length)
                                {
                                    // Resize the buffer
                                    int newSize = result.Length * 2;
                                    while (resultIndex + valuesEnumerator.Current.Length > newSize)
                                    {
                                        newSize *= 2;
                                    }

                                    char[] newResult = ArrayPool<char>.Shared.Rent(newSize);
                                    result.AsSpan(0, resultIndex).CopyTo(newResult);
                                    ArrayPool<char>.Shared.Return(result);
                                    result = newResult;
                                }

                                valuesEnumerator.Current.AsSpan().CopyTo(result.AsSpan(resultIndex));
                                resultIndex += valuesEnumerator.Current.Length;
                            }
                            else
                            {
                                throw new FormatException("Not enough values provided for placeholders.");
                            }

                            insideBraces = false;
                            break;
                        }
                    default:
                        {
                            if (!insideBraces)
                            {
                                if (resultIndex == result.Length)
                                {
                                    // Resize the buffer
                                    char[] newResult = ArrayPool<char>.Shared.Rent(result.Length * 2);
                                    result.AsSpan(0, resultIndex).CopyTo(newResult);
                                    ArrayPool<char>.Shared.Return(result);
                                    result = newResult;
                                }

                                result[resultIndex++] = character;
                            }

                            break;
                        }
                }
            }

            if (insideBraces)
            {
                throw new FormatException("Unmatched opening brace.");
            }

            return new(result, 0, resultIndex);
        }
        finally
        {
            ArrayPool<char>.Shared.Return(result);
        }
    }
#pragma warning restore MA0051
}