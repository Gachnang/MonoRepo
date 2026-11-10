using System.Diagnostics;

namespace Gachnang.Core.Types;

/// <summary>
///     A string representing an ordering.
///     <para>
///         The format is a comma-separated list of property names. Optionally followed by " desc", other values are
///         ignored.
///     </para>
///     <para>
///         If the property or field is not found, the ordering will be ignored and not added. Is not ordering is given,
///         the default one for the requested entity will be used.
///     </para>
///     <example>"Name, Id desc"</example>
/// </summary>
[DebuggerDisplay("{Value}")]
public readonly struct OrderString
{
    /// <summary>The value of the order string.</summary>
    public string Value { get; }

    /// <summary>Initializes a new instance of the <see cref="OrderString" /> struct.</summary>
    /// <param name="value">A string representing the ordering.</param>
    public OrderString(string value)
    {
        Value = value;
    }

    /// <inheritdoc />
    public override string ToString()
    {
        return Value;
    }

    /// <summary>Implicitly converts an <see cref="OrderString" /> to a <see cref="string" />.</summary>
    /// <param name="orderString">The <see cref="OrderString" /> to convert.</param>
    public static implicit operator string(OrderString orderString)
    {
        return orderString.Value;
    }

    /// <summary>Implicitly converts a <see cref="string" /> to an <see cref="OrderString" />.</summary>
    /// <param name="orderString">The string value to convert.</param>
    public static implicit operator OrderString(string orderString)
    {
        return new(orderString);
    }

    /// <summary>Represents a single entry of the parsed order string.</summary>
    public sealed record ParsedOrderString
    {
        /// <summary>Represents a single entry of the parsed order string.</summary>
        /// <param name="ColumnName">The name of the column to order by.</param>
        /// <param name="Descending">
        ///     Indicates whether the ordering is descending. If <see langword="false" />, the ordering is
        ///     ascending.
        /// </param>
        public ParsedOrderString(string ColumnName, bool Descending)
        {
            this.ColumnName = ColumnName;
            this.Descending = Descending;
        }

        /// <summary>The name of the column to order by.</summary>
        public string ColumnName { get; init; }

        /// <summary>
        ///     Indicates whether the ordering is descending. If <see langword="false" />, the ordering is
        ///     ascending.
        /// </summary>
        public bool Descending { get; init; }

        /// <summary>
        ///    Deconstructs the <see cref="ParsedOrderString" /> into its components.
        /// </summary>
        /// <param name="columnName">
        ///     The name of the column to order by.
        /// </param>
        /// <param name="descending">
        ///     Indicates whether the ordering is descending.
        /// </param>
        public void Deconstruct(out string columnName, out bool descending)
        {
            columnName = ColumnName;
            descending = Descending;
        }
    }

    /// <summary>Parses the order string into a list of <see cref="ParsedOrderString" />.</summary>
    public List<ParsedOrderString> Parse()
    {
        return Parse(this);
    }

    /// <summary>Parses the order string into a list of <see cref="ParsedOrderString" />.</summary>
    /// <param name="orderString">The <see cref="OrderString" /> to parse.</param>
    private static List<ParsedOrderString> Parse(OrderString orderString)
    {
        // list with an initial capacity of 4, as most order strings will not exceed this
        List<ParsedOrderString> result = new(4);
        ReadOnlySpan<char> orderStringValue = orderString.Value;

        foreach (Range orderRange in orderStringValue.Split(','))
        {
            ReadOnlySpan<char> order = orderStringValue[orderRange].Trim();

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
                result.Add(new(order.ToString(), false));
            }
            else
            {
                // space found, so the columnName is before the space and the direction is after
                result.Add(
                    new(
                        order[..spaceIndex].ToString(),
                        order[(spaceIndex + 1)..].Trim().StartsWith("desc", StringComparison.OrdinalIgnoreCase)));
            }
        }

        return result;
    }
}