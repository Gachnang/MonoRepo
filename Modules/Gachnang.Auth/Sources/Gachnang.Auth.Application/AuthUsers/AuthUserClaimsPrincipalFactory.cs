using System.Diagnostics;
using System.Globalization;
using System.Security.Claims;
using Gachnang.Auth.AuthAuthorizations;
using Gachnang.Auth.AuthRoles;
using Gachnang.Auth.AuthTenants;
using Gachnang.Core.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using OpenIddict.Abstractions;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace Gachnang.Auth.AuthUsers;

/// <summary>Provides methods to create a claims principal for a given user.</summary>
internal sealed class AuthUserClaimsPrincipalFactory : IAuthUserClaimsPrincipalFactory
{
    private readonly IOptions<IdentityOptions> _options;
    private readonly IAuthRoleManager _roleManager;
    private readonly IAuthTenantManager _tenantManager;
    private readonly IAuthUserManager _userManager;

    public AuthUserClaimsPrincipalFactory(
        IAuthUserManager userManager,
        IAuthRoleManager roleManager,
        IAuthTenantManager tenantManager,
        IOptions<IdentityOptions> options)
    {
        _userManager = userManager;
        _roleManager = roleManager;
        _tenantManager = tenantManager;
        _options = options;
    }

    /// <inheritdoc />
    public async Task<ClaimsPrincipal> CreateAsync(AuthUser user)
    {
        return new(await GenerateClaimsAsync(user));
    }

    /// <inheritdoc />
    public async Task<ClaimsPrincipal> CreateAsync(
        AuthUser user,
        string? authenticationType,
        AuthUserTenant? userTenant = null)
    {
        return new(await GenerateClaimsAsync(user, authenticationType, userTenant));
    }

    /// <inheritdoc />
    public async ValueTask AddClaimsAsync(
        ClaimsIdentity identity,
        AuthUser user,
        AuthAuthorization? authAuthorization = null,
        AuthUserTenant? userTenant = null,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        // the ownership guard runs before any claim is resolved: a foreign membership must not leak its roles into this identity
        if (userTenant != null && userTenant.AuthUserId != user.Id)
        {
            throw new InvalidOperationException(
                $"The provided {nameof(userTenant)} with id {userTenant.Id} does not belong to the provided {nameof(user)} with id {user.Id}");
        }

        await AddCommonAsync(identity, user, cancellationToken);
        await AddEmailAsync(identity, user, cancellationToken);
        await AddUserClaimsAsync(identity, user, cancellationToken);
        await AddUserRolesAsync(identity, user, userTenant, cancellationToken);
        await AddSecurityStampAsync(identity, user, cancellationToken);

        await AddUserTenantAsync(identity, user, userTenant, cancellationToken);

        identity.SetDestinations(GetClaimDestinations);
        if (authAuthorization != null)
        {
            identity.SetAuthorizationId(authAuthorization.Id.ToString());
        }
    }

    private async Task<ClaimsIdentity> GenerateClaimsAsync(
        AuthUser user,
        string? authenticationType = null,
        AuthUserTenant? userTenant = null,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        ClaimsIdentity identity = CreateClaimsIdentity(authenticationType);
        await AddClaimsAsync(identity, user, userTenant: userTenant, cancellationToken: cancellationToken);
        return identity;
    }

    private ClaimsIdentity CreateClaimsIdentity(string? authenticationType = null)
    {
        return new(
            authenticationType ?? "Identity.Application",
            _options.Value.ClaimsIdentity.UserNameClaimType,
            _options.Value.ClaimsIdentity.RoleClaimType);
    }

    private async ValueTask AddUserTenantAsync(
        ClaimsIdentity identity,
        AuthUser user,
        AuthUserTenant? userTenant = null,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (userTenant == null)
        {
            return;
        }

        AuthTenant? tenant = await _tenantManager.GetTenantByIdAsync(userTenant.TenantId, false, cancellationToken);
        if (tenant == null)
        {
            throw new InvalidOperationException(
                $"Could not create claims for User with id {user.Id} because its Tenant with id {userTenant.TenantId} could not be found");
        }

        identity
            .SetClaim(GachnangClaimTypes.TenantId, tenant.Id.Value.ToString())
            .SetClaim(GachnangClaimTypes.TenantName, tenant.TenantName);
    }

    private async ValueTask AddCommonAsync(
        ClaimsIdentity identity,
        AuthUser user,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        Debug.Assert(
            GachnangClaimTypes.UserId.Equals(_options.Value.ClaimsIdentity.UserIdClaimType, StringComparison.Ordinal),
            $"The {nameof(IdentityOptions)} is configured wrong: {nameof(_options.Value.ClaimsIdentity.UserIdClaimType)} should be \"{GachnangClaimTypes.UserId}\"");
        string userId = await _userManager.GetUserIdAsync(user);
        identity.AddClaim(new(_options.Value.ClaimsIdentity.UserIdClaimType, userId));

        Debug.Assert(
            GachnangClaimTypes.UserName.Equals(
                _options.Value.ClaimsIdentity.UserNameClaimType,
                StringComparison.Ordinal),
            $"The {nameof(IdentityOptions)} is configured wrong: {nameof(_options.Value.ClaimsIdentity.UserNameClaimType)} should be \"{GachnangClaimTypes.UserName}\"");
        string? userName = await _userManager.GetUserNameAsync(user);
        identity.AddClaim(new(_options.Value.ClaimsIdentity.UserNameClaimType, userName!));

        identity.SetClaim(GachnangClaimTypes.PreferredUsername, user.PreferredUsername);
    }

