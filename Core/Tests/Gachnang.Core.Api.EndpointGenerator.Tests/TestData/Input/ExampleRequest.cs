using Gachnang.Core.Pagination;

namespace Gachnang.Core.Api.EndpointGeneration.TestData.Input;

/// <summary>Query parameters for requesting a paginated list of examples.</summary>
public sealed class ExampleRequest : PagedRequest
{
    /// <summary>The optional search term to filter results by.</summary>
    public string? SearchTerm { get; set; }
}