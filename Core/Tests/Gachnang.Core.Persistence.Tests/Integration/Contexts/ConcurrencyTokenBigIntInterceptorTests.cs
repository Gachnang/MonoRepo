using System.Data.Common;
using Gachnang.Core.Contexts;
using Gachnang.Core.Data;
using Gachnang.Core.Persistence.Extensions;
using Gachnang.Core.Testcontainers;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;

namespace Gachnang.Core.Integration.Contexts;

/// <summary>
///     Tests <see cref="ConcurrencyTokenBigIntInterceptor" /> on the update of an entity implementing
///     <see cref="Gachnang.Core.Entities.IHasConcurrencyToken" />: the statement has to set the token by the database and
///     keep the token predicate of the WHERE clause, or optimistic concurrency silently stops working.
/// </summary>
[Collection("Database")]
public class ConcurrencyTokenBigIntInterceptorTests : IAsyncLifetime
{
    private const string UpdatePrefix = "UPDATE [TestEntities] SET";
    private const string TokenSet = "[ConcurrencyToken] = ";
    private readonly CommandTextCaptureInterceptor _capture = new();

    private readonly MsSqlTestContainerFixture _db;
    private ServiceProvider _serviceProvider = null!;

    /// <summary>Initializes a new instance of the <see cref="ConcurrencyTokenBigIntInterceptorTests" /> class.</summary>
    /// <param name="db">The database fixture for SQL Server test container.</param>
    public ConcurrencyTokenBigIntInterceptorTests(MsSqlTestContainerFixture db)
    {
        _db = db;
    }

    /// <summary>Initializes the test.</summary>
    public async Task InitializeAsync()
    {
        _capture.Commands.Clear();
        _serviceProvider = await GlobalSetup.GetServiceProviderAsync(
            _db.GetConnectionString(nameof(ConcurrencyTokenBigIntInterceptorTests)),
            // registered after the core call, so the captured text is what the core interceptor handed on
            sc => sc.AddDbContextForTesting<TestDbContext>(
                dbContextBuilderConfigure: b => b.AddInterceptors(_capture)));
    }

    /// <summary>Disposes the test resources.</summary>
    public async Task DisposeAsync()
    {
        await _serviceProvider.DisposeAsync();
    }

    /// <summary>Tests that an update lets the database generate the new concurrency token instead of the client one.</summary>
    [Fact(DisplayName = "Update_ShouldGenerateTheConcurrencyTokenByTheDatabase")]
    public async Task Update_ShouldGenerateTheConcurrencyTokenByTheDatabase_Async()
    {
        // Arrange
        TestEntityId testEntityId = TestEntityId.New();
        long createdToken;
        await using (AsyncServiceScope seedScope = _serviceProvider.CreateAsyncScope())
        {
            TestUnitOfWork seedUnitOfWork = seedScope.ServiceProvider.GetRequiredService<TestUnitOfWork>();
            TestEntity entity = new() { Id = testEntityId, Value = "Initial" };
            await using (await seedUnitOfWork.BeginAsync())
            {
                await seedUnitOfWork.TestEntityRepository.AddAsync(entity);
                await seedUnitOfWork.CommitAsync();
            }

            createdToken = entity.ConcurrencyToken;
        }

        long updatedToken;
        await using (AsyncServiceScope scope = _serviceProvider.CreateAsyncScope())
        {
            TestUnitOfWork unitOfWork = scope.ServiceProvider.GetRequiredService<TestUnitOfWork>();
            TestEntity? entity = await unitOfWork.TestEntityRepository.GetByIdAsync(testEntityId);
            Assert.NotNull(entity);

            // Act
            await using (await unitOfWork.BeginAsync())
            {
                entity.Value = "Updated";
                await unitOfWork.TestEntityRepository.UpdateAsync(entity);
                await unitOfWork.CommitAsync();
            }

            updatedToken = entity.ConcurrencyToken;
        }

        // Assert: no database trigger and no client value can explain a moved token, only the rewritten statement can.
        Assert.NotEqual(createdToken, updatedToken);

        await using (AsyncServiceScope verifyScope = _serviceProvider.CreateAsyncScope())
        {
            TestUnitOfWork verifyUnitOfWork = verifyScope.ServiceProvider.GetRequiredService<TestUnitOfWork>();
            TestEntity? savedEntity = await verifyUnitOfWork.TestEntityRepository.GetByIdAsync(testEntityId, true);
            Assert.NotNull(savedEntity);
            Assert.Equal("Updated", savedEntity.Value);
            Assert.Equal(updatedToken, savedEntity.ConcurrencyToken);
        }
    }

