using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Primitives;
using OpenIddict.Abstractions;
using OpenIddict.Server.AspNetCore;
using Gachnang.Auth.AuthApplications;
using Gachnang.Auth.AuthAuthorizations;
using Gachnang.Auth.AuthTenants;
using Gachnang.Auth.AuthUsers;
using Gachnang.Core.Extensions;
using Gachnang.Core.Identity;
using Gachnang.Core.StronglyTypedIds;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace Gachnang.Auth.Pages.Account;

[Authorize]
public class ConsentModel : PageModel
{
    public const string SubmitAccept = "submit.Accept";
    public const string SubmitDeny = "submit.Deny";
    private readonly IAuthApplicationManager _applicationManager;
    private readonly IAuthenticationState _authenticationState;
    private readonly IAuthAuthorizationManager _authorizationManager;
    private readonly IAuthUnitOfWork _unitOfWork;

    private readonly IAuthUserManager _userManager;

    public ConsentModel(
        IAuthUserManager userManager,
        IAuthApplicationManager applicationManager,
        IAuthAuthorizationManager authorizationManager,
        IAuthUnitOfWork unitOfWork,
        IAuthenticationState authenticationState)
    {
        _userManager = userManager;
        _applicationManager = applicationManager;
        _authorizationManager = authorizationManager;
        _unitOfWork = unitOfWork;
        _authenticationState = authenticationState;
    }

    public string? ApplicationName { get; set; }

    public string? Scope { get; set; }

    private OpenIddictRequest GetOpenIddictRequest()
    {
        return new(GetParameters(HttpContext));
    }

    public async Task<IActionResult> OnGetAsync()
    {
        OpenIddictRequest request = GetOpenIddictRequest();

        // Retrieve the application details from the database.
        AuthApplication application = await _applicationManager.FindByClientIdAsync(request.ClientId!) ??
                                      throw new InvalidOperationException(
                                          "Details concerning the calling client application cannot be found.");

        ApplicationName =
            await _applicationManager.GetLocalizedDisplayNameAsync(application, HttpContext.RequestAborted);
        Scope = request.Scope;

        string? consentType = await _applicationManager.GetConsentTypeAsync(application, HttpContext.RequestAborted);
        if (consentType?.Equals(ConsentTypes.Implicit) == true)
        {
            return RedirectToAuthentification();
        }

        if (consentType?.Equals(ConsentTypes.External) == true)
        {
            // Retrieve the profile of the logged in user.
            AuthUser user = await _userManager.GetUserAsync(User) ??
                            throw new InvalidOperationException("The user details cannot be retrieved.");

            // test if we need to ask for consent
            List<AuthAuthorization> authorizations = await _authorizationManager
                .FindAsync(
                    user.Id.ToString(),
                    application.Id.ToString(),
                    Statuses.Valid,
                    AuthorizationTypes.Permanent,
                    request.GetScopes(),
                    HttpContext.RequestAborted)
                .ToListAsync(HttpContext.RequestAborted);

            if (authorizations.Count > 0)
            {
                return RedirectToAuthentification();
            }
        }

        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (HttpContext.Request.Form.TryGetValue(SubmitAccept, out StringValues _))
        {
            return await OnAcceptAsync();
        }

        if (HttpContext.Request.Form.TryGetValue(SubmitDeny, out StringValues _))
        {
            return await OnDenyAsync();
        }

        return Page();
    }

    public Task<IActionResult> OnDenyAsync()
    {
        return Task.FromResult<IActionResult>(Forbid(OpenIddictServerAspNetCoreDefaults.AuthenticationScheme));
    }

    public async Task<IActionResult> OnAcceptAsync()
    {
        if (!_authenticationState.IsAuthenticated)
        {
            return Forbid();
        }

        OpenIddictRequest request = GetOpenIddictRequest();

        // Retrieve the profile of the logged in user.
        AuthUser user = await _userManager.GetUserAsync(User) ??
                        throw new InvalidOperationException("The user details cannot be retrieved.");

        // Retrieve the application details from the database.
        AuthApplication application = await _applicationManager.FindByClientIdAsync(request.ClientId!) ??
                                      throw new InvalidOperationException(
                                          "Details concerning the calling client application cannot be found.");

        // Create the claims-based identity that will OpenIddict will use to generate tokens and create a permanent authorization to avoid requiring explicit consent
        // for future authorization or token requests containing the same scopes.
        await using (await _unitOfWork.BeginAsync(HttpContext.RequestAborted))
        {
            await _authorizationManager.AuthorizeAsync(
                user,
                application,
                request.GetScopes(),
                cancellationToken: HttpContext.RequestAborted);

            await _unitOfWork.CommitAsync(HttpContext.RequestAborted);
        }

        // when userTenant not set, display the tenant-choose form to the user.
        AuthUserTenant? userTenant = await GetUserTenantAsync(User, HttpContext, HttpContext.RequestAborted);
        if (userTenant is null)
        {
            return LocalRedirect(
                "~/" + AuthRoutesPublic.Account.Tenant + QueryString.Create(GetParameters(HttpContext)));
        }

        return RedirectToAuthentification();
    }

    private static async Task<AuthUserTenant?> GetUserTenantAsync(
        ClaimsPrincipal resultPrincipal,
        HttpContext httpContext,
        CancellationToken cancellationToken = default)
    {
        UserId? userId = resultPrincipal.GetUserId();
        TenantId? tenantId = resultPrincipal.GetTenantId();
        if (!userId.HasValue || !tenantId.HasValue)
        {
            // user or tenant is not set
            return null;
        }

        IAuthTenantManager tenantManager = httpContext.RequestServices.GetRequiredService<IAuthTenantManager>();
        return await tenantManager.GetUserTenantByUserIdAndTenantIdAsync(
            userId.Value,
            tenantId.Value,
            true,
            cancellationToken);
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

    public IActionResult RedirectToAuthentification()
    {
        return LocalRedirect(
            "~/" + AuthRoutesPublic.Connect.Authorization + QueryString.Create(GetParameters(HttpContext)));
    }
}