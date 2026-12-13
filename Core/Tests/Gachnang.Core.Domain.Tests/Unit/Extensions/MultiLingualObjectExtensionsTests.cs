using Gachnang.Core.Extensions;
using Gachnang.Core.Localization;
using Gachnang.Core.StronglyTypedIds;

namespace Gachnang.Core.Unit.Extensions;

/// <summary>Tests for <see cref="MultiLingualObjectExtensions" />.</summary>
public class MultiLingualObjectExtensionsTests
{
    /// <summary>
    ///     Tests that
    ///     <see
    ///         cref="MultiLingualObjectExtensions.FindTranslation{TTranslation}(IList{TTranslation}, string?, bool, bool, string)" />
    ///     returns null if the translations list is empty.
    /// </summary>
    [Fact(DisplayName = "FindTranslation_ShouldReturnNullIfTranslationsIsEmpty")]
    public void FindTranslation_ShouldReturnNullIfTranslationsIsEmpty()
    {
        // Arrange
        TestMultiLingualObject multiLingual = new();

        // Act
        TestTranslation? translation = multiLingual.FindTranslation("de");

        // Assert
        Assert.Null(translation);
    }

    /// <summary>
    ///     Implementation for TestCases for <see cref="FindTranslation_ShouldReturnTranslationForSpecifiedCulture" /> and
    ///     <see cref="FindTranslation_ShouldFallbackToParentCulture" />.
    /// </summary>
    private static void FindTranslation_TestCase(string toSearch, string expected, params string[] languages)
    {
        // Arrange
        TestMultiLingualObject multiLingual = new()
        {
            Translations = languages
                .Union([expected], StringComparer.OrdinalIgnoreCase)
                .Select(l => new TestTranslation { CultureCode = new(l) })
                .ToList(),
        };

        // Act
        TestTranslation? translation = multiLingual.FindTranslation(toSearch);

        // Assert
        Assert.NotNull(translation);
        Assert.Equal(new(expected), translation.CultureCode);
    }

    /// <summary>
    ///     Tests that
    ///     <see
    ///         cref="MultiLingualObjectExtensions.FindTranslation{TTranslation}(IMultiLingualObject{TTranslation}, string?, bool, bool, string)" />
    ///     returns the translation for the specified culture.
    /// </summary>
    [Theory(DisplayName = "FindTranslation_ShouldReturnTranslationForSpecifiedCulture")]
    [InlineData("de", "de", "fr", "it", "en")]
    [InlineData("fr", "Fr", "de", "it", "en")]
    [InlineData("it", "iT", "fr", "de", "en")]
    [InlineData("en", "EN", "fr", "it", "de")]
    [InlineData("de-CH", "de-CH", "de", "de-DE", "de-CH-PP")]
    public void FindTranslation_ShouldReturnTranslationForSpecifiedCulture(
        string toSearch,
        string expected,
        params string[] languages)
    {
        FindTranslation_TestCase(toSearch, expected, languages);
    }

    /// <summary>
    ///     Tests that
    ///     <see
    ///         cref="MultiLingualObjectExtensions.FindTranslation{TTranslation}(IMultiLingualObject{TTranslation}, string?, bool, bool, string)" />
    ///     falls back to parent culture if the translation is not found.
    /// </summary>
    [Theory(DisplayName = "FindTranslation_ShouldFallbackToParentCulture")]
    [InlineData("de-CH", "de", "fr", "it", "en")]
    [InlineData("en-GB", "en", "fr", "it", "de")]
    [InlineData("de-DE-SL-QQ", "de", "fr", "it", "en")]
    [InlineData("de-DE-SL-QQ", "de-de-sl", "fr", "it", "en")]
    public void FindTranslation_ShouldFallbackToParentCulture(
        string toSearch,
        string expected,
        params string[] languages)
    {
        FindTranslation_TestCase(toSearch, expected, languages);
    }

    /// <summary>
    ///     Tests that
    ///     <see
    ///         cref="MultiLingualObjectExtensions.FindTranslation{TTranslation}(IMultiLingualObject{TTranslation}, string?, bool, bool, string)" />
    ///     falls back to the default culture if the translation is not found.
    /// </summary>
    [Theory(DisplayName = "FindTranslation_ShouldFallbackToDefaultCulture")]
    [InlineData("fr", LocalizationConsts.DefaultCultureCode, "it", "en")]
    [InlineData("en", LocalizationConsts.DefaultCultureCode, "it", "fr")]
    [InlineData("it", LocalizationConsts.DefaultCultureCode, "fr", "en")]
    [InlineData("de", "fr", "it", "en")]
    [InlineData("en", "fr", "it", "de")]
    [InlineData("it", "fr", "de", "en")]
    public void FindTranslation_ShouldFallbackToDefaultCulture(
        string toSearch,
        string fallbackCulture,
        params string[] languages)
    {
        // Arrange
        TestMultiLingualObject multiLingual = new()
        {
            Translations = languages
                .Union([fallbackCulture], StringComparer.OrdinalIgnoreCase)
                .Select(l => new TestTranslation { CultureCode = new(l) })
                .ToList(),
        };

        // Act
        TestTranslation? translation = multiLingual.FindTranslation(toSearch, fallbackCulture: fallbackCulture);

        // Assert
        Assert.NotNull(translation);
        Assert.Equal(new(fallbackCulture), translation.CultureCode);
    }

    /// <summary>
    ///     Tests that
    ///     <see
    ///         cref="MultiLingualObjectExtensions.FindTranslation{TTranslation}(IMultiLingualObject{TTranslation}, string?, bool, bool, string)" />
    ///     returns null if the translation is not found and no default culture is specified.
    /// </summary>
    [Theory(DisplayName = "FindTranslation_ShouldReturnNullIfTranslationNotFoundAndMissingDefault")]
    [InlineData("fr", "it", "en")]
    [InlineData("en", "it", "fr")]
    [InlineData("it", "fr", "en")]
    [InlineData("fr-CH", "it", "en")]
    public void FindTranslation_ShouldReturnNullIfTranslationNotFoundAndMissingDefault(
        string toSearch,
        params string[] languages)
    {
        // Arrange
        TestMultiLingualObject multiLingual = new()
        {
            Translations = languages.Select(l => new TestTranslation { CultureCode = new(l) }).ToList(),
        };

        // Act
        TestTranslation? translation = multiLingual.FindTranslation(toSearch);

        // Assert
        Assert.Null(translation);
    }

    private sealed class TestTranslation : IObjectTranslation
    {
        public CultureCode CultureCode { get; set; }
    }

    private sealed class TestMultiLingualObject : IMultiLingualObject<TestTranslation>
    {
        public List<TestTranslation> Translations { get; set; } = [];
    }
}
