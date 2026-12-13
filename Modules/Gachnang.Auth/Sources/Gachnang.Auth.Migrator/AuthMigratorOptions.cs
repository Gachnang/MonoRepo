using System.Diagnostics.CodeAnalysis;

namespace Gachnang.Auth;

/// <summary>Defines options for the migrator service.</summary>
public sealed class AuthMigratorOptions
{
    /// <summary>
    ///     The name of the service account used for migrations.
    ///     <para>
    ///         The account should be present in <see cref="ServiceAccounts" /> with the same
    ///         <see cref="AuthMigratorOptionServiceAccount.ServiceAccountName" />.
    ///     </para>
    /// </summary>
    public string ServiceAccountAuthMigratorName { get; set; } = string.Empty;

    /// <summary>
    ///     Gets or sets a value indicating whether the application should close automatically after completing its
    ///     operation.
    /// </summary>
    public bool CloseApplicationAfterCompletion { get; set; } = true;

    /// <summary>A list of service accounts to add or update.
    ///     <para>Service accounts missing in this list get removed.</para>
    /// </summary>
    [SuppressMessage(
        "ReSharper",
        "CollectionNeverUpdated.Global",
        Justification
            = "Populated by the configuration binder (Configure<AuthMigratorOptions> in ServiceRegistrationAuthMigrator; the Aspire AppHost sets AuthMigratorOptions__ServiceAccounts__0__* environment variables); the migration iterates the list and never updates an entry in place.")]
    public List<AuthMigratorOptionServiceAccount> ServiceAccounts { get; set; } = new();

    /// <summary>A list of clients to add or update.
    ///     <para>Only adds new clients or updates secrets of existing ones.</para>
    /// </summary>
    [SuppressMessage(
        "ReSharper",
        "CollectionNeverUpdated.Global",
        Justification
            = "Populated by the configuration binder (Configure<AuthMigratorOptions> in ServiceRegistrationAuthMigrator; the Aspire AppHost sets AuthMigratorOptions__Clients__0__* environment variables); the migration iterates the list and never updates an entry in place.")]
    public List<AuthMigratorOptionClient> Clients { get; set; } = new();

    /// <summary>Defines a service account.</summary>
    [SuppressMessage(
        "ReSharper",
        "UnusedAutoPropertyAccessor.Global",
        Justification
            = "Bound by the configuration binder (AuthMigratorOptions__ServiceAccounts__0__* environment variables set by the Aspire AppHost): the binder writes the properties by reflection; 20250603_AuthServiceAccount consumes the service account option.")]
    public sealed class AuthMigratorOptionServiceAccount
    {
        /// <summary>The name of the service account.</summary>
        public string ServiceAccountName { get; set; } = string.Empty;

        /// <summary>The password for the service account.</summary>
        public string? ServiceAccountPassword { get; set; }

        /// <summary>The email for the service account.</summary>
        public string? ServiceAccountEmail { get; set; }

        /// <summary>The roles assigned to the service account.</summary>
        public List<string> ServiceAccountRoles { get; set; } = new();
    }

    /// <summary>Defines a client.</summary>
    [SuppressMessage(
        "ReSharper",
        "UnusedAutoPropertyAccessor.Global",
        Justification
            = "Bound by the configuration binder (AuthMigratorOptions__Clients__0__* environment variables set by the Aspire AppHost): the binder writes the properties by reflection; 20250722_AuthClient consumes RedirectUris and Permissions.")]
    public class AuthMigratorOptionClient
    {
        /// <summary>The display name of the client.</summary>
        public string DisplayName { get; set; } = string.Empty;

        /// <summary>The id of the client.</summary>
        public string ClientId { get; set; } = string.Empty;

        /// <summary>The secret for the client.</summary>
        public string ClientSecret { get; set; } = string.Empty;

        /// <summary>The redirect URIs associated with the client application, serialized as a JSON array.</summary>
        [StringSyntax(StringSyntaxAttribute.Json)]
        public string? RedirectUris { get; set; }

        /// <summary>The permissions associated with the client application, serialized as a JSON array.</summary>
        [StringSyntax(StringSyntaxAttribute.Json)]
        public string? Permissions { get; set; }
    }
}
