using Gachnang.Core.Identity;
using Gachnang.Core.Problems;
using Gachnang.Core.Types;

namespace Gachnang.Auth.Integration;

/// <summary>Test double that provides every Auth right for the current user.</summary>
internal sealed class AllowAllCurrentUserRightsProvider : ICurrentUserRightsProvider
{
    private static readonly IReadOnlySet<string> AllRights = AuthRightsPublic
        .AllRights()
        .Concat(AuthRightsPrivate.AllRights())
        .ToHashSet(StringComparer.OrdinalIgnoreCase);

    /// <inheritdoc />
    public ValueTask<Result<IReadOnlySet<string>, Problem>> GetCurrentUserRightsAsync(
        CancellationToken cancellationToken = default)
    {
        return new(new Result<IReadOnlySet<string>, Problem>(AllRights));
    }
}
