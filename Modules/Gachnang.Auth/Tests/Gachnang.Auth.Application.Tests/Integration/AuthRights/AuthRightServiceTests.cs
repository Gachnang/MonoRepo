using Gachnang.Auth.AuthRights;
using Gachnang.Core;
using Gachnang.Core.Identity;
using Gachnang.Core.Problems;
using Gachnang.Core.StronglyTypedIds;
using Gachnang.Core.Testcontainers;
using Gachnang.Core.Types;
using Microsoft.Extensions.DependencyInjection;

namespace Gachnang.Auth.Integration.AuthRights;

/// <summary>Contains integration tests for the right service surface.</summary>
[Collection("Auth.Database")]
public class AuthRightServiceTests
{
    private readonly MsSqlTestContainerFixture _db;

    /// <summary>Initializes a new instance of the <see cref="AuthRightServiceTests" /> class.</summary>
    /// <param name="db">The database fixture.</param>
    public AuthRightServiceTests(MsSqlTestContainerFixture db)
    {
        _db = db;
    }

    /// <summary>
    ///     Tests that <see cref="IAuthRightServicePrivate.CreateAuthRightAsync" /> validates the name and that the server
    ///     side uniqueness rule of the validator is executed.
    /// </summary>
    [Fact(DisplayName = "CreateAuthRight_ValidatesName_And_EnforcesUniqueness")]
    public async Task CreateAuthRight_ValidatesNameAndUniqueness_Async()
    {
        // Arrange
        await using ServiceProvider serviceProvider
            = await GlobalSetup.GetServiceProviderAsync(_db.GetUniqueConnectionString());
        await using AsyncServiceScope scope = serviceProvider.CreateAsyncScope();
        using IDisposable _ = Authenticate(scope.ServiceProvider);

        IAuthRightServicePrivate service = scope.ServiceProvider.GetRequiredService<IAuthRightServicePrivate>();
        await SeedRightAsync(scope.ServiceProvider, "Existing.Right");

        // Act + Assert: a name below the minimum length is rejected instead of persisted.
        Result<AuthRightDto, Problem> tooShort = await service.CreateAuthRightAsync(new() { RightName = "ab" });
        ValidationProblem shortProblem = Assert.IsType<ValidationProblem>(tooShort.Problem);
        Assert.Contains(nameof(AuthRightCreateDto.RightName), shortProblem.Errors.Keys, StringComparer.Ordinal);

        // Act + Assert: an empty name is rejected too.
        Result<AuthRightDto, Problem> empty = await service.CreateAuthRightAsync(new() { RightName = string.Empty });
        Assert.IsType<ValidationProblem>(empty.Problem);

        // Act + Assert: the uniqueness rule of the validator runs and reports the taken name as validation problem.
        Result<AuthRightDto, Problem> duplicate
            = await service.CreateAuthRightAsync(new() { RightName = "Existing.Right" });
        ValidationProblem duplicateProblem = Assert.IsType<ValidationProblem>(duplicate.Problem);
        Assert.Contains("must be unique", duplicateProblem.Detail!, StringComparison.Ordinal);

        // Act + Assert: a valid and unused name still creates.
        Result<AuthRightDto, Problem> created = await service.CreateAuthRightAsync(new() { RightName = "New.Right" });
        Assert.True(created.IsSuccess, Message(created));
        Assert.Equal("New.Right", created.Value.RightName);
    }

    /// <summary>
    ///     Tests that <see cref="IAuthRightServicePrivate.UpdateAuthRightAsync" /> validates too and that the uniqueness
    ///     rule excludes the updated right itself.
    /// </summary>
    [Fact(DisplayName = "UpdateAuthRight_KeepsOwnName_BecauseTheIdIsExcluded")]
    public async Task UpdateAuthRight_KeepsOwnName_And_RejectsOtherName_Async()
    {
        // Arrange
        await using ServiceProvider serviceProvider
            = await GlobalSetup.GetServiceProviderAsync(_db.GetUniqueConnectionString());
        await using AsyncServiceScope scope = serviceProvider.CreateAsyncScope();
        using IDisposable _ = Authenticate(scope.ServiceProvider);

        IAuthRightServicePrivate service = scope.ServiceProvider.GetRequiredService<IAuthRightServicePrivate>();
        AuthRight own = await SeedRightAsync(scope.ServiceProvider, "Own.Right");
        await SeedRightAsync(scope.ServiceProvider, "Taken.Right");

        // Act + Assert: the name of another right is a validation problem.
        Result<AuthRightDto, Problem> taken = await service.UpdateAuthRightAsync(
            own.Id,
            new() { RightName = "Taken.Right", ConcurrencyToken = own.ConcurrencyToken });
        ValidationProblem takenProblem = Assert.IsType<ValidationProblem>(taken.Problem);
        Assert.Contains("must be unique", takenProblem.Detail!, StringComparison.Ordinal);

        // Act + Assert: an invalid name is a validation problem too.
        Result<AuthRightDto, Problem> invalid = await service.UpdateAuthRightAsync(
            own.Id,
            new() { RightName = "ab", ConcurrencyToken = own.ConcurrencyToken });
        Assert.IsType<ValidationProblem>(invalid.Problem);

        // Act: keeping the own name is allowed because the updated right is excluded from the lookup.
        Result<AuthRightDto, Problem> unchanged = await service.UpdateAuthRightAsync(
            own.Id,
            new() { RightName = own.RightName, ConcurrencyToken = own.ConcurrencyToken });
        Assert.True(unchanged.IsSuccess, Message(unchanged));
    }

    /// <summary>Creates a right with the given name and returns it with its current concurrency token.</summary>
    private static async Task<AuthRight> SeedRightAsync(IServiceProvider serviceProvider, string rightName)
    {
        IAuthUnitOfWork uow = serviceProvider.GetRequiredService<IAuthUnitOfWork>();
        IAuthRightManager rightManager = serviceProvider.GetRequiredService<IAuthRightManager>();

        AuthRight right;
        await using (await uow.BeginAsync())
        {
            right = (await rightManager.CreateAuthRightAsync(new() { RightName = rightName })).Value!;
            await uow.CommitAsync();
        }

        return (await rightManager.GetAuthRightByIdAsync(right.Id, true)).Value!;
    }

    private static IDisposable Authenticate(IServiceProvider serviceProvider)
    {
        IAuthenticationState authenticationState = serviceProvider.GetRequiredService<IAuthenticationState>();
        return authenticationState.Change(
            new(AbstractGlobalSetup.CreateClaimsPrincipal(new UserId(Guid.NewGuid()), new TenantId(Guid.NewGuid()))));
    }

    /// <summary>Formats the problem of a faulted result for an assertion message.</summary>
    private static string Message<T>(Result<T, Problem> result)
    {
        return result.IsFaulted
            ? $"{result.Problem.GetType().Name}: {result.Problem.Title} | {result.Problem.Detail}"
            : string.Empty;
    }
}
