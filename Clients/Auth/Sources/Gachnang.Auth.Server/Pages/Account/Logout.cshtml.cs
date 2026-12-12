using Gachnang.Auth.AuthUsers;
using Gachnang.Auth.Extensions;
using Gachnang.Core.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Gachnang.Auth.Pages.Account;

public class LogoutModel : PageModel
{
    private readonly IAuthenticationState _authenticationState;
    private readonly ILogger<LoginModel> _logger;
    private readonly SignInManager<AuthUser> _signInManager;

    public LogoutModel(
        SignInManager<AuthUser> signInManager,
        IAuthenticationState authenticationState,
        ILogger<LoginModel> logger)
    {
        _signInManager = signInManager;
        _authenticationState = authenticationState;
        _logger = logger;
    }

    public string? ReturnUrl { get; set; }

    public async Task<IActionResult> OnGetAsync(string? returnUrl = null)
    {
        ReturnUrl = returnUrl ?? Url.Content("~/");

        if (!_authenticationState.IsAuthenticated)
        {
            _logger.LogDebug("Could not log out: User is not authenticated and already logged out");
        }
        else
        {
            await _signInManager.SignOutAsync();
            _logger.LogInformation("User account {UserId} logged out successfully", _authenticationState.UserId);
        }

        return this.RedirectSafely(ReturnUrl);
    }
}
