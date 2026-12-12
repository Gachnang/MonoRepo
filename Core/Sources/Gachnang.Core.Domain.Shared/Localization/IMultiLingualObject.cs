namespace Gachnang.Core.Localization;

/// <summary>
///     Defines a multilingual object which can have multiple translations.
///     <para>
///         When requesting the entity, make sure to include the translations. Because of missing translations and
///         fallbacks, all translations are required.
///     </para>
/// </summary>
/// <typeparam name="TTranslation">The type of the translation.</typeparam>
public interface IMultiLingualObject<TTranslation>
    where TTranslation : class, IObjectTranslation
{
    /// <summary>Gets or sets the collection of <typeparamref name="TTranslation" />.</summary>
    List<TTranslation> Translations { get; set; }
}
