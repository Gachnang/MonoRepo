using System.Globalization;
using System.Security.Claims;
using Gachnang.Core.Extensions;
using Microsoft.AspNetCore.Identity;

namespace Gachnang.Auth.AuthRoles;

/// <summary>
///     Wraps the stores around our own repositories.
///     <para>
///         Every read merges what the current unit of work has not committed yet, so a role or claim added in the same
///         transaction is found before it is saved; nothing crosses the commit boundary.
///     </para>
/// </summary>
internal sealed class AuthRoleStore : IAuthRoleStore
{
    private readonly IAuthUnitOfWork _unitOfWork;

    /// <summary>Constructs a new instance of <see cref="AuthRoleStore" />.</summary>
    /// <param name="unitOfWork">The <see cref="IAuthUnitOfWork" /> to access persistent data.</param>
    public AuthRoleStore(IAuthUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public async Task<IList<Claim>> GetClaimsAsync(AuthRole role, CancellationToken cancellationToken = new())
    {
        return (await _unitOfWork.AuthRoleClaims.GetByRoleIdWithLocalChangesAsync(role.Id, cancellationToken))
            .Select(c => new Claim(c.ClaimType!, c.ClaimValue!))
            .ToList();
    }

    /// <inheritdoc />
    public async Task AddClaimAsync(AuthRole role, Claim claim, CancellationToken cancellationToken = default)
    {
        using (_unitOfWork.DatabaseFilters.SoftDelete.Disable())
        {
            // there could be multiple claims of the same type with different values
            IReadOnlyList<AuthRoleClaim> existingClaims
                = await _unitOfWork.AuthRoleClaims.GetByRoleIdAndClaimTypeWithLocalChangesAsync(
                    role.Id,
                    claim.Type,
                    cancellationToken);

            AuthRoleClaim? existingClaim = existingClaims.FirstOrDefault(c => string.Equals(
                c.ClaimValue,
                claim.Value,
                StringComparison.Ordinal));

            if (existingClaim != null)
            {
                bool changed = false;

                // undelete the claim if it was soft-deleted
                if (existingClaim.IsDeleted)
                {
                    existingClaim.Undelete();

                    changed = true;
                }

                // update the claim value
                if (!string.Equals(existingClaim.ClaimValue, claim.Value, StringComparison.Ordinal))
                {
                    existingClaim.ClaimValue = claim.Value;

                    changed = true;
                }

                // only update if something changed
                if (changed)
                {
                    await _unitOfWork.AuthRoleClaims.UpdateAsync(existingClaim, cancellationToken);
                }
            }
            else
            {
                await _unitOfWork.AuthRoleClaims.AddAsync(CreateRoleClaim(role, claim), cancellationToken);
            }
        }
    }

    /// <inheritdoc />
    public async Task RemoveClaimAsync(AuthRole role, Claim claim, CancellationToken cancellationToken = new())
    {
        // there could be multiple claims of the same type with different values
        IReadOnlyList<AuthRoleClaim> existingClaims
            = await _unitOfWork.AuthRoleClaims.GetByRoleIdAndClaimTypeWithLocalChangesAsync(
                role.Id,
                claim.Type,
                cancellationToken);

        AuthRoleClaim? existingClaim = existingClaims.FirstOrDefault(c => string.Equals(
            c.ClaimValue,
            claim.Value,
            StringComparison.Ordinal));
        if (existingClaim != null)
        {
            await _unitOfWork.AuthRoleClaims.RemoveAsync(existingClaim, cancellationToken);
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        // we don't own the DbContext, so we don't dispose it
    }

    /// <inheritdoc />
    public async Task<IdentityResult> CreateAsync(AuthRole role, CancellationToken cancellationToken)
    {
        await _unitOfWork.AuthRoles.AddAsync(role, cancellationToken);
        return IdentityResult.Success;
    }

    /// <inheritdoc />
    public async Task<IdentityResult> UpdateAsync(AuthRole role, CancellationToken cancellationToken)
    {
        await _unitOfWork.AuthRoles.UpdateAsync(role, cancellationToken);
        return IdentityResult.Success;
    }

    /// <inheritdoc />
    public async Task<IdentityResult> DeleteAsync(AuthRole role, CancellationToken cancellationToken)
    {
        await _unitOfWork.AuthRoles.RemoveAsync(role, cancellationToken);
        return IdentityResult.Success;
    }

    /// <inheritdoc />
    public Task<string> GetRoleIdAsync(AuthRole role, CancellationToken cancellationToken)
    {
        return Task.FromResult(role.Id.ToString(null, CultureInfo.InvariantCulture));
    }

    /// <inheritdoc />
    public Task<string?> GetRoleNameAsync(AuthRole role, CancellationToken cancellationToken)
    {
        return Task.FromResult<string?>(role.Name);
    }

    /// <inheritdoc />
    public Task SetRoleNameAsync(AuthRole role, string? roleName, CancellationToken cancellationToken)
    {
        role.Name = roleName ?? string.Empty;
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task<string?> GetNormalizedRoleNameAsync(AuthRole role, CancellationToken cancellationToken)
    {
        return Task.FromResult(role.NormalizedName);
    }

    /// <inheritdoc />
    public Task SetNormalizedRoleNameAsync(AuthRole role, string? normalizedName, CancellationToken cancellationToken)
    {
        role.NormalizedName = normalizedName ?? string.Empty;
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public async Task<AuthRole?> FindByIdAsync(string roleId, CancellationToken cancellationToken)
    {
        return await _unitOfWork.AuthRoles.GetByIdAsync(
            Guid.Parse(roleId, CultureInfo.InvariantCulture),
            cancellationToken: cancellationToken);
    }

    /// <inheritdoc />
    public async Task<AuthRole?> FindByNameAsync(string normalizedRoleName, CancellationToken cancellationToken)
    {
        return await _unitOfWork.AuthRoles.GetByRoleNameWithLocalChangesAsync(
            normalizedRoleName,
            cancellationToken: cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<AuthRole>> FindByNamesAsync(
        IReadOnlyList<string> normalizedRoleNames,
        CancellationToken cancellationToken = default)
    {
        return await _unitOfWork.AuthRoles.GetByRoleNamesAsync(
            normalizedRoleNames,
            cancellationToken: cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<AuthRole>> GetRolesAsync(CancellationToken cancellationToken = default)
    {
        return await _unitOfWork.AuthRoles.GetAllAsync(cancellationToken: cancellationToken);
    }

    /// <summary>Creates an entity representing a role claim.</summary>
    /// <param name="role">The associated role.</param>
    /// <param name="claim">The associated claim.</param>
    /// <returns>The role claim entity.</returns>
    private static AuthRoleClaim CreateRoleClaim(AuthRole role, Claim claim)
    {
        return new() { RoleId = role.Id, ClaimType = claim.Type, ClaimValue = claim.Value };
    }
}
