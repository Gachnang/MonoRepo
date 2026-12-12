using System.Diagnostics;
using System.Security.Claims;
using Gachnang.Core.Identity;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Gachnang.Core.Middlewares;

/// <summary>Middleware for managing the authentication state.</summary>
internal sealed class AuthenticationStateMiddleware : IMiddleware
{
    /// <summary>Invokes the middleware performing authentication state set.</summary>
    /// <param name="context">The <see cref="HttpContext" />.</param>
    /// <param name="next">The delegate representing the remaining middleware in the request pipeline.</param>
    /// <returns>A <see cref="Task" /> that represents the execution of this middleware.</returns>
    public async Task InvokeAsync(HttpContext context, RequestDelegate next)
    {
        ClaimsPrincipal user = context.User;
        IAuthenticationState authenticationState = context.RequestServices.GetRequiredService<IAuthenticationState>();

        // set user to authenticationState
        using (authenticationState.Change(new(user)))
        {
            IDisposable? loggerScope = null;
            try
            {
                // Add user info to Log and Activity context
                if (user.Identity != null && user.Identity.IsAuthenticated)
                {
                    Dictionary<string, object?> loggerContext = new(StringComparer.Ordinal);

                    const string tagUserId = $"User.{nameof(authenticationState.UserId)}";
                    Activity.Current?.SetTag(tagUserId, authenticationState.UserId);
                    loggerContext.Add(tagUserId, authenticationState.UserId);

                    const string tagTenantId = $"User.{nameof(authenticationState.TenantId)}";
                    Activity.Current?.SetTag(tagTenantId, authenticationState.TenantId);
                    loggerContext.Add(tagTenantId, authenticationState.TenantId);

                    if (authenticationState.ImpersonatorUserId.HasValue)
                    {
                        const string tagImpersonatorUserId = $"User.{nameof(authenticationState.ImpersonatorUserId)}";
                        Activity.Current?.SetTag(tagImpersonatorUserId, authenticationState.ImpersonatorUserId);
                        loggerContext.Add(tagImpersonatorUserId, authenticationState.ImpersonatorUserId);

                        if (authenticationState.ImpersonatorTenantId.HasValue)
                        {
                            const string tagImpersonatorTenantId
                                = $"User.{nameof(authenticationState.ImpersonatorTenantId)}";
                            Activity.Current?.SetTag(tagImpersonatorTenantId, authenticationState.ImpersonatorTenantId);
                            loggerContext.Add(tagImpersonatorTenantId, authenticationState.ImpersonatorTenantId);
                        }
                    }

                    ILogger<AuthenticationStateMiddleware> logger = context.RequestServices
                        .GetRequiredService<ILogger<AuthenticationStateMiddleware>>();
                    loggerScope = logger.BeginScope(loggerContext);
                }

                // call next in pipeline
                await next(context);
            }
            finally
            {
                loggerScope?.Dispose();
            }
        }
    }
}
