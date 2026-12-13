using Gachnang.Core.Identity;
using Gachnang.Core.Problems;
using Gachnang.Core.Types;

namespace Gachnang.Auth.Identity;

/// <summary>Represents the authorisation of the current user.</summary>
internal sealed class Authorisation : IAuthorisation
{
    public ValueTask<Result<bool, Problem>> HasRightAsync(
        string rightName,
        CancellationToken cancellationToken = default)
    {
        // TODO: Implement actual logic to check if the user has the specified right.
        throw new NotImplementedException();
    }

    public ValueTask<Result<IReadOnlySet<string>, Problem>> GetRightsAsync(
        CancellationToken cancellationToken = default)
    {
        // TODO: Implement actual logic to get the user rights.
        throw new NotImplementedException();
    }

    public ValueTask<Problem?> ValidateRightAsync(string rightName, CancellationToken cancellationToken = default)
    {
        // TODO: Implement actual logic to check if the user has the specified right.
        throw new NotImplementedException();
    }
}
