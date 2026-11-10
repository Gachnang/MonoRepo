namespace Gachnang.Core.Api;

/// <summary>
///     Identifies API endpoint with the specified tags.
///     <para>
///         Adds a call to
///         <c>Microsoft.AspNetCore.Http.OpenApiRouteHandlerBuilderExtensions.WithTags{TBuilder}</c> on the
///         endpoint.
///     </para>
/// </summary>
[AttributeUsage(AttributeTargets.Method | AttributeTargets.Interface, Inherited = false, AllowMultiple = false)]
public sealed class WithTagsAttribute : Attribute
{
    /// <summary>Initializes a new instance of the <see cref="WithTagsAttribute" /> class.</summary>
    /// <param name="tags">The tags for the endpoint.</param>
    public WithTagsAttribute(params string[] tags)
    {
        Tags = tags;
    }

    /// <summary>The tags for the endpoint.</summary>
    public string[] Tags { get; }
}