    private async ValueTask AddSecurityStampAsync(
        ClaimsIdentity identity,
        AuthUser user,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (_userManager.SupportsUserSecurityStamp)
        {
            Debug.Assert(
                GachnangClaimTypes.SecurityStamp.Equals(
                    _options.Value.ClaimsIdentity.SecurityStampClaimType,
                    StringComparison.Ordinal),
                $"The {nameof(IdentityOptions)} is configured wrong: {nameof(_options.Value.ClaimsIdentity.SecurityStampClaimType)} should be \"{GachnangClaimTypes.SecurityStamp}\"");

            identity.AddClaim(
                new(
                    _options.Value.ClaimsIdentity.SecurityStampClaimType,
                    await _userManager.GetSecurityStampAsync(user).ConfigureAwait(false)));
        }
    }

    private async ValueTask AddEmailAsync(
        ClaimsIdentity identity,
        AuthUser user,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (_userManager.SupportsUserEmail)
        {
            string? email = await _userManager.GetEmailAsync(user);
            if (!string.IsNullOrEmpty(email))
            {
                Debug.Assert(
                    GachnangClaimTypes.Email.Equals(
                        _options.Value.ClaimsIdentity.EmailClaimType,
                        StringComparison.Ordinal),
                    $"The {nameof(IdentityOptions)} is configured wrong: {nameof(_options.Value.ClaimsIdentity.EmailClaimType)} should be \"{GachnangClaimTypes.Email}\"");
                identity.AddClaim(new(_options.Value.ClaimsIdentity.EmailClaimType, email));

                bool emailConfirmed = await _userManager.IsEmailConfirmedAsync(user);
                identity.SetClaim(
                    GachnangClaimTypes.EmailVerified,
                    emailConfirmed.ToString(CultureInfo.InvariantCulture));
            }
        }
    }

    private async ValueTask AddUserRolesAsync(
        ClaimsIdentity identity,
        AuthUser user,
        AuthUserTenant? userTenant,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (_userManager.SupportsUserRole)
        {
            Debug.Assert(
                GachnangClaimTypes.Role.Equals(_options.Value.ClaimsIdentity.RoleClaimType, StringComparison.Ordinal),
                $"The {nameof(IdentityOptions)} is configured wrong: {nameof(_options.Value.ClaimsIdentity.RoleClaimType)} should be \"{GachnangClaimTypes.Role}\"");

            IList<string> roles = await _userManager.GetRolesAsync(user);
            foreach (string roleName in roles)
            {
                identity.AddClaim(new(_options.Value.ClaimsIdentity.RoleClaimType, roleName));
                if (_roleManager.SupportsRoleClaims)
                {
                    AuthRole? role = await _roleManager.FindByNameAsync(roleName);
                    if (role != null)
                    {
                        identity.AddClaims(await _roleManager.GetClaimsAsync(role));
                    }
                }
            }

            if (userTenant == null)
            {
                return;
            }

            foreach (AuthRole tenantRole in
                     await _userManager.GetRolesForUserTenantAsync(userTenant, cancellationToken))
            {
                identity.AddClaim(new(_options.Value.ClaimsIdentity.RoleClaimType, tenantRole.Name));
                if (_roleManager.SupportsRoleClaims)
                {
                    identity.AddClaims(await _roleManager.GetClaimsAsync(tenantRole));
                }
            }
        }
    }

    private async ValueTask AddUserClaimsAsync(
        ClaimsIdentity identity,
        AuthUser user,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (_userManager.SupportsUserClaim)
        {
            identity.AddClaims(await _userManager.GetClaimsAsync(user));
        }
    }

    private static IEnumerable<string> GetClaimDestinations(Claim claim)
    {
        // Note: by default, claims are NOT automatically included in the access and identity tokens.
        // To allow OpenIddict to serialize them, you must attach them to a destination that specifies
        // whether they should be included in access tokens, in identity tokens or in both.
        if (claim.Type.Equals(GachnangClaimTypes.SecurityStamp, StringComparison.OrdinalIgnoreCase) ||
            claim.Type.Equals("AspNet.Identity.SecurityStamp", StringComparison.OrdinalIgnoreCase))
        {
            // Never include the security stamp in the access and identity tokens, as it's a secret value.
            yield break;
        }

        if (claim.Type.Equals(GachnangClaimTypes.UserId, StringComparison.OrdinalIgnoreCase))
        {
            // always add "sub"
            yield return Destinations.IdentityToken;
        }
        else if (GachnangClaimTypes.AllClaims.Contains(claim.Type, StringComparer.OrdinalIgnoreCase))
        {
            // add our claims to the IdentityToken when scope is present
            string? scope = GachnangScopes.GetScopeByClaim(claim.Type);
            if (scope != null && (claim.Subject?.HasScope(scope) ?? false))
            {
                yield return Destinations.IdentityToken;
            }
        }

        // add all claims to the AccessToken
        yield return Destinations.AccessToken;
    }
}
