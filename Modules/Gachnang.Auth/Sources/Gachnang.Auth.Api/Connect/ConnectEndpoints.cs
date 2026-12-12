using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Security.Claims;
using Gachnang.Auth.AuthApplications;
using Gachnang.Auth.AuthAuthorizations;
using Gachnang.Auth.AuthRoles;
using Gachnang.Auth.AuthTenants;
using Gachnang.Auth.AuthUsers;
using Gachnang.Core.Api;
using Gachnang.Core.Extensions;
using Gachnang.Core.Filters;
using Gachnang.Core.Identity;
using Gachnang.Core.StronglyTypedIds;
using Microsoft.AspNetCore;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Primitives;
using OpenIddict.Abstractions;
using OpenIddict.Server.AspNetCore;
using static OpenIddict.Abstractions.OpenIddictConstants;
using StatusCodes = Microsoft.AspNetCore.Http.StatusCodes;

namespace Gachnang.Auth.Connect;

/// <summary>Defines the endpoints for <see cref="Connect" /> used by OpenID.</summary>
internal static class ConnectEndpoints
{
    /// <summary>Maps the openid connect endpoints on the provided route builder.</summary>
    /// <param name="routeBuilder">Used to configure the routing for the API endpoints.</param>
    public static void MapConnectEndpoints(this IEndpointRouteBuilder routeBuilder)
    {
        AuthorizeProduces(routeBuilder.MapGet(AuthRoutesPublic.Connect.Authorization, AuthorizeAsync));
        AuthorizeProduces(routeBuilder.MapPost(AuthRoutesPublic.Connect.Authorization, AuthorizeAsync));

        routeBuilder
            .MapPost(AuthRoutesPublic.Connect.Token, TokenAsync)
            .WithTags(nameof(Connect))
            .Produces(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        static void AuthorizeProduces(RouteHandlerBuilder builder)
        {
            builder
                .WithTags(nameof(Connect))
                .Produces(StatusCodes.Status302Found)
                .ProducesProblem(StatusCodes.Status403Forbidden);
        }
    }

    private static IResult SignIn(ClaimsPrincipal principal, string authenticationScheme)
    {
        // Sign in the user and issue the access/identity tokens.
        return Results.SignIn(principal, null, authenticationScheme);
    }

    private static IResult Forbid(string error, string errorDescription)
    {
        return Results.Forbid(
            new(
                new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase)
                {
                    [OpenIddictServerAspNetCoreConstants.Properties.Error] = error,
                    [OpenIddictServerAspNetCoreConstants.Properties.ErrorDescription] = errorDescription,
                }),
            [OpenIddictServerAspNetCoreDefaults.AuthenticationScheme]);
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

    private static async Task<IResult> TokenAsync(
        HttpContext httpContext,
        CancellationToken cancellationToken = default)
    {
        OpenIddictRequest request = httpContext.GetOpenIddictServerRequest() ??
            throw new InvalidOperationException("The OpenID Connect request cannot be retrieved.");

        cancellationToken.ThrowIfCancellationRequested();

        if (request.IsAuthorizationCodeGrantType() || request.IsRefreshTokenGrantType())
        {
            // Retrieve the claims principal stored in the authorization code/refresh token.
            AuthenticateResult result
                = await httpContext.AuthenticateAsync(OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);

            // Retrieve the user profile corresponding to the authorization code/refresh token.
            string? userId = result.Principal?.GetClaim(GachnangClaimTypes.UserId);
            if (userId == null)
            {
                return Forbid(Errors.AccessDenied, "The token is no longer valid.");
            }

            // disable tenant filter to be able to retrieve user even if no tenant is selected yet
            IDatabaseFilters databaseFilters = httpContext.RequestServices.GetRequiredService<IDatabaseFilters>();
            using IDisposable _ = databaseFilters.OwnedByTenant.Disable();

            UserManager<AuthUser> userManager = httpContext.RequestServices.GetRequiredService<UserManager<AuthUser>>();
            AuthUser? user = await userManager.FindByIdAsync(userId);
            if (user == null)
            {
                return Forbid(Errors.AccessDenied, "The token is no longer valid.");
            }

            // Ensure the user is still allowed to sign in.
            SignInManager<AuthUser> signInManager
                = httpContext.RequestServices.GetRequiredService<SignInManager<AuthUser>>();
            if (!await signInManager.CanSignInAsync(user))
            {
                return Forbid(Errors.AccessDenied, "The user is no longer allowed to sign in.");
            }

            ClaimsPrincipal identity = result.Principal!;
            identity.SetDestinations(GetClaimDestinations);

            // Returning a SignInResult will ask OpenIddict to issue the appropriate access/identity tokens.
            return SignIn(new(identity), OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
        }

        throw new InvalidOperationException("The specified grant type is not supported.");
    }

    private static List<KeyValuePair<string, StringValues>> GetParameters(HttpContext httpContext)
    {
        return httpContext
            .GetRequestParameters()
            .Where(static parameter => !string.Equals(
                parameter.Key,
                Parameters.Prompt,
                StringComparison.OrdinalIgnoreCase))
            .ToList();
    }

    private static IResult Challenge(HttpContext httpContext, OpenIddictRequest request)
    {
        // If the client application requested promptless authentication,
        // return an error indicating that the user is not logged in.
        if (request.HasPromptValue(PromptValues.None))
        {
            return Forbid(Errors.LoginRequired, "The user is not logged in.");
        }

        // To avoid endless login -> authorization redirects, the prompt=login flag
        // is removed from the authorization request payload before redirecting the user.
        string prompt = string.Join(" ", request.GetPromptValues().Remove(PromptValues.Login, StringComparer.Ordinal));

        List<KeyValuePair<string, StringValues>> parameters = GetParameters(httpContext);

        parameters.Add(KeyValuePair.Create(Parameters.Prompt, new StringValues(prompt)));

        return Results.Challenge(
            new()
            {
                RedirectUri = httpContext.Request.PathBase +
                    httpContext.Request.Path +
                    QueryString.Create(parameters),
            },
            [IdentityConstants.ApplicationScheme]);
    }

    [ProducesProblem(StatusCodes.Status302Found)]
    [ProducesProblem(StatusCodes.Status403Forbidden)]
    [SuppressMessage(
        "MA0051",
        "MA0051",
        Justification
            = "46 lines over the limit of 60; the OpenIddict authorize endpoint follows the OIDC flow top to bottom (cookie authentication, login challenge on prompt or max_age, user, client application, authorizations, tenant, consent-type switch); splitting it would fragment one request pipeline that reads best as a single linear method.")]
    internal static async Task<IResult> AuthorizeAsync(
        HttpContext httpContext,
        CancellationToken cancellationToken = default)
    {
        OpenIddictRequest request = httpContext.GetOpenIddictServerRequest() ??
            throw new InvalidOperationException("The OpenID Connect request cannot be retrieved.");

        // Try to retrieve the user principal stored in the authentication cookie and redirect
        // the user agent to the login page (or to an external provider) in the following cases:
        //
        //  - If the user principal can't be extracted or the cookie is too old.
        //  - If prompt=login was specified by the client application.
        //  - If a max_age parameter was provided and the authentication cookie is not considered "fresh" enough.
        AuthenticateResult result = await httpContext.AuthenticateAsync(IdentityConstants.ApplicationScheme);

        // disable tenant filter to be able to retrieve user even if no tenant is selected yet
        IDatabaseFilters databaseFilters = httpContext.RequestServices.GetRequiredService<IDatabaseFilters>();
        using IDisposable _ = databaseFilters.OwnedByTenant.Disable();

        TimeProvider timProvider = httpContext.RequestServices.GetRequiredService<TimeProvider>();
        if (!result.Succeeded ||
            request.HasPromptValue(PromptValues.Login) ||
            (request.MaxAge != null &&
                result.Properties?.IssuedUtc != null &&
                timProvider.GetUtcNow() - result.Properties.IssuedUtc > TimeSpan.FromSeconds(request.MaxAge.Value)))
        {
            return Challenge(httpContext, request);
        }

        // Retrieve the profile of the logged-in user.
        IAuthUserManager userManager = httpContext.RequestServices.GetRequiredService<IAuthUserManager>();
        AuthUser? user = await userManager.GetUserAsync(result.Principal);
        if (user == null)
        {
            // user could be null when it got deleted, logout and redirect to the login page
            SignInManager<AuthUser> signInManager
                = httpContext.RequestServices.GetRequiredService<SignInManager<AuthUser>>();
            await signInManager.SignOutAsync();
            return Challenge(httpContext, request);
        }

        // Retrieve the application details from the database.
        IAuthApplicationManager applicationManager
            = httpContext.RequestServices.GetRequiredService<IAuthApplicationManager>();
        AuthApplication application
            = await applicationManager.FindByClientIdAsync(request.ClientId!, cancellationToken) ??
            throw new UnreachableException("Details concerning the calling client application cannot be found.");

        // Retrieve the permanent authorizations associated with the user and the calling client application.
        IAuthAuthorizationManager authorizationManager
            = httpContext.RequestServices.GetRequiredService<IAuthAuthorizationManager>();
        List<AuthAuthorization> authorizations = await authorizationManager
            .FindAsync(
                user.Id.ToString(),
                application.Id.ToString(),
                Statuses.Valid,
                AuthorizationTypes.Permanent,
                request.GetScopes(),
                cancellationToken)
            .ToListAsync(cancellationToken);

        AuthUserTenant? userTenant = await GetUserTenantAsync(
            new(user.Id),
            result.Principal,
            httpContext,
            cancellationToken);
        string? consentType = await applicationManager.GetConsentTypeAsync(application, cancellationToken);
        switch (consentType)
        {
            // If the consent is external (e.g when authorizations are granted by a sysadmin),
            // immediately return an error if no authorization can be found in the database.
            case ConsentTypes.External when authorizations.Count == 0:
                return Forbid(
                    Errors.ConsentRequired,
                    "The logged in user is not allowed to access this client application.");

            // If the consent is implicit or if an authorization was found
            case ConsentTypes.Implicit:
            case ConsentTypes.External when authorizations.Count > 0:
            case ConsentTypes.Explicit when authorizations.Count > 0 && !request.HasPromptValue(PromptValues.Consent):
                // Create the claims-based identity that will OpenIddict will use to generate tokens and create a permanent authorization to avoid requiring explicit consent
                // for future authorization or token requests containing the same scopes.
                ClaimsPrincipal principal = await authorizationManager.AuthorizeAsync(
                    user,
                    application,
                    request.GetScopes(),
                    userTenant,
                    cancellationToken);

                // when userTenant not set, display the tenant-choose form to the user if not ServiceAccount
                if (userTenant is null && !principal.IsInRole(AuthRoleConsts.ServiceAccountRoleName))
                {
                    return Results.LocalRedirect(
                        "~/" + AuthRoutesPublic.Account.Tenant + QueryString.Create(GetParameters(httpContext)));
                }

                return SignIn(principal, OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);

            // At this point, no authorization was found in the database and an error must be returned
            // if the client application specified prompt=none in the authorization request.
            case ConsentTypes.Explicit when request.HasPromptValue(PromptValues.None):
            case ConsentTypes.Systematic when request.HasPromptValue(PromptValues.None):
                return Forbid(Errors.ConsentRequired, "Interactive user consent is required.");

            // In every other case, we need to display the consent form to the user.
            default:
                return Results.LocalRedirect(
                    "~/" + AuthRoutesPublic.Account.Consent + QueryString.Create(GetParameters(httpContext)));
        }
    }

    private static async Task<AuthUserTenant?> GetUserTenantAsync(
        UserId userId,
        ClaimsPrincipal resultPrincipal,
        HttpContext httpContext,
        CancellationToken cancellationToken = default)
    {
        // get from identity
        TenantId? tenantId = resultPrincipal.GetTenantId();

        // get from query
        if (httpContext.Request.Query.TryGetValue(nameof(TenantId), out StringValues tenantIdString) &&
            Guid.TryParse(tenantIdString, out Guid tenantIdGuid))
        {
            tenantId = new TenantId(tenantIdGuid);
        }

        if (!tenantId.HasValue)
        {
            // user or tenant is not set
            return null;
        }

        IAuthTenantManager tenantManager = httpContext.RequestServices.GetRequiredService<IAuthTenantManager>();
        return await tenantManager.GetUserTenantByUserIdAndTenantIdAsync(
            userId,
            tenantId.Value,
            true,
            cancellationToken);
    }
}
