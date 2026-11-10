using Gachnang.Core.Pagination;

namespace Gachnang.Core.Data.Repositories;

/// <summary>Filter- and Pagination-Request for <see cref="TestEntity" />s.</summary>
public sealed class TestEntityRequest : PagedRequest
{
    /// <summary>Only <see cref="TestEntity" />s who contain this value in <see cref="TestEntity.Value" /> will be returned.</summary>
    public string? Value { get; set; }
}