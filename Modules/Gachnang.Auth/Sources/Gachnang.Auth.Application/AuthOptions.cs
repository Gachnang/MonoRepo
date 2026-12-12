using System.Diagnostics.CodeAnalysis;
using Microsoft.AspNetCore.Identity;

// ReSharper disable AutoPropertyCanBeMadeGetOnly.Global Reason: Configuration / IOptions
// ReSharper disable PropertyCanBeMadeInitOnly.Global Reason: Configuration / IOptions

namespace Gachnang.Auth;

/// <summary>Defines options for the identity system.</summary>
public sealed class AuthOptions
{
    /// <summary>Gets or sets the <see cref="TokenOptions" /> for the identity system.</summary>
    /// <value>The <see cref="TokenOptions" /> for the identity system.</value>
    public TokenOptions Token { get; set; } = new();

    /// <inheritdoc cref="Microsoft.AspNetCore.Identity.IdentityOptions.User" />
    public UserOptions User { get; set; } = new() { RequireUniqueEmail = true };

    /// <inheritdoc cref="Microsoft.AspNetCore.Identity.IdentityOptions.Password" />
    public PasswordOptions Password { get; set; } = new();

    /// <inheritdoc cref="Microsoft.AspNetCore.Identity.IdentityOptions.Lockout" />
    public LockoutOptions Lockout { get; set; } = new();

    /// <inheritdoc cref="Microsoft.AspNetCore.Identity.IdentityOptions.SignIn" />
    public SignInOptions SignIn { get; set; } = new();

    /// <summary>Defines options for cookies.</summary>
    public AuthCookieAuthenticationOptions CookieAuthenticationOptions { get; set; } = new();

    /// <inheritdoc cref="Microsoft.AspNetCore.Authentication.Cookies.CookieAuthenticationOptions" />
    /// <para>
    ///     Cookie will be set when login. When "keepMeLoggedIn" is not set, the cookie expires after session, otherwise this
    ///     settings will be used.
    /// </para>
    public class AuthCookieAuthenticationOptions
    {
        /// <inheritdoc cref="Microsoft.AspNetCore.Authentication.Cookies.CookieAuthenticationOptions.ExpireTimeSpan" />
        public int ExpireTimeSpanInHours { get; set; } = (int)TimeSpan.FromDays(14).TotalHours;

        /// <inheritdoc cref="Microsoft.AspNetCore.Authentication.Cookies.CookieAuthenticationOptions.SlidingExpiration" />
        public bool SlidingExpiration { get; set; } = true;
    }

    /// <summary>Defines options for tokens.</summary>
    [SuppressMessage(
        "ReSharper",
        "UnusedAutoPropertyAccessor.Global",
        Justification
            = "Bound by Microsoft.Extensions.Configuration (Configure<AuthOptions> in ServiceRegistrationAuthApplication): the configuration binder writes the settable properties by reflection; the getters are consumed by the OpenIddict registration (issuer, lifetimes and certificate paths).")]
    public class TokenOptions
    {
        /// <inheritdoc cref="OpenIddict.Server.OpenIddictServerOptions.Issuer" />
        public Uri? Issuer { get; set; }

        /// <inheritdoc cref="OpenIddict.Server.OpenIddictServerOptions.AuthorizationCodeLifetime" />
        public TimeSpan? AuthorizationCodeLifetime { get; set; } = TimeSpan.FromMinutes(5);

        /// <inheritdoc cref="OpenIddict.Server.OpenIddictServerOptions.AccessTokenLifetime" />
        public TimeSpan? AccessTokenLifetime { get; set; } = TimeSpan.FromHours(1);

        /// <inheritdoc cref="OpenIddict.Server.OpenIddictServerOptions.DeviceCodeLifetime" />
        public TimeSpan? DeviceCodeLifetime { get; set; } = TimeSpan.FromMinutes(10);

        /// <inheritdoc cref="OpenIddict.Server.OpenIddictServerOptions.IdentityTokenLifetime" />
        public TimeSpan? IdentityTokenLifetime { get; set; } = TimeSpan.FromMinutes(20);

        /// <inheritdoc cref="OpenIddict.Server.OpenIddictServerOptions.RequestTokenLifetime" />
        public TimeSpan? RequestTokenLifetime { get; set; } = TimeSpan.FromHours(1);

        /// <inheritdoc cref="OpenIddict.Server.OpenIddictServerOptions.RefreshTokenLifetime" />
        public TimeSpan? RefreshTokenLifetime { get; set; } = TimeSpan.FromDays(14);

        /// <inheritdoc cref="OpenIddict.Server.OpenIddictServerOptions.RefreshTokenReuseLeeway" />
        public TimeSpan? RefreshTokenReuseLeeway { get; set; } = TimeSpan.FromSeconds(30);

        /// <summary>Gets or sets the file path to the encryption certificate used for securing tokens.</summary>
        public string? EncryptionCertificatePath { get; set; }

        /// <summary>Gets or sets the key to the encryption certificate used for encrypting the certificate.</summary>
        public string? EncryptionCertificateKey { get; set; }

        /// <summary>Gets or sets the file path to the signing certificate used for token signing.</summary>
        public string? SigningCertificatePath { get; set; }

        /// <summary>Gets or sets the key to the signing certificate used for encrypting the certificate.</summary>
        public string? SigningCertificateKey { get; set; }
    }
}
