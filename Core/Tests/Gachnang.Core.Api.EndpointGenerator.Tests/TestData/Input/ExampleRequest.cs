using System.Diagnostics.CodeAnalysis;
using Gachnang.Core.Pagination;

namespace Gachnang.Core.Api.EndpointGeneration.TestData.Input;

/// <summary>Query parameters for requesting a paginated list of examples.</summary>
[SuppressMessage(
    "ReSharper",
    "UnusedAutoPropertyAccessor.Global",
    Justification
        = "The generated endpoint binds this request through ASP.NET Core [AsParameters] query binding, which sets properties by reflection.")]
public sealed class ExampleRequest : PagedRequest
{
    /// <summary>The optional search term to filter results by.</summary>
    public string? SearchTerm { get; set; }
}
