using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Gachnang.Auth.Contexts;
using Gachnang.Core.Entities;
using Gachnang.Core.Pagination;
using Gachnang.Core.Repositories;

namespace Gachnang.Auth.AuthApplications;

internal sealed class AuthApplicationRepository : Repository<AuthDbContext, AuthApplication, Guid>,
    IAuthApplicationRepository
{
    public AuthApplicationRepository(AuthDbContext dbContext, ILogger<AuthApplicationRepository>? logger = null) : base(
        dbContext,
        logger)
    {
    }

    public async Task<PagedResult<IHistoryEntry<Guid>>> GetHistoriesByIdAsync(
        Guid id,
        PagedRequest? request = null,
        CancellationToken cancellationToken = default)
    {
        return await DbContext.GetHistoriesByIdAsync<AuthApplication, Guid>(id, request, cancellationToken);
    }

    public async Task<PagedResult<IHistoryEntry<Guid>>> GetHistoriesAsync(
        PagedRequest? request = null,
        CancellationToken cancellationToken = default)
    {
        return await DbContext.GetHistoriesAsync<AuthApplication, Guid>(request, cancellationToken);
    }

    protected override DbSet<AuthApplication> GetDbSet()
    {
        return DbContext.AuthApplications;
    }
}