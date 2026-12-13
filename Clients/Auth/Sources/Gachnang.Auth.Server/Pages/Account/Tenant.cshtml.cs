using Gachnang.Auth.AuthRoles;
using Gachnang.Auth.AuthTenants;
using Gachnang.Auth.AuthUsers;
using Gachnang.Core.Extensions;
using Gachnang.Core.Identity;
using Gachnang.Core.StronglyTypedIds;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Primitives;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace Gachnang.Auth.Pages.Account;

public class TenantModel : PageModel
{
    // the form field name doubles as the query key GetUserTenantAsync reads after the redirect
    public const string Tenant = nameof(TenantId);
    private readonly IAuthenticationState _authenticationState;
    private readonly IAuthTenantManager _tenantManager;

    public TenantModel(IAuthenticationState authenticationState, IAuthTenantManager tenantManager)
    {
        _authenticationState = authenticationState;
        _tenantManager = tenantManager;
    }

    public Dictionary<TenantId, (AuthUserTenant UserTenant, AuthTenant Tenant)> Tenants { get; set; } = null!;

    public async Task<IActionResult> OnGetAsync()
    {
        if (!_authenticationState.IsAuthenticated)
        {
            return Forbid();
        }

        if (_authenticationState.IsInRole(AuthRoleConsts.ServiceAccountRoleName))
        {
            return RedirectToAuthentification();
        }

        await LoadTenantsAsync();

        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!_authenticationState.IsAuthenticated)
        {
            return Forbid();
        }

        await LoadTenantsAsync();

        StringValues clickedTenantId = Request.Form[Tenant];

        if (!string.IsNullOrEmpty(clickedTenantId) &&
            Guid.TryParse(clickedTenantId, out Guid tenantIdGuid) &&
            Tenants.ContainsKey(new(tenantIdGuid)))
        {
            return RedirectToAuthentification();
        }

        return Page();
    }

    private async Task LoadTenantsAsync()
    {
        IReadOnlyList<AuthUserTenant> userTenants = await _tenantManager.GetUserTenantByUserIdAsync(
            _authenticationState.UserId!.Value,
            true,
            HttpContext.RequestAborted);
        IReadOnlyList<AuthTenant> tenants = await _tenantManager.GetTenantByIdsAsync(
            userTenants.Select(ut => ut.TenantId).ToList(),
            true,
            HttpContext.RequestAborted);

        Tenants = userTenants
            .Join(
                tenants,
                userTenant => userTenant.TenantId,
                tenant => tenant.Id,
                (userTenant, tenant) => (UserTenant: userTenant, Tenant: tenant))
            .GroupBy(x => x.Tenant.Id)
            .ToDictionary(x => x.Key, x => x.First());
    }

    public IActionResult RedirectToAuthentification()
    {
        return LocalRedirect(
            "~/" + AuthRoutesPublic.Connect.Authorization + QueryString.Create(GetParameters(HttpContext)));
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
}
