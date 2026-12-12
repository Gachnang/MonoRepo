using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Gachnang.Core.Persistence.Extensions;
using Gachnang.Core.Testcontainers;
using Gachnang.Core.Problems;
using Gachnang.Core.Types;
using Gachnang.UrlShortener.Contexts;
using Gachnang.UrlShortener.Helpers;
using Gachnang.UrlShortener.ShortUrls;

namespace Gachnang.UrlShortener.Integration;

/// <summary>
///     Tests that a create writes the reserved placeholder on the insert: the collision guard of
///     <see cref="ShortUrlService" /> only works if the row reaching the database carries the placeholder, not a
///     real code or an empty string.
/// </summary>
[Collection("UrlShortener.Database")]
public class ShortUrlCreatePlaceholderTests
{
    private readonly MsSqlTestContainerFixture _db;

    /// <summary>Initializes a new instance of the <see cref="ShortUrlCreatePlaceholderTests" /> class.</summary>
    /// <param name="db">The database fixture for SQL Server test container.</param>
    public ShortUrlCreatePlaceholderTests(MsSqlTestContainerFixture db)
    {
        _db = db;
    }

    /// <summary>
    ///     Tests that CreateAsync inserts the row with the reserved placeholder and finishes with the real base62
    ///     code: the captured insert parameter starts with the placeholder prefix, the committed row carries the
    ///     code of the id.
    /// </summary>
    [Fact(DisplayName = "Create_ShouldWriteTheReservedPlaceholderOnInsert")]
    public async Task Create_ShouldWriteTheReservedPlaceholderOnInsert_Async()
    {
        // Arrange
        InsertCaptureInterceptor capture = new();
        await using ServiceProvider serviceProvider = await GlobalSetup.GetServiceProviderAsync(
            _db.GetUniqueConnectionString(),
            sc => sc.AddDbContextForTesting<UrlShortenerDbContext>(
                dbContextBuilderConfigure: b => b.AddInterceptors(capture)));
        await using AsyncServiceScope scope = serviceProvider.CreateAsyncScope();

        IShortUrlServicePrivate shortUrlService = scope.ServiceProvider.GetRequiredService<IShortUrlServicePrivate>();

        // Act
        Result<ShortUrlDto, Problem> result = await shortUrlService.CreateAsync(
            new ShortUrlCreateDto { Name = "Test", LongUrl = "https://example.com/target", });

        // Assert: the insert reached the database with the placeholder...
        Assert.True(result.IsSuccess);
        Assert.Contains(
            capture.InsertParameters,
            static p => p.Value is string value && value.StartsWith('_') && value.Length == 12);

        // ...and the committed row carries the real base62 code of its id.
        Result<ShortUrlDto, Problem> savedResult = await shortUrlService.GetByIdAsync(result.Value.Id);
        Assert.True(savedResult.IsSuccess);
        Assert.Equal(Base62.EncodeNumberToBase62(result.Value.Id.Value), savedResult.Value.ShortenedUrl);
        Assert.False(savedResult.Value.ShortenedUrl.StartsWith('_'));
    }

    /// <summary>
    ///     Records the parameters of every insert into the short-url table. EF Core runs statements that read a
    ///     result, such as an insert with an OUTPUT or identity clause, as a reader command, so every entry point
    ///     has to record.
    /// </summary>
    private sealed class InsertCaptureInterceptor : DbCommandInterceptor
    {
        public List<DbParameter> InsertParameters { get; } = [];

        public override InterceptionResult<int> NonQueryExecuting(
            DbCommand command,
            CommandEventData eventData,
            InterceptionResult<int> result)
        {
            Record(command);
            return result;
        }

        public override ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(
            DbCommand command,
            CommandEventData eventData,
            InterceptionResult<int> result,
            CancellationToken cancellationToken = default)
        {
            Record(command);
            return new(result);
        }

        public override InterceptionResult<DbDataReader> ReaderExecuting(
            DbCommand command,
            CommandEventData eventData,
            InterceptionResult<DbDataReader> result)
        {
            Record(command);
            return result;
        }

        public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
            DbCommand command,
            CommandEventData eventData,
            InterceptionResult<DbDataReader> result,
            CancellationToken cancellationToken = default)
        {
            Record(command);
            return new(result);
        }

        private void Record(DbCommand command)
        {
            if (command.CommandText.Contains("INSERT INTO", StringComparison.Ordinal) &&
                command.CommandText.Contains("[ShortUrls]", StringComparison.Ordinal))
            {
                InsertParameters.AddRange(command.Parameters.Cast<DbParameter>());
            }
        }
    }
}