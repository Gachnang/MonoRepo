using System.Text;

namespace Gachnang.Core.Common;

/// <summary>Extension methods for string manipulation.</summary>
public static class StringExtensions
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

        // Apply indentation to all lines except the first,
        // since the first new line in <pre></code> is significant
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
                builder.AppendLine();
                continue;
            }

            trimStart = false;
            builder.AppendLine(line.Substring(minLeadingWhitespace));
        }

        return builder.ToString().TrimEnd();
    }

    private static IEnumerable<string> ReadLines(this string text)
    {
        using StringReader sr = new(text);
        while (sr.ReadLine() is { } line)
        {
            yield return line;
        }
    }
}
