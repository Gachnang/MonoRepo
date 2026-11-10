using Microsoft.Extensions.Localization;
using Gachnang.Core.Localization;

namespace Gachnang.Core.Unit.Localization;

/// <summary>Tests for <see cref="NullStringLocalizer" /> and <see cref="NullStringLocalizer{TResource}" />.</summary>
public class NullStringLocalizerTests
{
    private readonly NullStringLocalizer<object> _genericLocalizer;
    private readonly NullStringLocalizer _localizer;

    /// <summary>Initializes a new instance of the <see cref="NullStringLocalizerTests" /> class.</summary>
    public NullStringLocalizerTests()
    {
        _localizer = new();
        _genericLocalizer = new();
    }

    /// <summary>
    ///     Tests the indexer of <see cref="NullStringLocalizer" />. Ensures that it returns a
    ///     <see cref="LocalizedString" /> with the same name.
    /// </summary>
    [Fact(DisplayName = "Indexer_ShouldReturnLocalizedStringWithSameName")]
    public void Indexer_ShouldReturnLocalizedStringWithSameName()
    {
        // Act
        LocalizedString result = _localizer["Test"];

        // Assert
        Assert.Equal("Test", result.Name);
        Assert.Equal("Test", result.Value);
        Assert.True(result.ResourceNotFound);
    }

    /// <summary>
    ///     Tests the indexer of <see cref="NullStringLocalizer" /> with arguments. Ensures that it returns a
    ///     <see cref="LocalizedString" /> with the same name.
    /// </summary>
    [Fact(DisplayName = "Indexer_WithArguments_ShouldReturnLocalizedStringWithSameName")]
    public void Indexer_WithArguments_ShouldReturnLocalizedStringWithSameName()
    {
        // Act
        LocalizedString result = _localizer["Test", "arg1", "arg2"];

        // Assert
        Assert.Equal("Test", result.Name);
        Assert.Equal("Test", result.Value);
        Assert.True(result.ResourceNotFound);
    }

    /// <summary>
    ///     Tests the <see cref="NullStringLocalizer.GetAllStrings(bool)" /> method. Returns an empty
    ///     enumerable.
    /// </summary>
    [Fact(DisplayName = "GetAllStrings_ShouldReturnEmptyEnumerable")]
    public void GetAllStrings_ShouldReturnEmptyEnumerable()
    {
        // Act
        IEnumerable<LocalizedString> result = _localizer.GetAllStrings(true);

        Assert.Empty(result);
    }

    /// <summary>
    ///     Tests the indexer of <see cref="NullStringLocalizer" />. Ensures that it returns a
    ///     <see cref="LocalizedString" /> with the same name.
    /// </summary>
    [Fact(DisplayName = "GenericIndexer_ShouldReturnLocalizedStringWithSameName")]
    public void GenericIndexer_ShouldReturnLocalizedStringWithSameName()
    {
        // Act
        LocalizedString result = _genericLocalizer["Test"];

        // Assert
        Assert.Equal("Test", result.Name);
        Assert.Equal("Test", result.Value);
        Assert.True(result.ResourceNotFound);
    }

    /// <summary>
    ///     Tests the indexer of <see cref="NullStringLocalizer" /> with arguments. Ensures that it returns a
    ///     <see cref="LocalizedString" /> with the same name.
    /// </summary>
    [Fact(DisplayName = "GenericIndexer_WithArguments_ShouldReturnLocalizedStringWithSameName")]
    public void GenericIndexer_WithArguments_ShouldReturnLocalizedStringWithSameName()
    {
        // Act
        LocalizedString result = _genericLocalizer["Test", "arg1", "arg2"];

        // Assert
        Assert.Equal("Test", result.Name);
        Assert.Equal("Test", result.Value);
        Assert.True(result.ResourceNotFound);
    }

    /// <summary>
    ///     Tests the <see cref="NullStringLocalizer.GetAllStrings(bool)" /> method. Returns an empty
    ///     enumerable.
    /// </summary>
    [Fact(DisplayName = "GenericGetAllStrings_ShouldReturnEmptyEnumerable")]
    public void GenericGetAllStrings_ShouldReturnEmptyEnumerable()
    {
        // Act
        IEnumerable<LocalizedString> result = _genericLocalizer.GetAllStrings(true);

        Assert.Empty(result);
    }
}