namespace Gachnang.Auth.AuthMigrations;

/// <summary>Represents a migration in the authentication system.</summary>
public interface IAuthMigration
{
    /// <summary>Gets or sets the name of the migration.</summary>
    string MigrationName { get; set; }
}
