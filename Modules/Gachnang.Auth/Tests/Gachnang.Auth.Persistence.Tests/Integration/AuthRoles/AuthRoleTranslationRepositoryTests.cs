using Gachnang.Auth.AuthRoles;
using Gachnang.Auth.Contexts;
using Gachnang.Core.Entities;
using Gachnang.Core.Pagination;
using Gachnang.Core.StronglyTypedIds;
using Gachnang.Core.Testcontainers;
using Microsoft.Extensions.DependencyInjection;

namespace Gachnang.Auth.Integration.AuthRoles;

/// <summary>Integration tests for <see cref="IAuthRoleTranslationRepository" /> via <see cref="IAuthUnitOfWork" />.</summary>
[Collection("Auth.Database")]
public class AuthRoleTranslationRepositoryTests : IAsyncLifetime
{
    private readonly MsSqlTestContainerFixture _db;

    private ServiceProvider _serviceProvider = null!;

    /// <summary>Initializes a new instance of the <see cref="AuthRoleTranslationRepositoryTests" /> class.</summary>
    /// <param name="db">The fixture providing the database of the shared MS SQL test container.</param>
    public AuthRoleTranslationRepositoryTests(MsSqlTestContainerFixture db)
    {
        _db = db;
    }

    /// <inheritdoc />
    public async Task InitializeAsync()
    {
        _serviceProvider = await GlobalSetup.GetServiceProviderAsync(_db.GetUniqueConnectionString());
    }

    /// <inheritdoc />
    public async Task DisposeAsync()
    {
        await using AsyncServiceScope scope = _serviceProvider.CreateAsyncScope();
        AuthDbContext context = scope.ServiceProvider.GetRequiredService<AuthDbContext>();
        await context.Database.EnsureDeletedAsync();
        await _serviceProvider.DisposeAsync();
    }

    /// <summary>Creates a new <see cref="AuthRole" /> instance with the specified name.</summary>
    /// <param name="name">The name of the role.</param>
    /// <returns>A new <see cref="AuthRole" /> with the provided name and normalized name.</returns>
    private static AuthRole CreateRole(string name)
    {
        return new() { Name = name, NormalizedName = name.ToUpperInvariant() };
    }

    /// <summary>
    ///     Tests that role translations can be retrieved by role ID and TranslationId, and that history and concurrency
    ///     token features work as expected.
    /// </summary>
    [Fact(DisplayName = "GetByRoleId_And_TranslationId_ShouldWork")]
    public async Task GetByRoleId_And_TranslationId_ShouldWork_Async()
    {
        await using AsyncServiceScope scope = _serviceProvider.CreateAsyncScope();
        IAuthUnitOfWork uow = scope.ServiceProvider.GetRequiredService<IAuthUnitOfWork>();
        IAuthRoleRepository roleRepo = uow.AuthRoles;
        IAuthRoleTranslationRepository repo = uow.AuthRoleTranslations;

        AuthRole role = CreateRole("Translator");
        await using (await uow.BeginAsync())
        {
            await roleRepo.AddAsync(role);
            await uow.CommitAsync();
        }

        AuthRoleTranslation t1 = new()
        {
            AuthRoleId = role.Id, CultureCode = CultureCode.En, TranslatedName = "Translator",
        };
        AuthRoleTranslation t2 = new()
        {
            AuthRoleId = role.Id, CultureCode = CultureCode.De, TranslatedName = "\u00dcbersetzer",
        };
        await using (await uow.BeginAsync())
        {
            t1 = await repo.AddAsync(t1);
            t2 = await repo.AddAsync(t2);
            await uow.CommitAsync();
        }

        IReadOnlyList<AuthRoleTranslation> byRole = await repo.GetByRoleIdAsync(role.Id);
        AuthRoleTranslation? de = await repo.GetByRoleIdAndTranslationIdAsync(role.Id, t2.Id);
        long? max = await repo.GetMaxConcurrencyTokenAsync();
        PagedResult<IHistoryEntry<AuthRoleTranslationId>> all = await repo.GetHistoriesAsync();
        PagedResult<IHistoryEntry<AuthRoleTranslationId>> byId = await repo.GetHistoriesByIdAsync(t1.Id);

        Assert.Equal(2, byRole.Count);
        Assert.Equal("\u00dcbersetzer", de?.TranslatedName);
        Assert.True(max > 0);
        Assert.True(all.TotalCount >= 1);
        Assert.True(byId.TotalCount >= 1);
    }
}
