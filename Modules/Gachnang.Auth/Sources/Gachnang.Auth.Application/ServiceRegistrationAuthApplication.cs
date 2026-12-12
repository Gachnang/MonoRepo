using System.Diagnostics.CodeAnalysis;
using System.Security.Cryptography.X509Certificates;
using Gachnang.Auth.AuthApplications;
using Gachnang.Auth.AuthAuthorizations;
using Gachnang.Auth.AuthRights;
using Gachnang.Auth.AuthRoles;
using Gachnang.Auth.AuthScopes;
using Gachnang.Auth.AuthTenants;
using Gachnang.Auth.AuthTokens;
using Gachnang.Auth.AuthUsers;
using Gachnang.Auth.Contexts;
using Gachnang.Auth.Identity;
using Gachnang.Auth.Shedulers;
using Gachnang.Core;
using Gachnang.Core.Extensions;
using Gachnang.Core.Identity;
using Hangfire;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using OpenIddict.Abstractions;
using OpenIddict.Core;

namespace Gachnang.Auth;

/// <summary>Provides extension methods for <see cref="IServiceCollection" /> to register Gachnang.Auth.Application.</summary>
public static class ServiceRegistrationAuthApplication
{
    /// <summary>Adds the Gachnang.Auth.Application services to the specified <see cref="IServiceCollection" />.</summary>
    /// <param name="serviceCollection">The <see cref="IServiceCollection" /> to add services to.</param>
    /// <param name="withSheduler">A value indicating whether to include sheduler services.</param>
    /// <returns>The same service collection so that multiple calls can be chained.</returns>
    public static IServiceCollection AddGachnangAuthApplication(
        this IServiceCollection serviceCollection,
        bool withSheduler)
    {
        IConfiguration configuration = serviceCollection.GetConfiguration();
        return withSheduler
            ? serviceCollection.AddGachnangAuthApplicationWithSheduler(configuration)
            : serviceCollection.AddGachnangAuthApplicationServices(configuration);
    }

    private static IServiceCollection AddGachnangAuthApplicationWithSheduler(
        this IServiceCollection serviceCollection,
        IConfiguration configuration)
    {
        // shedulers
        serviceCollection.Configure<OpenIddictCleanupJobOptions>(
            configuration.GetSection(nameof(OpenIddictCleanupJobOptions)));

        return serviceCollection
            // dependencies
            .AddGachnangCoreShedulers((_, options) => options.Queues = [.. options.Queues, "auth"])
            // auth
            .AddGachnangAuthApplicationServices(configuration);
    }