    /// <summary>Tests that the statement on the wire sets the token by the database inside the SET list.</summary>
    [Fact(DisplayName = "Update_ShouldSendTheDatabaseGeneratedTokenInsideTheSetList")]
    public async Task Update_ShouldSendTheDatabaseGeneratedTokenInsideTheSetList_Async()
    {
        // Arrange
        await using AsyncServiceScope scope = _serviceProvider.CreateAsyncScope();
        TestUnitOfWork unitOfWork = scope.ServiceProvider.GetRequiredService<TestUnitOfWork>();
        TestEntity entity = new() { Id = TestEntityId.New(), Value = "Initial" };
        await using (await unitOfWork.BeginAsync())
        {
            await unitOfWork.TestEntityRepository.AddAsync(entity);
            await unitOfWork.CommitAsync();
        }

        TestEntity? trackedEntity = await unitOfWork.TestEntityRepository.GetByIdAsync(entity.Id);
        Assert.NotNull(trackedEntity);

        // Act
        await using (await unitOfWork.BeginAsync())
        {
            trackedEntity.Value = "Updated";
            await unitOfWork.TestEntityRepository.UpdateAsync(trackedEntity);
            await unitOfWork.CommitAsync();
        }

        // Assert
        string? updateStatement
            = _capture.Commands.FirstOrDefault(command => command.Contains(UpdatePrefix, StringComparison.Ordinal));
        Assert.NotNull(updateStatement);

        string tokenSetByDatabase = TokenSet + ConcurrencyTokenBigIntInterceptor.GenerateDbValue;
        Assert.True(
            updateStatement.Contains(tokenSetByDatabase, StringComparison.Ordinal),
            $"the token set by the database is missing, statement was:{Environment.NewLine}{updateStatement}");
        Assert.True(
            updateStatement.IndexOf(tokenSetByDatabase, StringComparison.Ordinal) <
            updateStatement.IndexOf("OUTPUT", StringComparison.Ordinal),
            $"the token has to be set inside the SET list, statement was:{Environment.NewLine}{updateStatement}");

        // Once for the set value, once for the predicate the conflict is detected by.
        Assert.Equal(2, CountOccurrences(updateStatement, TokenSet));
    }

    private static int CountOccurrences(string value, string search)
    {
        int count = 0;
        for (int index = value.IndexOf(search, StringComparison.Ordinal);
             index >= 0;
             index = value.IndexOf(search, index + search.Length, StringComparison.Ordinal))
        {
            count++;
        }

        return count;
    }

    /// <summary>
    ///     Records the command text of every statement reaching the database, as the core interceptor left it. EF Core
    ///     runs an update with an OUTPUT clause as a reader command, so every entry point has to record.
    /// </summary>
    private sealed class CommandTextCaptureInterceptor : DbCommandInterceptor
    {
        public List<string> Commands { get; } = [];

        public override InterceptionResult<int> NonQueryExecuting(
            DbCommand command,
            CommandEventData eventData,
            InterceptionResult<int> result)
        {
            Commands.Add(command.CommandText);
            return result;
        }

        public override ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(
            DbCommand command,
            CommandEventData eventData,
            InterceptionResult<int> result,
            CancellationToken cancellationToken = default)
        {
            Commands.Add(command.CommandText);
            return new(result);
        }

        public override InterceptionResult<DbDataReader> ReaderExecuting(
            DbCommand command,
            CommandEventData eventData,
            InterceptionResult<DbDataReader> result)
        {
            Commands.Add(command.CommandText);
            return result;
        }

        public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
            DbCommand command,
            CommandEventData eventData,
            InterceptionResult<DbDataReader> result,
            CancellationToken cancellationToken = default)
        {
            Commands.Add(command.CommandText);
            return new(result);
        }
    }
}
