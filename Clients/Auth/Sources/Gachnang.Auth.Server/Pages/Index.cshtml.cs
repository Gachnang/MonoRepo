using Gachnang.Core.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Gachnang.Auth.Pages;

public class IndexModel : PageModel
{
    private readonly IAuthenticationState _authenticationState;
    private readonly ILogger<IndexModel> _logger;

    public IndexModel(IAuthenticationState authenticationState, ILogger<IndexModel> logger)
    {
        _authenticationState = authenticationState;
        _logger = logger;
    }

    public IActionResult OnGet()
    {
        if (_authenticationState.IsAuthenticated)
        {
            return Page();
        }

        return Redirect("~/Account/Login");
    }
}
