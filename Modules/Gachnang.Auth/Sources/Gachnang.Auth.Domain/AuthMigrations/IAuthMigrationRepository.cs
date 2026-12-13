using Gachnang.Core.Repositories;

namespace Gachnang.Auth.AuthMigrations;

/// <summary>Represents a repository for managing authentication migrations.</summary>
public interface IAuthMigrationRepository : IRepository<AuthMigration, AuthMigrationId>,
    IConcurrencyTokenRepository<AuthMigration>;
