using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SignInResult = Microsoft.AspNetCore.Identity.SignInResult;

namespace Gachnang.Auth.Pages.Account;

[AllowAnonymous]
public abstract class LoginWith2FaModel : PageModel
{
    [BindProperty]
    public InputModel Input { get; set; } = new();

    public bool RememberMe { get; set; }

    public string? ReturnUrl { get; set; }

    public virtual Task<IActionResult> OnGetAsync(bool rememberMe, string? returnUrl = null)
    {
        throw new NotImplementedException();
    }

    public virtual Task<IActionResult> OnPostAsync(bool rememberMe, string? returnUrl = null)
    {
        throw new NotImplementedException();
    }

    public class InputModel
    {
        [Required]
        [StringLength(
            7,
            ErrorMessage = "The {0} must be at least {2} and at max {1} characters long.",
            MinimumLength = 6)]
        [DataType(DataType.Text)]
        [Display(Name = "Authenticator code")]
        public string TwoFactorCode { get; set; } = string.Empty;

        [Display(Name = "Remember this machine")]
        public bool RememberMachine { get; set; }
    }
}

public class LoginWith2FaModel<TUser, TKey> : LoginWith2FaModel
    where TUser : IdentityUser<TKey>, new()
    where TKey : IEquatable<TKey>
{
    private readonly ILogger<LoginWith2FaModel> _logger;
    private readonly SignInManager<TUser> _signInManager;

    /// <summary>Initializes a new instance of the <see cref="LoginWith2FaModel{TUser, TKey}" /> class.</summary>
    /// <param name="signInManager">The sign-in manager used to load the two-factor authentication user and sign the user in.</param>
    /// <param name="logger">The logger instance used to log two-factor authentication sign-in events.</param>
    public LoginWith2FaModel(SignInManager<TUser> signInManager, ILogger<LoginWith2FaModel> logger)
    {
        _signInManager = signInManager;
        _logger = logger;
    }

    public override async Task<IActionResult> OnGetAsync(bool rememberMe, string? returnUrl = null)
    {
        // Ensure the user has gone through the username & password screen first
        _ = await _signInManager.GetTwoFactorAuthenticationUserAsync() ??
            throw new InvalidOperationException("Unable to load two-factor authentication user.");

        ReturnUrl = returnUrl;
        RememberMe = rememberMe;

        return Page();
    }

    public override async Task<IActionResult> OnPostAsync(bool rememberMe, string? returnUrl = null)
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        returnUrl ??= Url.Content("~/");

        _ = await _signInManager.GetTwoFactorAuthenticationUserAsync() ??
            throw new InvalidOperationException("Unable to load two-factor authentication user.");

        string authenticatorCode = Input.TwoFactorCode.Replace(" ", string.Empty).Replace("-", string.Empty);

        SignInResult result = await _signInManager.TwoFactorAuthenticatorSignInAsync(
            authenticatorCode,
            rememberMe,
            Input.RememberMachine);

        if (result.Succeeded)
        {
            _logger.LogInformation("User logged in with 2fa.");
            return LocalRedirect(returnUrl);
        }

        if (result.IsLockedOut)
        {
            _logger.LogWarning("User account locked out.");
            return RedirectToPage("./Lockout");
        }

        _logger.LogWarning("Invalid authenticator code entered by user");
        ModelState.AddModelError(string.Empty, "Invalid authenticator code.");
        return Page();
    }
}
