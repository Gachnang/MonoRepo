using Gachnang.Core.Problems;
using Gachnang.Core.Types;

namespace Gachnang.Core.Identity;

/// <summary>Defines a provider that fetches the rights of the current user.</summary>
public interface ICurrentUserRightsProvider
{
    /// <summary>Gets the rights of the current user.</summary>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    ValueTask<Result<IReadOnlySet<string>, Problem>> GetCurrentUserRightsAsync(
        CancellationToken cancellationToken = default);
}
