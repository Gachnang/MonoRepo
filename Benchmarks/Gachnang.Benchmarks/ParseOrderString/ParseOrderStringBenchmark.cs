using BenchmarkDotNet.Attributes;
using Gachnang.Benchmarks.ReflectionSave;

namespace Gachnang.Benchmarks.ParseOrderString;

/// <summary>
///     Benchmarks for parsing order strings.
///     <para>
///         The order string is a comma-separated list of column names and directions. It is used in
///         <c>Gachnang.Core.Types.OrderString</c> and <c>Gachnang.Core.Extensions.QueryableExtensions.OrderBy&lt;TSource&gt;</c> to
///         parse a requested order.
///     </para>
/// </summary>
[SimpleJob(id: nameof(ReflectionSaveBenchmark))]
[MemoryDiagnoser]
public class ParseOrderStringBenchmark
{
    private const string OrderString = "Column1, Column2 desc, Column3, Column4 desc, Column5 Ignore,,,Column6,,,";

    private static readonly (string ColumnName, bool Descending)[] Validate =
    [
        ("Column1", false),
        ("Column2", true),
        ("Column3", false),
        ("Column4", true),
        ("Column5", false),
        ("Column6", false),
    ];

    [GlobalSetup]
    public void Setup()
    {
        ValidateResult(ParseOrderString(OrderString).ToList());
        ValidateResult(ParseOrderSpan(OrderString).ToList());
    }

    [Benchmark(Baseline = true)]
    public void WithString()
    {
        _ = ParseOrderString(OrderString).ToList();
    }

    private static IEnumerable<(string ColumnName, bool Descending)> ParseOrderString(string orderString)
    {
        const StringSplitOptions stringSplitOptions =
            StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries;

        foreach (string order in orderString.Split(',', stringSplitOptions))
        {
            string[] parts = order.Split(' ', stringSplitOptions);

            yield return (parts[0], parts.Length > 1 && parts[1].Equals("desc", StringComparison.OrdinalIgnoreCase));
        }
    }

    [Benchmark]
    public void WithSpan()
    {
        _ = ParseOrderSpan(OrderString).ToList();
    }

    private static IEnumerable<(string ColumnName, bool Descending)> ParseOrderSpan(ReadOnlySpan<char> orderString)
    {
        // linked list of orderings
        IEnumerable<(string ColumnName, bool Descending)> result = [];
        foreach (Range orderRange in orderString.Split(','))
        {
            ReadOnlySpan<char> order = orderString[orderRange].Trim();

            if (order.Length == 0)
            {
                // empty order, continue
                continue;
            }

            // get until the first space
            int spaceIndex = order.IndexOf(' ');
            if (spaceIndex == -1)
            {
                // no space, so the whole order is the columnName, no direction
                result = result.Append((order.ToString(), false));
            }
            else
            {
                // space found, so the columnName is before the space and the direction is after
                result = result.Append(
                    (order[..spaceIndex].ToString(),
                        order[(spaceIndex + 1)..].Trim().StartsWith("desc", StringComparison.OrdinalIgnoreCase)));
            }
        }

        return result;
    }

    private static void ValidateResult(List<(string ColumnName, bool Descending)> result)
    {
        if (result.Count != Validate.Length)
        {
            throw new InvalidOperationException("Validation failed: result count does not match expected count.");
        }

        for (int i = 0; i < result.Count; i++)
        {
            if (result[i] != Validate[i])
            {
                throw new InvalidOperationException(
                    $"Validation failed: result at index {i} does not match expected value.");
            }
        }
    }
}