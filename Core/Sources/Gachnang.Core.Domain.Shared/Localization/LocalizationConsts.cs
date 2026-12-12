// ReSharper disable MemberCanBePrivate.Global Reason: Core-Library
// ReSharper disable UnusedMethodReturnValue.Global Reason: Core-Library Public API

namespace Gachnang.Core.Localization;

/// <summary>Defines the localization constants.</summary>
public static class LocalizationConsts
{
    /// <summary>
    ///     The maximum length of the culture code.
    ///     <para>
    ///         For 'languagecode2'(ISO-639-1) and 'languagecode2-country', the maximum length of 6 is enough. To allow also
    ///         for region codes, we should increase the maximum length, but currently there is no demand for it.
    ///     </para>
    /// </summary>
    public const int CultureCodeMaxLength = 20;

    /// <summary>The default culture in the format languagecode2 without country (ISO-639-1).</summary>
    public const string DefaultCultureCode = CultureCodeDe;

    /// <summary>The culture code for German in the format languagecode2 without country (ISO-639-1).</summary>
    public const string CultureCodeDe = "de";

    /// <summary>The culture code for Italian in the format languagecode2 without country (ISO-639-1).</summary>
    public const string CultureCodeIt = "it";

    /// <summary>The culture code for French in the format languagecode2 without country (ISO-639-1).</summary>
    public const string CultureCodeFr = "fr";

    /// <summary>The culture code for English in the format languagecode2 without country (ISO-639-1).</summary>
    public const string CultureCodeEn = "en";

    /// <summary>The available languages in the format languagecode2 without country (ISO-639-1).</summary>
    public static readonly string[] AvailableLanguages = [CultureCodeDe, CultureCodeIt, CultureCodeFr, CultureCodeEn];
}
