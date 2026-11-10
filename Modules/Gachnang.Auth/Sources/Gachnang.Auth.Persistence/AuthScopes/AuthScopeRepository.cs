using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Gachnang.Auth.Contexts;
using Gachnang.Core.Entities;
using Gachnang.Core.Pagination;
using Gachnang.Core.Repositories;

namespace Gachnang.Auth.AuthScopes;

internal sealed class AuthScopeRepository : Repository<AuthDbContext, AuthScope, Guid>, IAuthScopeRepository
{
    public AuthScopeRepository(AuthDbContext dbContext, ILogger<AuthScopeRepository>? logger = null) : base(
        dbContext,
        logger)
    {
    }

    public async Task<PagedResult<IHistoryEntry<Guid>>> GetHistoriesByIdAsync(
        Guid id,
        PagedRequest? request = null,
        CancellationToken cancellationToken = default)
    {
        return await DbContext.GetHistoriesByIdAsync<AuthScope, Guid>(id, request, cancellationToken);
    }

    public async Task<PagedResult<IHistoryEntry<Guid>>> GetHistoriesAsync(
        PagedRequest? request = null,
        CancellationToken cancellationToken = default)
    {
        return await DbContext.GetHistoriesAsync<AuthScope, Guid>(request, cancellationToken);
    }

    protected override DbSet<AuthScope> GetDbSet()
    {
        return DbContext.AuthScopes;
    }
}