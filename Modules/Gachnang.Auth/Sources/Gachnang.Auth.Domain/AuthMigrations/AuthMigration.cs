using Gachnang.Core.Entities;
using Gachnang.Core.StronglyTypedIds;

namespace Gachnang.Auth.AuthMigrations;

/// <summary>Defines a migration in the authentication and authorization system.</summary>
public sealed class AuthMigration : IEntity<AuthMigrationId>,
    IAuthMigration,
    IHasCreationTimeAndCreator,
    IHasConcurrencyToken
{
    /// <inheritdoc />
    public string MigrationName { get; set; } = string.Empty;

    /// <inheritdoc />
    public AuthMigrationId Id { get; set; }

    /// <inheritdoc />
    public long ConcurrencyToken { get; set; }

    /// <inheritdoc />
    public DateTimeOffset CreationTime { get; set; }

    /// <inheritdoc />
    public UserId? CreatorId { get; set; }
}
