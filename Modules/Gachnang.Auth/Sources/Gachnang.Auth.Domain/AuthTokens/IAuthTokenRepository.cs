using Gachnang.Core.Repositories;

namespace Gachnang.Auth.AuthTokens;

/// <summary>Represents a repository for managing authentication tokens in the system.</summary>
public interface IAuthTokenRepository : IRepository<AuthToken, Guid>;