    [SuppressMessage(
        "MA0051",
        "MA0051",
        Justification
            = "Conventional service registration pattern; splitting would scatter related registrations across multiple methods, making it harder to see what's registered for this module.")]
    private static IServiceCollection AddGachnangAuthApplicationServices(
        this IServiceCollection serviceCollection,
        IConfiguration configuration)
    {
        // get the AuthOptions
        serviceCollection.Configure<AuthOptions>(configuration.GetSection(nameof(AuthOptions)));
        AuthOptions authOptions = configuration.GetSection(nameof(AuthOptions)).Get<AuthOptions>() ?? new AuthOptions();

        // Register the Identity services
        serviceCollection
            .AddIdentity<AuthUser, AuthRole>(identityOptions =>
            {
                // ClaimsIdentity
                identityOptions.ClaimsIdentity.UserIdClaimType = GachnangClaimTypes.UserId;
                identityOptions.ClaimsIdentity.UserNameClaimType = GachnangClaimTypes.UserName;
                identityOptions.ClaimsIdentity.EmailClaimType = GachnangClaimTypes.Email;
                identityOptions.ClaimsIdentity.RoleClaimType = GachnangClaimTypes.Role;
                identityOptions.ClaimsIdentity.SecurityStampClaimType = GachnangClaimTypes.SecurityStamp;

                // Bind options to configuration
                identityOptions.User = authOptions.User;
                identityOptions.Password = authOptions.Password;
                identityOptions.Lockout = authOptions.Lockout;
                identityOptions.SignIn = authOptions.SignIn;
            })
            .AddDefaultTokenProviders()
            .AddClaimsPrincipalFactory<AuthUserClaimsPrincipalFactory>()
            .AddSignInManager()
            .AddApiEndpoints();

        // The "AddClaimsPrincipalFactory" above registers the service "IAuthUserClaimsPrincipalFactory" already as scoped
        serviceCollection.AddTransient<IAuthUserClaimsPrincipalFactory>(sp =>
            sp.GetRequiredService<IUserClaimsPrincipalFactory<AuthUser>>() as IAuthUserClaimsPrincipalFactory ??
            throw new InvalidOperationException(
                $"The implementation of registered service {nameof(IUserClaimsPrincipalFactory<AuthUser>)} is not {nameof(IAuthUserClaimsPrincipalFactory)}"));

        serviceCollection.ConfigureApplicationCookie(opts =>
        {
            opts.LoginPath = CookieAuthenticationDefaults.LoginPath;
            opts.LogoutPath = CookieAuthenticationDefaults.LogoutPath;
            opts.AccessDeniedPath = CookieAuthenticationDefaults.AccessDeniedPath;

            opts.ExpireTimeSpan = TimeSpan.FromHours(authOptions.CookieAuthenticationOptions.ExpireTimeSpanInHours);
            opts.SlidingExpiration = authOptions.CookieAuthenticationOptions.SlidingExpiration;
        });

        // OpenIddict => We break our default dependency chain here because OpenIddict needs access to the DbContext
        serviceCollection
            .AddOpenIddict()
            // Register the OpenIddict core components.
            .AddCore(options =>
            {
                // Configure OpenIddict to use the Entity Framework Core stores and models
                options
                    .UseEntityFrameworkCore()
                    .UseDbContext<AuthDbContext>()
                    .ReplaceDefaultEntities<AuthApplication, AuthAuthorization, AuthScope, AuthToken, Guid>();
            })
            // Register the OpenIddict server components.
            .AddServer(options =>
            {
                // bind endpoints
                options
                    .SetAuthorizationEndpointUris(AuthRoutesPublic.Connect.Authorization)
                    .SetEndSessionEndpointUris(AuthRoutesPublic.Connect.EndSession)
                    .SetIntrospectionEndpointUris(AuthRoutesPublic.Connect.Introspection)
                    .SetTokenEndpointUris(AuthRoutesPublic.Connect.Token)
                    .SetUserInfoEndpointUris(AuthRoutesPublic.Connect.UserInfo)
                    .SetEndUserVerificationEndpointUris(AuthRoutesPublic.Connect.EndUserVerification)
                    .SetConfigurationEndpointUris(".well-known/openid-configuration")
                    .SetRevocationEndpointUris(AuthRoutesPublic.Connect.Revocation);

                options.Configure(o =>
                {
                    // apply options from configuration
                    o.Issuer = authOptions.Token.Issuer;
                    o.AccessTokenLifetime = authOptions.Token.AccessTokenLifetime;
                    o.RefreshTokenLifetime = authOptions.Token.RefreshTokenLifetime;
                    o.AuthorizationCodeLifetime = authOptions.Token.AuthorizationCodeLifetime;
                    o.IdentityTokenLifetime = authOptions.Token.IdentityTokenLifetime;
                    o.RequestTokenLifetime = authOptions.Token.RequestTokenLifetime;
                    o.RefreshTokenReuseLeeway = authOptions.Token.RefreshTokenReuseLeeway;
                });

                // when integration with third-party APIs/resource servers is desired
                options.DisableAccessTokenEncryption();

                // Mark all defined scopes as supported scopes.
                options.RegisterScopes(GachnangScopes.AllScopes);

                // When using third-party APIs/resource servers, we need to disable the scope validation
                options.DisableScopeValidation();

                // set authorization flow
                options.AllowAuthorizationCodeFlow().AllowRefreshTokenFlow().RequireProofKeyForCodeExchange();

                // Register the signing and encryption credentials.
                // https://documentation.openiddict.com/configuration/encryption-and-signing-credentials.html
                // OpenIdDict uses two types of credentials to secure the token it issues.
                // 1.Encryption credentials are used to ensure the content of tokens cannot be read by malicious parties
                if (!string.IsNullOrEmpty(authOptions.Token.EncryptionCertificatePath))
                {
                    options.AddEncryptionCertificate(
                        GetCertificate(
                            authOptions.Token.EncryptionCertificatePath,
                            authOptions.Token.EncryptionCertificateKey));
                }
                else
                {
                    options.AddDevelopmentEncryptionCertificate();
                }

                //2.Signing credentials are used to protect against tampering
                if (!string.IsNullOrEmpty(authOptions.Token.SigningCertificatePath))
                {
                    options.AddSigningCertificate(
                        GetCertificate(
                            authOptions.Token.SigningCertificatePath,
                            authOptions.Token.SigningCertificateKey));
                }
                else
                {
                    options.AddDevelopmentSigningCertificate();
                }

                // Register the ASP.NET Core host and configure the ASP.NET Core-specific options.
                options
                    .UseAspNetCore()
                    .EnableAuthorizationEndpointPassthrough()
                    .EnableEndSessionEndpointPassthrough()
                    .EnableTokenEndpointPassthrough()
                    .EnableUserInfoEndpointPassthrough()
                    .EnableEndUserVerificationEndpointPassthrough()
                    .EnableStatusCodePagesIntegration();
            })
            // Register the OpenIddict validation components.
            .AddValidation(options =>
            {
                // Import the configuration from the local OpenIddict server instance.
                options.UseLocalServer();

                // Register the System.Net.Http integration.
                options.UseSystemNetHttp();

                // Register the ASP.NET Core host.
                options.UseAspNetCore();
            });

        return serviceCollection
            .AddGachnangCoreApplication()
            .AddGachnangAuthPersistence()
            .AddGachnangAuthApplicationContractPrivate()
            // The stores from microsoft added by "AddEntityFrameworkStores" are limited when not using the "IdentityDbContext",
            // so we need to add the stores manually. Also note that all the entities use Guid as key because of the stores.
            // The default stores bypass our own repositories and use the DbContext directly and auto save because of compatibility with the Identity framework: That's why we implement our own stores.
            // IAuthUserStore
            .AddScoped<IAuthUserStore, AuthUserStore>()
            .AddForward<IUserStore<AuthUser>, IAuthUserStore>()
            .AddForward<IProtectedUserStore<AuthUser>, IAuthUserStore>()
            .AddForward<IUserRoleStore<AuthUser>, IAuthUserStore>()
            .AddForward<IUserLoginStore<AuthUser>, IAuthUserStore>()
            .AddForward<IUserClaimStore<AuthUser>, IAuthUserStore>()
            .AddForward<IUserPasswordStore<AuthUser>, IAuthUserStore>()
            .AddForward<IUserSecurityStampStore<AuthUser>, IAuthUserStore>()
            .AddForward<IUserEmailStore<AuthUser>, IAuthUserStore>()
            .AddForward<IUserLockoutStore<AuthUser>, IAuthUserStore>()
            .AddForward<IUserPhoneNumberStore<AuthUser>, IAuthUserStore>()
            .AddForward<IUserTwoFactorStore<AuthUser>, IAuthUserStore>()
            .AddForward<IUserAuthenticationTokenStore<AuthUser>, IAuthUserStore>()
            .AddForward<IUserAuthenticatorKeyStore<AuthUser>, IAuthUserStore>()
            .AddForward<IUserTwoFactorRecoveryCodeStore<AuthUser>, IAuthUserStore>()
            // IAuthRoleStore
            .AddScoped<IAuthRoleStore, AuthRoleStore>()
            .AddForward<IRoleStore<AuthRole>, IAuthRoleStore>()
            .AddForward<IRoleClaimStore<AuthRole>, IAuthRoleStore>()
            // manager
            .AddScoped<AuthUserManager>()
            .AddForward<UserManager<AuthUser>, AuthUserManager>()
            .AddForward<IAuthUserManager, AuthUserManager>()
            .AddScoped<AuthRoleManager>()
            .AddForward<RoleManager<AuthRole>, AuthRoleManager>()
            .AddForward<IAuthRoleManager, AuthRoleManager>()
            .AddScoped<AuthTenantManager>()
            .AddForward<IAuthTenantManager, AuthTenantManager>()
            .AddScoped<AuthRightManager>()
            .AddForward<IAuthRightManager, AuthRightManager>()
            .AddScoped<AuthApplicationManager>()
            .AddForward<IAuthApplicationManager, AuthApplicationManager>()
            .AddForward<OpenIddictApplicationManager<AuthApplication>, AuthApplicationManager>()
            .AddForward<IOpenIddictApplicationManager, AuthApplicationManager>()
            .AddScoped<AuthAuthorizationManager>()
            .AddForward<IAuthAuthorizationManager, AuthAuthorizationManager>()
            .AddForward<OpenIddictAuthorizationManager<AuthAuthorization>, AuthAuthorizationManager>()
            .AddForward<IOpenIddictAuthorizationManager, AuthAuthorizationManager>()
            .AddScoped<AuthScopeManager>()
            .AddForward<IAuthScopeManager, AuthScopeManager>()
            .AddForward<OpenIddictScopeManager<AuthScope>, AuthScopeManager>()
            .AddForward<IOpenIddictScopeManager, AuthScopeManager>()

            // services
            .AddScoped<AuthRoleService>()
            .AddForward<IAuthRoleServicePublic, AuthRoleService>()
            .AddForward<IAuthRoleServicePrivate, AuthRoleService>()
            .AddScoped<AuthRightService>()
            .AddForward<IAuthRightServicePublic, AuthRightService>()
            .AddForward<IAuthRightServicePrivate, AuthRightService>()
            .AddScoped<AuthRoleRightService>()
            .AddForward<IAuthRoleRightServicePrivate, AuthRoleRightService>()
            .AddScoped<AuthRoleRoleRightService>()
            .AddForward<IAuthRoleRoleRightServicePrivate, AuthRoleRoleRightService>()
            .AddScoped<IAuthEmailSender, AuthEmailSender>()
            .AddScoped<AuthUserService>()
            .AddForward<IAuthUserServicePublic, AuthUserService>()
            .AddForward<IAuthUserServicePrivate, AuthUserService>()
            .AddScoped<AuthTenantService>()
            .AddForward<IAuthTenantServicePrivate, AuthTenantService>()

            // services 
            .AddScoped<IAuthorisation, Authorisation>();
    }

