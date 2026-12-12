using Gachnang.Auth.AuthRights;
using Gachnang.Core.Identity;
using Gachnang.Core.Problems;
using Gachnang.Core.Types;

namespace Gachnang.Auth.Identity;

/// <summary>Represents the authorisation of the current user.</summary>
internal sealed class Authorisation : IAuthorisation
{
    private readonly IAuthRightServicePublic _authRightServicePublic;
    private readonly IAuthenticationState _authenticationState;

    public Authorisation(IAuthenticationState authenticationState, IAuthRightServicePublic authRightServicePublic)
    {
        _authenticationState = authenticationState;
        _authRightServicePublic = authRightServicePublic;
    }

    public async ValueTask<Result<bool, Problem>> HasRightAsync(
        string rightName,
        CancellationToken cancellationToken = default)
    {
        Result<IReadOnlySet<string>, Problem> rights = await GetRightsAsync(cancellationToken);
        if (rights.IsFaulted)
        {
            return rights.Problem;
        }

        return rights.Value.Contains(rightName);
    }

    public async ValueTask<Result<IReadOnlySet<string>, Problem>> GetRightsAsync(
        CancellationToken cancellationToken = default)
    {
        if (!_authenticationState.IsAuthenticated)
        {
            return UnauthorizedProblem.Instance;
        }

        return await GetRightsByUserAsync(cancellationToken);
    }

    public async ValueTask<Problem?> ValidateRightAsync(string rightName, CancellationToken cancellationToken = default)
    {
        Result<bool, Problem> hasRight = await HasRightAsync(rightName, cancellationToken);

        if (hasRight.IsFaulted)
        {
            return hasRight.Problem;
        }

        if (!hasRight.Value)
        {
            return new ForbiddenProblem(rightName);
        }

        return null;
    }

    private async ValueTask<Result<IReadOnlySet<string>, Problem>> GetRightsByUserAsync(
        CancellationToken cancellationToken)
    {
        return await _authRightServicePublic.GetCurrentUserRightsAsync(cancellationToken);
    }
}
