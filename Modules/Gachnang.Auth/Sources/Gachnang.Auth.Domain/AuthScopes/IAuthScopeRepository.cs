using Gachnang.Core.Repositories;

namespace Gachnang.Auth.AuthScopes;

/// <summary>Represents a repository for managing authorization scopes in the authentication and authorization system.</summary>
public interface IAuthScopeRepository : IHistoryRepository<AuthScope, Guid>;
