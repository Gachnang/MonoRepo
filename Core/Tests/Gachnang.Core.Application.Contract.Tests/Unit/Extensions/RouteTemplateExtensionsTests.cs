using Gachnang.Core.Api;
using Gachnang.Core.Extensions;

namespace Gachnang.Core.Unit.Extensions;

/// <summary>Tests for <see cref="RouteTemplateExtensions" />.</summary>
public class RouteTemplateExtensionsTests
{
    /// <summary>
    ///     Tests if <see cref="RouteTemplateExtensions.Format(RouteString, IEnumerable{string})" /> correctly formats a
    ///     template with placeholders.
    /// </summary>
    [Fact(DisplayName = "Format_ShouldReplacePlaceholders_WithProvidedValues")]
    public void Format_ShouldReplacePlaceholders_WithProvidedValues()
    {
        // Arrange
        RouteString template = new("", "{One:int}/{Two:string}/{Three}");

        // Act
        string result = template.Format("value1", "value2", "value3");

        // Assert
        Assert.Equal("value1/value2/value3", result);
    }

    /// <summary>
    ///     Tests if <see cref="RouteTemplateExtensions.Format(RouteString, IEnumerable{string})" /> throws
    ///     <see cref="FormatException" /> for nested braces.
    /// </summary>
    [Fact(DisplayName = "Format_ShouldThrowFormatException_ForNestedBraces")]
    public void Format_ShouldThrowFormatException_ForNestedBraces()
    {
        // Arrange
        RouteString template = new("{{0}}", "");

        // Act & Assert
        Assert.Throws<FormatException>(() => template.Format("value1"));
    }

    /// <summary>
    ///     Tests if <see cref="RouteTemplateExtensions.Format(RouteString, IEnumerable{string})" /> throws
    ///     <see cref="FormatException" /> for unmatched opening brace.
    /// </summary>
    [Fact(DisplayName = "Format_ShouldThrowFormatException_ForUnmatchedOpeningBrace")]
    public void Format_ShouldThrowFormatException_ForUnmatchedOpeningBrace()
    {
        // Arrange
        RouteString template = new("", "{0");

        // Act & Assert
        Assert.Throws<FormatException>(() => template.Format("value1"));
    }

    /// <summary>
    ///     Tests if <see cref="RouteTemplateExtensions.Format(RouteString, IEnumerable{string})" /> throws
    ///     <see cref="FormatException" /> for unmatched closing brace.
    /// </summary>
    [Fact(DisplayName = "Format_ShouldThrowFormatException_ForUnmatchedClosingBrace")]
    public void Format_ShouldThrowFormatException_ForUnmatchedClosingBrace()
    {
        // Arrange
        RouteString template = new("", "0}");
        string[] values = ["value1"];

        // Act & Assert
        Assert.Throws<FormatException>(() => template.Format(values));
    }

    /// <summary>
    ///     Tests if <see cref="RouteTemplateExtensions.Format(RouteString, IEnumerable{string})" /> throws
    ///     <see cref="FormatException" /> for insufficient values.
    /// </summary>
    [Fact(DisplayName = "Format_ShouldThrowFormatException_ForInsufficientValues")]
    public void Format_ShouldThrowFormatException_ForInsufficientValues()
    {
        // Arrange
        RouteString template = new("", "{0}/{1}");

        // Act & Assert
        Assert.Throws<FormatException>(() => template.Format("value1"));
    }

    /// <summary>
    ///     Tests if <see cref="RouteTemplateExtensions.Format(RouteString, IEnumerable{string})" /> correctly handles
    ///     templates without placeholders.
    /// </summary>
    [Fact(DisplayName = "Format_ShouldHandleTemplatesWithoutPlaceholders")]
    public void Format_ShouldHandleTemplatesWithoutPlaceholders()
    {
        // Arrange
        RouteString template = new("", "no/placeholders/here");

        // Act
        string result = template.Format("value1", "value2");

        // Assert
        Assert.Equal("no/placeholders/here", result);
    }

    /// <summary>
    ///     Tests if <see cref="RouteTemplateExtensions.Format(RouteString, IEnumerable{string})" /> correctly handles
    ///     empty templates.
    /// </summary>
    [Fact(DisplayName = "Format_ShouldHandleEmptyTemplates")]
    public void Format_ShouldHandleEmptyTemplates()
    {
        // Arrange
        RouteString template = new("", "");

        // Act
        string result = template.Format("value1", "value2");

        // Assert
        Assert.Equal("", result);
    }

    /// <summary>
    ///     Tests if <see cref="RouteTemplateExtensions.Format(RouteString, IEnumerable{string})" /> correctly handles
    ///     empty values.
    /// </summary>
    [Fact(DisplayName = "Format_ShouldHandleEmptyValues")]
    public void Format_ShouldHandleEmptyValues()
    {
        // Arrange
        RouteString template = new("", "{0}/{1}");

        // Act
        string result = template.Format("", "");

        // Assert
        Assert.Equal("/", result);
    }

    /// <summary>
    ///     Tests if <see cref="RouteTemplateExtensions.Format(RouteString, int, IEnumerable{string})" /> resizes the
    ///     buffer correctly when adding characters outside of placeholders.
    /// </summary>
    [Fact(DisplayName = "Format_ShouldResizeBuffer_WhenAddingCharactersOutsideOfPlaceholders")]
    public void Format_ShouldResizeBuffer_WhenAddingCharactersOutsideOfPlaceholders()
    {
        // Arrange
        RouteString template = new("", "01234567890123456789{0}");

        // Act
        string result = template.Format(5, "value1");

        // Assert
        Assert.Equal("01234567890123456789value1", result);
    }

    /// <summary>
    ///     Tests if <see cref="RouteTemplateExtensions.Format(RouteString, int, IEnumerable{string})" /> resizes the
    ///     buffer correctly when adding characters inside of placeholders.
    /// </summary>
    [Fact(DisplayName = "Format_ShouldResizeBuffer_WhenAddingCharacterInsideOfPlaceholders")]
    public void Format_ShouldResizeBuffer_WhenAddingCharacterInsideOfPlaceholders()
    {
        // Arrange
        RouteString template = new("", "0123{0}0123{1}0123{2}");

        // Act
        string result = template.Format(5, "456789", "456789", "456789");

        // Assert
        Assert.Equal("012345678901234567890123456789", result);
    }

    /// <summary>
    ///     Tests if <see cref="RouteTemplateExtensions.Format(RouteString, int, IEnumerable{string})" /> resizes the
    ///     buffer correctly when adding characters inside of placeholders and the value is longer than the new buffer.
    /// </summary>
    [Fact(DisplayName = "Format_ShouldResizeBuffer_WhenAddingCharacterInsideOfPlaceholders_EvenMore")]
    public void Format_ShouldResizeBuffer_WhenAddingCharacterInsideOfPlaceholders_EvenMore()
    {
        // Arrange
        RouteString template = new("", "get/{0}");

        // Act
        // initial buffer size is 5, second size is 10, third size is 20 => result length must be greater than 20
        string result = template.Format(5, "1234567890123456789012345678X");

        // Assert
        Assert.Equal("get/1234567890123456789012345678X", result);
    }
}