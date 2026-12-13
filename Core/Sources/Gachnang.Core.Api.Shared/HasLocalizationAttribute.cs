namespace Gachnang.Core.Api;

/// <summary>
///     Indicates that the specified API has a localization.
///     <para>
///         Adds a call to
///         <c> cref="Gachnang.Core.Extensions.EndpointRouteBuilderExtensions.HasLocalization{TBuilder}" </c> on the
///         endpoint.
///     </para>
/// </summary>
[AttributeUsage(AttributeTargets.Method, Inherited = false)]
public sealed class HasLocalizationAttribute : Attribute;
