using System.ComponentModel.DataAnnotations;
using Gachnang.Auth.AuthUsers;
using Gachnang.Auth.Extensions;
using Gachnang.Core.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SignInResult = Microsoft.AspNetCore.Identity.SignInResult;

namespace Gachnang.Auth.Pages.Account;

[AllowAnonymous]
public class LoginModel : PageModel
{
    private readonly IAuthenticationState _authenticationState;
    private readonly ILogger<LoginModel> _logger;
    private readonly SignInManager<AuthUser> _signInManager;
    private readonly TimeProvider _timeProvider;
    private readonly IAuthUnitOfWork _unitOfWork;
    private readonly IAuthUserManager _userManager;

    public LoginModel(
        SignInManager<AuthUser> signInManager,
        IAuthUserManager userManager,
        IAuthUnitOfWork unitOfWork,
        IAuthenticationState authenticationState,
        TimeProvider timeProvider,
        ILogger<LoginModel> logger)
    {
        _signInManager = signInManager;
        _userManager = userManager;
        _unitOfWork = unitOfWork;
        _authenticationState = authenticationState;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    [BindProperty]
    public InputModel Input { get; set; } = new();

    public string? ReturnUrl { get; set; }

    [TempData]
    public string? ErrorMessage { get; set; }

    [TempData]
    public DateTime? LockoutEnd { get; set; }

    public Task<IActionResult> OnGetAsync(string? returnUrl = null)
    {
        ReturnUrl = returnUrl ?? Url.Content("~/");

        if (_authenticationState.IsAuthenticated)
        {
            return Task.FromResult<IActionResult>(this.RedirectSafely(ReturnUrl));
        }

        return Task.FromResult<IActionResult>(Page());
    }

    public async Task<IActionResult> OnPostAsync(string? returnUrl = null)
    {
        ReturnUrl = returnUrl ?? Url.Content("~/");

        if (string.IsNullOrEmpty(Input.Username) || string.IsNullOrEmpty(Input.Password))
        {
            ErrorMessage = "Username and password are required.";
            return Page();
        }

        using (_ = _unitOfWork.DatabaseFilters.OwnedByTenant.Disable())
        {
            AuthUser? user = await _userManager.FindByNameAsync(Input.Username);
            if (user == null)
            {
                _logger.LogInformation("Invalid login attempt: user not found");
                ErrorMessage = "Invalid login attempt.";
                return Page();
            }

            SignInResult result = await _signInManager.PasswordSignInAsync(
                user,
                Input.Password,
                Input.RememberMe,
                true);

            if (result.Succeeded)
            {
                _logger.LogInformation("User account {UserId} logged in", user.Id);
                return this.RedirectSafely(ReturnUrl);
            }

            if (result.RequiresTwoFactor)
            {
                return RedirectToPage("./LoginWith2fa", new { ReturnUrl, Input.RememberMe });
            }

            if (result.IsLockedOut)
            {
                _logger.LogWarning("User account {UserId} is locked out", user.Id);
                ErrorMessage = "User account is locked out.";
                if (user.LockoutEnd.HasValue && user.LockoutEnd > _timeProvider.GetLocalNow())
                {
                    LockoutEnd = user.LockoutEnd.Value.DateTime;
                }

                return Page();
            }

            _logger.LogWarning("Invalid login attempt: password wrong for user {UserId}.", user.Id);
            ErrorMessage = "Invalid login attempt.";
            return Page();
        }
    }

    public class InputModel
    {
        [Required]
        [Display(Name = "Username")]
        [DataType(DataType.Text)]
        public string Username { get; set; } = string.Empty;

        [Required]
        [Display(Name = "Password")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        [Display(Name = "Remember me?")]
        public bool RememberMe { get; set; }
    }
}
