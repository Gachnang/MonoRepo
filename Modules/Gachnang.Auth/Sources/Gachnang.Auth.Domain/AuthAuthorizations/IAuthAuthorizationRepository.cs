using Gachnang.Core.Repositories;

namespace Gachnang.Auth.AuthAuthorizations;

/// <summary>Represents a repository for managing authorizations in the authentication system.</summary>
public interface IAuthAuthorizationRepository : IRepository<AuthAuthorization, Guid>;
