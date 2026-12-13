using System.Globalization;
using Gachnang.Core.Localization;

namespace Gachnang.Core.Extensions;

/// <summary>Extension methods for <see cref="IMultiLingualObject{TTranslation}" />.</summary>
public static class MultiLingualObjectExtensions
{
    /// <summary>
    ///     The maximum depth to fall back to parent cultures.
    ///     <para>
    ///         We always should end at the invariant culture and normally more than 3 levels are not needed
    ///         (language-country/region). This is just a guard to prevent long loops.
    ///     </para>
    /// </summary>
    private const int MaxCultureFallbackDepth = 5;

    /// <summary>Finds the translation for the <see cref="IMultiLingualObject{TTranslation}" />.</summary>
    /// <typeparam name="TTranslation">The type of the translation <see cref="IObjectTranslation" />.</typeparam>
    /// <param name="multiLingual">The multilingual object <see cref="IMultiLingualObject{TTranslation}" />.</param>
    /// <param name="culture">The culture to find the translation for. If not specified, the current UI culture is used.</param>
    /// <param name="fallbackToParentCultures">
    ///     Specifies whether to fall back to parent cultures if the translation is not
    ///     found. Default is <see langword="true" />.
    /// </param>
    /// <param name="fallbackToDefaultCulture">
    ///     Specifies whether to fall back to the default culture if the translation is not
    ///     found. Default is <see langword="true" />.
    /// </param>
    /// <param name="fallbackCulture">
    ///     The culture to fall back to if the translation is not found. Default is
    ///     <see cref="LocalizationConsts.DefaultCultureCode" />.
    /// </param>
    public static TTranslation? FindTranslation<TTranslation>(
        this IMultiLingualObject<TTranslation> multiLingual,
        string? culture = null,
        bool fallbackToParentCultures = true,
        bool fallbackToDefaultCulture = true,
        string fallbackCulture = LocalizationConsts.DefaultCultureCode)
        where TTranslation : class, IObjectTranslation
    {
        return multiLingual.Translations.FindTranslation(
            culture,
            fallbackToParentCultures,
            fallbackToDefaultCulture,
            fallbackCulture);
    }

    /// <summary>Finds the translation inside the <see cref="IList{TTranslation}" />.</summary>
    /// <typeparam name="TTranslation">The type of the translation <see cref="IObjectTranslation" />.</typeparam>
    /// <param name="translations">The list of translations <see cref="IList{TTranslation}" />.</param>
    /// <param name="culture">The culture to find the translation for. If not specified, the current UI culture is used.</param>
    /// <param name="fallbackToParentCultures">
    ///     Specifies whether to fall back to parent cultures if the translation is not
    ///     found. Default is <see langword="true" />.
    /// </param>
    /// <param name="fallbackToDefaultCulture">
    ///     Specifies whether to fall back to the <paramref name="fallbackCulture" /> if the
    ///     translation is not found. Default is <see langword="true" />.
    /// </param>
    /// <param name="fallbackCulture">
    ///     The culture to fall back to if the translation is not found. Default is
    ///     <see cref="LocalizationConsts.DefaultCultureCode" />.
    /// </param>
    public static TTranslation? FindTranslation<TTranslation>(
        this IList<TTranslation> translations,
        string? culture = null,
        bool fallbackToParentCultures = true,
        bool fallbackToDefaultCulture = true,
        string fallbackCulture = LocalizationConsts.DefaultCultureCode)
        where TTranslation : class, IObjectTranslation
    {
        culture ??= CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;

        // If there are no translations, return null
        if (translations.Count == 0)
        {
            return null;
        }

        // Try to find the translation based on the specified culture
        TTranslation? translation = translations.FirstOrDefault(pt => IsLanguageEquals(pt.CultureCode.Value, culture));

        if (translation != null)
        {
            return translation;
        }

        // If fallback to parent cultures is enabled, try to find the translation based on the parent cultures
        if (fallbackToParentCultures)
        {
            translation = FindTranslationByParentRecursive(new CultureInfo(culture).Parent, translations);

            if (translation != null)
            {
                return translation;
            }
        }

        // If fallback to default culture is enabled, try to find the translation based on the default culture
        return fallbackToDefaultCulture
            ? translations.FindTranslation(
                fallbackCulture,
                fallbackToParentCultures,
                // fallbackToDefaultCulture must be false, otherwise it will cause an infinite loop
                false,
                fallbackCulture)
            : null;
    }

    private static TTranslation? FindTranslationByParentRecursive<TTranslation>(
        CultureInfo? culture,
        ICollection<TTranslation> translations,
        int currentDepth = 0)
        where TTranslation : class, IObjectTranslation
    {
        if (culture == null ||
            Equals(culture, CultureInfo.InvariantCulture) ||
            string.IsNullOrWhiteSpace(culture.Name) ||
            currentDepth >= MaxCultureFallbackDepth)
        {
            return null;
        }

        TTranslation? translation
            = translations.FirstOrDefault(pt => IsLanguageEquals(pt.CultureCode.Value, culture.Name));

        return translation ?? FindTranslationByParentRecursive(culture.Parent, translations, currentDepth + 1);
    }

    private static bool IsLanguageEquals(string language, string culture)
    {
        return language.Equals(culture, StringComparison.OrdinalIgnoreCase);
    }
}
