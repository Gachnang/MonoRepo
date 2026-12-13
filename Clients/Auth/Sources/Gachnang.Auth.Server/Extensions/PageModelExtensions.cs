using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Gachnang.Auth.Extensions;

internal static class PageModelExtensions
{
    public static RedirectResult RedirectSafely(
        this PageModel pageModel,
        string returnUrl,
        string? returnUrlHash = null)
    {
        return new(pageModel.GetRedirectUrl(returnUrl, returnUrlHash));
    }

    private static string GetRedirectUrl(this PageModel pageModel, string returnUrl, string? returnUrlHash = null)
    {
        returnUrl = pageModel.NormalizeReturnUrl(returnUrl);

        if (!string.IsNullOrWhiteSpace(returnUrlHash))
        {
            returnUrl += returnUrlHash;
        }

        return returnUrl;
    }

    private static string NormalizeReturnUrl(this PageModel pageModel, string returnUrl)
    {
        if (string.IsNullOrEmpty(returnUrl))
        {
            return pageModel.Url.Content("~/");
        }

        if (pageModel.Url.IsLocalUrl(returnUrl))
        {
            return returnUrl;
        }

        return pageModel.Url.Content("~/");
    }
}
