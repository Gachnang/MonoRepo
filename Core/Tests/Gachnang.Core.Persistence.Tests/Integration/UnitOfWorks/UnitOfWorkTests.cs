using Microsoft.Extensions.DependencyInjection;
using Gachnang.Core.Data;
using Gachnang.Core.Data.Repositories;
using Gachnang.Core.Problems;
using Gachnang.Core.Testcontainers;
using Gachnang.Core.UnitOfWorks;

namespace Gachnang.Core.Integration.UnitOfWorks;

/// <summary>Tests usage of unit of work pattern.</summary>
[Collection("Database")]
public class UnitOfWorkTests : IAsyncLifetime
{
    private readonly MsSqlTestContainerFixture _db;
    private ServiceProvider _serviceProvider = null!;

    /// <summary>Initializes a new instance of the <see cref="UnitOfWorkTests" /> class.</summary>
    /// <param name="db">The database fixture for SQL Server test container.</param>
    public UnitOfWorkTests(MsSqlTestContainerFixture db)
    {
        _db = db;
    }

    /// <summary>Initializes the test.</summary>
    public async Task InitializeAsync()
    {
        _serviceProvider = await GlobalSetup.GetServiceProviderAsync(_db.GetConnectionString(nameof(UnitOfWorkTests)));
    }

    /// <summary>Disposes the test resources.</summary>
    public async Task DisposeAsync()
    {
        await using AsyncServiceScope scope = _serviceProvider.CreateAsyncScope();
        await _serviceProvider.DisposeAsync();
    }

    /// <summary>Tests the asynchronous opening of a transaction within a unit of work.</summary>
    [Fact(DisplayName = "BeginAsync_ShouldOpenTransactionAndRollbackOnDispose")]
    public async Task BeginAsync_ShouldOpenTransactionAndRollbackOnDispose_Async()
    {
        // Arrange
        await using AsyncServiceScope scope = _serviceProvider.CreateAsyncScope();
        TestUnitOfWork unitOfWork = scope.ServiceProvider.GetRequiredService<TestUnitOfWork>();

        // Act
        IAsyncDisposable disposable = await unitOfWork.BeginAsync();

        // Assert
        Assert.Equal(UnitOfWorkState.Open, unitOfWork.State);
        Assert.NotNull(unitOfWork.ExecutionStrategy);

        // Act
        await disposable.DisposeAsync();

        // Assert
        Assert.Equal(UnitOfWorkState.Closed, unitOfWork.State);
        Assert.Null(unitOfWork.ExecutionStrategy);
    }

    /// <summary>Tests the asynchronous opening of a transaction when changes exist.</summary>
    [Fact(DisplayName = "BeginAsync_ShouldThrow_WhenChangesExist")]
    public async Task BeginAsync_ShouldThrow_WhenChangesExist_Async()
    {
        // Arrange
        await using AsyncServiceScope scope = _serviceProvider.CreateAsyncScope();
        TestUnitOfWork unitOfWork = scope.ServiceProvider.GetRequiredService<TestUnitOfWork>();

        // Act
        TestEntityGuid entity = new() { Value = "Test" };
        TestDbContext context = scope.ServiceProvider.GetRequiredService<TestDbContext>();
        context.TestEntityGuids.Add(entity);

        // Assert
        await Assert.ThrowsAsync<InvalidOperationException>(() => unitOfWork.BeginAsync());

        Assert.Equal(UnitOfWorkState.Closed, unitOfWork.State);
        Assert.Null(unitOfWork.ExecutionStrategy);
    }

    /// <summary>Tests the asynchronous opening of a transaction when already open.</summary>
    [Fact(DisplayName = "BeginAsync_ShouldThrow_WhenAlreadyOpen")]
    public async Task BeginAsync_ShouldThrow_WhenAlreadyOpen_Async()
    {
        // Arrange
        await using AsyncServiceScope scope = _serviceProvider.CreateAsyncScope();
        TestUnitOfWork unitOfWork = scope.ServiceProvider.GetRequiredService<TestUnitOfWork>();

        // Act
        await using (await unitOfWork.BeginAsync())
        {
            // Assert
            await Assert.ThrowsAsync<InvalidOperationException>(() => unitOfWork.BeginAsync());

            Assert.Equal(UnitOfWorkState.Open, unitOfWork.State);
            Assert.NotNull(unitOfWork.ExecutionStrategy);
        }
    }