    private static X509Certificate2 GetCertificate(string path, string? key)
    {
        byte[] encryptionKeyBytes = File.ReadAllBytes(path);
        X509ContentType certType = X509Certificate2.GetCertContentType(encryptionKeyBytes);

        // ReSharper disable once SwitchExpressionHandlesSomeKnownEnumValuesWithExceptionInDefault
        return certType switch
               {
                   X509ContentType.Pfx => X509CertificateLoader.LoadPkcs12(
                       encryptionKeyBytes,
                       key,
                       X509KeyStorageFlags.MachineKeySet | X509KeyStorageFlags.EphemeralKeySet),
                   X509ContentType.Cert => X509CertificateLoader.LoadCertificate(encryptionKeyBytes),
                   _ => throw new InvalidOperationException(
                       "Invalid encryption certificate: Only a Pkcs12, Pfx or unencrypted X.509 certificate is supported"),
               };
    }

    /// <summary>Configures the application to use Gachnang.Auth.Application.</summary>
    /// <param name="app">
    ///     The application builder is used to configure middleware components in the request processing
    ///     pipeline.
    /// </param>
    public static IApplicationBuilder UseGachnangAuthApplication(this IApplicationBuilder app)
    {
        // shedulers
        app.UseGachnangCoreShedulers();

        OpenIddictCleanupJobOptions cleanupJobOptions
            = app.ApplicationServices.GetRequiredService<IOptions<OpenIddictCleanupJobOptions>>().Value;
        IRecurringJobManager recurringJobManager = app.ApplicationServices.GetRequiredService<IRecurringJobManager>();

        recurringJobManager.AddOrUpdate<OpenIddictCleanupJob>(
            nameof(OpenIddictCleanupJob),
            job => job.ExecuteAsync(CancellationToken.None),
            cleanupJobOptions.CronExpression);

        return app;
    }
}
