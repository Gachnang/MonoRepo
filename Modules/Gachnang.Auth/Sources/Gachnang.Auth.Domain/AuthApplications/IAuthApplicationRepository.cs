using Gachnang.Core.Repositories;

namespace Gachnang.Auth.AuthApplications;

/// <summary>Represents a repository for managing authentication applications in the system.</summary>
public interface IAuthApplicationRepository : IHistoryRepository<AuthApplication, Guid>;
