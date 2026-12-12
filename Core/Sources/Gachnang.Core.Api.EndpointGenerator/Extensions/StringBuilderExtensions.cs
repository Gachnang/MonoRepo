using System.Runtime.CompilerServices;
using System.Text;

namespace Gachnang.Core.Api.EndpointGeneration.Extensions;

/// <summary>Defines extension methods for <see cref="StringBuilder" />.</summary>
internal static class StringBuilderExtensions
{
    /// <summary>Holds weak references to <see cref="StringBuilder" />>.</summary>
    private static readonly ConditionalWeakTable<StringBuilder, StringBuilderData> StringBuilderWeakReference = new();

    extension(StringBuilder stringBuilder)
    {
        /// <summary>The current indentation depth for the <see cref="StringBuilder" />.</summary>
        public int IndentationDepth
        {
            get => StringBuilderWeakReference.GetOrCreateValue(stringBuilder).IndentationDepth;
            set => StringBuilderWeakReference.GetOrCreateValue(stringBuilder).IndentationDepth = value;
        }

        /// <summary>The current indentation value for the <see cref="StringBuilder" />.</summary>
        public char IndentationCharacter
        {
            get => StringBuilderWeakReference.GetOrCreateValue(stringBuilder).IndentationCharacter;
            set => StringBuilderWeakReference.GetOrCreateValue(stringBuilder).IndentationCharacter = value;
        }

        /// <summary>Increases the indentation depth for the <see cref="StringBuilder" />.</summary>
        /// <returns>A reference to this instance after the append operation has completed.</returns>
        public StringBuilder IncreaseIndentation()
        {
            StringBuilderWeakReference.GetOrCreateValue(stringBuilder).IndentationDepth++;
            return stringBuilder;
        }

        /// <summary>Decreases the indentation depth for the <see cref="StringBuilder" />.</summary>
        /// <exception cref="InvalidOperationException">Thrown when the indentation depth is already at zero.</exception>
        /// <returns>A reference to this instance after the append operation has completed.</returns>
        public StringBuilder DecreaseIndentation()
        {
            if (StringBuilderWeakReference.GetOrCreateValue(stringBuilder).IndentationDepth <= 0)
            {
                throw new InvalidOperationException("Indentation depth cannot be decreased below zero.");
            }

            StringBuilderWeakReference.GetOrCreateValue(stringBuilder).IndentationDepth--;
            return stringBuilder;
        }

        /// <summary>
        ///     Appends the current indentation to the <see cref="StringBuilder" />.
        ///     <para>
        ///         Appends the current <see cref="StringBuilderData.IndentationCharacter" /> times
        ///         <see cref="StringBuilderData.IndentationDepth" /> to the <see cref="StringBuilder" />.
        ///     </para>
        /// </summary>
        /// <returns>A reference to this instance after the append operation has completed.</returns>
        public StringBuilder AppendIndented()
        {
            for (int i = 0; i < stringBuilder.IndentationDepth; i++)
            {
                stringBuilder.Append(stringBuilder.IndentationCharacter);
            }

            return stringBuilder;
        }

        /// <summary>
        ///     Appends a copy of the specified string to this instance with the current indentation.
        ///     <para>
        ///         Appends the current <see cref="StringBuilderData.IndentationCharacter" /> times
        ///         <see cref="StringBuilderData.IndentationDepth" /> to the <see cref="StringBuilder" /> before appending the
        ///         specified string.
        ///     </para>
        /// </summary>
        /// <param name="value">The string to append.</param>
        /// <returns>A reference to this instance after the append operation has completed.</returns>
        public StringBuilder AppendIndented(string value)
        {
            return stringBuilder.AppendIndented().Append(value);
        }

        /// <summary>
        ///     Appends a copy of the specified string followed by the current line terminator to this instance with the current
        ///     indentation.
        ///     <para>
        ///         Appends the current <see cref="StringBuilderData.IndentationCharacter" /> times
        ///         <see cref="StringBuilderData.IndentationDepth" /> to the <see cref="StringBuilder" /> before appending the
        ///         specified string.
        ///     </para>
        /// </summary>
        /// <param name="value">The string to append.</param>
        /// <returns>A reference to this instance after the append operation has completed.</returns>
        public StringBuilder AppendIndentedLine(string value)
        {
            return stringBuilder.AppendIndented().AppendLine(value);
        }
    }

    /// <summary>Holds the data for the <see cref="StringBuilder" /> weak reference.</summary>
    private sealed class StringBuilderData
    {
        /// <summary>The current indentation depth for the <see cref="StringBuilder" />.</summary>
        public int IndentationDepth { get; set; }

        /// <summary>The current indentation value for the <see cref="StringBuilder" />.</summary>
        public char IndentationCharacter { get; set; } = '\t';
    }
}
