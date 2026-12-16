using Gachnang.Core.Identity;
using Gachnang.Core.Problems;
using Gachnang.Core.Types;

namespace Gachnang.Auth.AuthRights;

/// <summary>Implements a provider that forwards current-user rights requests to the public auth rights service.</summary>
public sealed class CurrentUserRightsProvider : ICurrentUserRightsProvider
{
    private readonly IAuthRightServicePublic _authRightServicePublic;

    /// <summary>Initializes a new instance of the <see cref="CurrentUserRightsProvider" /> class.</summary>
    /// <param name="authRightServicePublic">The auth rights service used to fetch the current user's rights.</param>
    public CurrentUserRightsProvider(IAuthRightServicePublic authRightServicePublic)
    {
        _authRightServicePublic = authRightServicePublic;
    }

    /// <inheritdoc />
    public ValueTask<Result<IReadOnlySet<string>, Problem>> GetCurrentUserRightsAsync(
        CancellationToken cancellationToken = default)
    {
        return new(_authRightServicePublic.GetCurrentUserRightsAsync(cancellationToken));
    }
}