    /// <summary>Tests the CommitAsync method to ensure a transaction is committed successfully.</summary>
    [Fact(DisplayName = "CommitAsync_ShouldCommitTransaction")]
    public async Task CommitAsync_ShouldCommitTransaction_Async()
    {
        // Arrange
        await using AsyncServiceScope scope = _serviceProvider.CreateAsyncScope();
        TestUnitOfWork unitOfWork = scope.ServiceProvider.GetRequiredService<TestUnitOfWork>();
        ITestEntityGuidRepository repository = unitOfWork.TestEntityGuidRepository;
        TestEntityGuid entity = new() { Value = "Test" };

        // Act
        await using (await unitOfWork.BeginAsync())
        {
            entity = await repository.AddAsync(entity);
            await unitOfWork.CommitAsync();

            // Assert
            Assert.Equal(UnitOfWorkState.Committed, unitOfWork.State);
        }

        // Assert
        TestEntityGuid? savedEntity = await repository.GetByIdAsync(entity.Id);
        Assert.Null(unitOfWork.ExecutionStrategy);
        Assert.Equal(UnitOfWorkState.Closed, unitOfWork.State);
        Assert.NotNull(savedEntity);
        Assert.Equal(entity.Value, savedEntity.Value);
    }

    /// <summary>
    ///     Tests that an InvalidOperationException is thrown when attempting to commit changes while the unit of work is
    ///     not open.
    /// </summary>
    [Fact(DisplayName = "CommitAsync_ShouldThrow_WhenNotOpen")]
    public async Task CommitAsync_ShouldThrow_WhenNotOpen_Async()
    {
        // Arrange
        await using AsyncServiceScope scope = _serviceProvider.CreateAsyncScope();
        TestUnitOfWork unitOfWork = scope.ServiceProvider.GetRequiredService<TestUnitOfWork>();

        // Assert
        await Assert.ThrowsAsync<InvalidOperationException>(() => unitOfWork.CommitAsync());
    }

    /// <summary>Tests the rollback functionality of a transaction in an asynchronous context.</summary>
    [Fact(DisplayName = "RollbackAsync_ShouldRollbackTransaction")]
    public async Task RollbackAsync_ShouldRollbackTransaction_Async()
    {
        // Arrange
        await using AsyncServiceScope scope = _serviceProvider.CreateAsyncScope();
        TestUnitOfWork unitOfWork = scope.ServiceProvider.GetRequiredService<TestUnitOfWork>();
        ITestEntityGuidRepository repository = unitOfWork.TestEntityGuidRepository;
        TestEntityGuid entity = new() { Value = "Test" };

        // Act
        await using (await unitOfWork.BeginAsync())
        {
            entity = await repository.AddAsync(entity);
            await unitOfWork.RollbackAsync();
        }

        // Assert
        TestEntityGuid? savedEntity = await repository.GetByIdAsync(entity.Id);
        Assert.Null(savedEntity);
    }

    /// <summary>
    ///     Tests that an InvalidOperationException is thrown when attempting to rollback changes while the unit of work
    ///     is not open.
    /// </summary>
    [Fact(DisplayName = "RollbackAsync_ShouldThrow_WhenNotOpen")]
    public async Task RollbackAsync_ShouldThrow_WhenNotOpen_Async()
    {
        // Arrange
        await using AsyncServiceScope scope = _serviceProvider.CreateAsyncScope();
        TestUnitOfWork unitOfWork = scope.ServiceProvider.GetRequiredService<TestUnitOfWork>();

        // Assert
        await Assert.ThrowsAsync<InvalidOperationException>(() => unitOfWork.RollbackAsync());
    }

    /// <summary>
    ///     Tests that a database failure on commit (a violated concurrency token) is wrapped as a ProblemException carrying a
    ///     ConcurrencyProblem instead of propagating as an unhandled DbUpdateConcurrencyException.
    /// </summary>
    [Fact(DisplayName = "CommitAsync_ShouldThrow_ConcurrencyProblem_Async")]
    public async Task CommitAsync_ShouldThrow_ConcurrencyProblem_Async()
    {
        // TODO
    }
}