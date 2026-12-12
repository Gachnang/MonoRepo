using Gachnang.Core.Pagination;

namespace Gachnang.Auth.AuthRights;

/// <summary>Defines a filtered pagination request for rights.</summary>
public sealed class AuthRightRequest : PagedRequest
{
    /// <summary>The <see cref="IAuthRight.RightName" /> should contain this value.</summary>
    public string? RightName { get; set; }
}
