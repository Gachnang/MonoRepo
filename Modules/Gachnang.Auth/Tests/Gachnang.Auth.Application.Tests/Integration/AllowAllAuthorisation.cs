using Gachnang.Core.Identity;
using Gachnang.Core.Problems;
using Gachnang.Core.Types;

namespace Gachnang.Auth.Integration;

/// <summary>Test double that allows every right check.</summary>
internal sealed class AllowAllAuthorisation : IAuthorisation
{
    /// <inheritdoc />
    public ValueTask<Result<bool, Problem>> HasRightAsync(
        string rightName,
        CancellationToken cancellationToken = default)
    {
        return new(true);
    }

    /// <inheritdoc />
    public ValueTask<Result<IReadOnlySet<string>, Problem>> GetRightsAsync(
        CancellationToken cancellationToken = default)
    {
        return new(new HashSet<string>(StringComparer.Ordinal));
    }

    /// <inheritdoc />
    public ValueTask<Problem?> ValidateRightAsync(string rightName, CancellationToken cancellationToken = default)
    {
        return new((Problem?)null);
    }
}
