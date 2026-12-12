using System.Text;

namespace Gachnang.Core.Api.EndpointGeneration.Extensions;

/// <summary>Text-processing helpers used when normalizing generated documentation.</summary>
internal static class StringExtensions
{
    /// <summary>Trims whitespace from each line of text while preserving relative indentation.</summary>
    /// <param name="text">The text to trim.</param>
    /// <param name="indent">Optional indentation to apply.</param>
    /// <returns>The trimmed text with preserved indentation structure.</returns>
    public static string TrimEachLine(this string text, string indent = "")
    {
        int minLeadingWhitespace = int.MaxValue;
        List<string> lines = text.ReadLines().ToList();
        foreach (string line in lines)
        {
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            int leadingWhitespace = 0;
            while (leadingWhitespace < line.Length && char.IsWhiteSpace(line[leadingWhitespace]))
            {
                leadingWhitespace++;
            }

            minLeadingWhitespace = Math.Min(minLeadingWhitespace, leadingWhitespace);
        }

        StringBuilder builder = new();

        // Trim leading empty lines
        bool trimStart = true;

        bool firstLine = true;

        foreach (string line in lines)
        {
            if (trimStart && string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            if (firstLine)
            {
                firstLine = false;
            }
            else
            {
                builder.Append(indent);
            }

            if (string.IsNullOrWhiteSpace(line))
            {
                // A platform-independent line break keeps generated output stable across operating systems.
                builder.Append('\n');
                continue;
            }

            trimStart = false;
            builder.Append(line.Substring(minLeadingWhitespace)).Append('\n');
        }

        return builder.ToString().TrimEnd();
    }

    /// <summary>Splits the given text into lines.</summary>
    internal static IEnumerable<string> ReadLines(this string text)
    {
        using StringReader sr = new(text);
        while (sr.ReadLine() is { } line)
        {
            yield return line;
        }
    }
}
