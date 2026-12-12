using Gachnang.Core.Analyzers;
using Gachnang.Core.Analyzers.Rules;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Testing;

namespace Gachnang.Core.Rules;

/// <summary>Contains tests for the <see cref="GetMaxConcurrencyTokenAnalyzer" />.</summary>
public sealed class GetMaxConcurrencyTokenAnalyzerTests
{
    /// <summary>
    ///     Validates that a warning is produced when GetMaxConcurrencyTokenAsync is called on a soft-delete entity
    ///     without disabling the filter.
    /// </summary>
    [Fact(DisplayName = "GetMaxConcurrencyTokenAsync_SoftDeleteWithoutDisable_Warns")]
    public async Task GetMaxConcurrencyTokenAsync_SoftDeleteWithoutDisable_Warns_Async()
    {
        const string testCode = @"
using System.Linq;
using System.Threading.Tasks;

class SoftDeleteEntity : Gachnang.Core.Entities.ISoftDelete, Gachnang.Core.Entities.IHasConcurrencyToken { public bool IsDeleted { get; set; } public long ConcurrencyToken { get; set; } }

class TestClass {
    public async Task<long> TestMethod(IQueryable<SoftDeleteEntity> query) {
        return await query.GetMaxConcurrencyTokenAsync();
    }
}
";
        DiagnosticResult expected = new DiagnosticResult(
            RuleIdentifiers.Persistence.GetMaxConcurrencyToken,
            DiagnosticSeverity.Warning).WithLocation(9, 22);
        await VerifyAnalyzerAsync(testCode, expected);
    }

    /// <summary>
    ///     Validates that a warning is produced when GetMaxConcurrencyTokenAsync is called on a soft-delete entity
    ///     (field).
    /// </summary>
    [Fact(DisplayName = "GetMaxConcurrencyTokenAsync_SoftDeleteWithoutDisable_Warns_Field")]
    public async Task GetMaxConcurrencyTokenAsync_SoftDeleteWithoutDisable_Warns_Field_Async()
    {
        const string testCode = @"
using System.Linq;
using System.Threading.Tasks;

class SoftDeleteEntity : Gachnang.Core.Entities.ISoftDelete, Gachnang.Core.Entities.IHasConcurrencyToken { public bool IsDeleted { get; set; } public long ConcurrencyToken { get; set; } }

class TestClass {
    public async Task<long> TestMethod() {
        return await query.GetMaxConcurrencyTokenAsync();
    }

    private IQueryable<SoftDeleteEntity> query = null!;
}
";
        DiagnosticResult expected = new DiagnosticResult(
            RuleIdentifiers.Persistence.GetMaxConcurrencyToken,
            DiagnosticSeverity.Warning).WithLocation(9, 22);
        await VerifyAnalyzerAsync(testCode, expected);
    }

    /// <summary>
    ///     Validates that a warning is produced when GetMaxConcurrencyTokenAsync is called on a soft-delete entity (base
    ///     class).
    /// </summary>
    [Fact(DisplayName = "GetMaxConcurrencyTokenAsync_SoftDeleteWithoutDisable_Warns_BaseClass")]
    public async Task GetMaxConcurrencyTokenAsync_SoftDeleteWithoutDisable_Warns_BaseClass_Async()
    {
        const string testCode = @"
using System.Linq;
using System.Threading.Tasks;

class SoftDeleteEntity : Gachnang.Core.Entities.ISoftDelete, Gachnang.Core.Entities.IHasConcurrencyToken { public bool IsDeleted { get; set; } public long ConcurrencyToken { get; set; } }

class TestClassBase {
    protected IQueryable<SoftDeleteEntity> GetQuery() => null!;
}

class TestClass : TestClassBase {
    public async Task<long> TestMethod() {
        return await GetQuery().GetMaxConcurrencyTokenAsync();
    }
}
";
        DiagnosticResult expected = new DiagnosticResult(
            RuleIdentifiers.Persistence.GetMaxConcurrencyToken,
            DiagnosticSeverity.Warning).WithLocation(13, 22);
        await VerifyAnalyzerAsync(testCode, expected);
    }

    /// <summary>Validates that no warning is produced when the soft-delete filter is disabled.</summary>
    [Fact(DisplayName = "GetMaxConcurrencyTokenAsync_SoftDeleteWithDisable_NoWarn")]
    public async Task GetMaxConcurrencyTokenAsync_SoftDeleteWithDisable_NoWarn_Async()
    {
        const string testCode = @"
using System.Linq;
using System.Threading.Tasks;

class SoftDeleteEntity : Gachnang.Core.Entities.ISoftDelete, Gachnang.Core.Entities.IHasConcurrencyToken { public bool IsDeleted { get; set; } public long ConcurrencyToken { get; set; } }

class TestClass {
    public async Task<long> TestMethod(DbContext db, IQueryable<SoftDeleteEntity> query) {
        using (db.DatabaseFilters.SoftDelete.Disable()) {
            return await query.GetMaxConcurrencyTokenAsync();
        }
    }
}
";
        await VerifyAnalyzerAsync(testCode);
    }

    /// <summary>Validates that no warning is produced for non-soft-delete entities.</summary>
    [Fact(DisplayName = "GetMaxConcurrencyTokenAsync_NonSoftDelete_NoWarn")]
    public async Task GetMaxConcurrencyTokenAsync_NonSoftDelete_NoWarn_Async()
    {
        const string testCode = @"
using System.Linq;
using System.Threading.Tasks;

class Entity : Gachnang.Core.Entities.IHasConcurrencyToken { public long ConcurrencyToken { get; set; } }

class TestClass {
    public async Task<long> TestMethod(IQueryable<Entity> query) {
        return await query.GetMaxConcurrencyTokenAsync();
    }
}
";
        await VerifyAnalyzerAsync(testCode);
    }

    /// <summary>Validates that a warning is produced for indirect ISoftDelete implementation.</summary>
    [Fact(DisplayName = "GetMaxConcurrencyTokenAsync_IndirectISoftDeleteImplementation_Warns")]
    public async Task GetMaxConcurrencyTokenAsync_IndirectISoftDeleteImplementation_Warns_Async()
    {
        const string testCode = @"
using System.Linq;
using System.Threading.Tasks;

interface IHasDeletionTime : Gachnang.Core.Entities.ISoftDelete { }
interface IHasDeletionTimeAndDeleter : IHasDeletionTime { }
class Entity : IHasDeletionTimeAndDeleter, Gachnang.Core.Entities.IHasConcurrencyToken { public bool IsDeleted { get; set; } public long ConcurrencyToken { get; set; } }

class TestClass {
    public async Task<long> TestMethod(IQueryable<Entity> query) {
        return await query.GetMaxConcurrencyTokenAsync();
    }
}
";
        DiagnosticResult expected = new DiagnosticResult(
            RuleIdentifiers.Persistence.GetMaxConcurrencyToken,
            DiagnosticSeverity.Warning).WithLocation(11, 22);
        await VerifyAnalyzerAsync(testCode, expected);
    }

    /// <summary>Validates that the analyzer covers the real AuthRightRepository case.</summary>
    [Fact(DisplayName = "GetMaxConcurrencyTokenAsync_AuthRightRepository_IndirectISoftDelete_Warns")]
    public async Task GetMaxConcurrencyTokenAsync_AuthRightRepository_IndirectISoftDelete_Warns_Async()
    {
        const string testCode = @"
using System.Linq;
using System.Threading.Tasks;

interface IHasDeletionTime : Gachnang.Core.Entities.ISoftDelete { }
interface IHasDeleter { }
interface IHasDeletionTimeAndDeleter : IHasDeletionTime, IHasDeleter { }

class AuthRight : IHasDeletionTimeAndDeleter, Gachnang.Core.Entities.IHasConcurrencyToken { public bool IsDeleted { get; set; } public long ConcurrencyToken { get; set; } }

class AuthRightRepository {
    public async Task<long> GetMaxConcurrencyTokenAsync(IQueryable<AuthRight> query) {
        return await query.GetMaxConcurrencyTokenAsync();
    }
}
";
        DiagnosticResult expected = new DiagnosticResult(
            RuleIdentifiers.Persistence.GetMaxConcurrencyToken,
            DiagnosticSeverity.Warning).WithLocation(13, 22);
        await VerifyAnalyzerAsync(testCode, expected);
    }

    /// <summary>Validates that the analyzer accepts usings as statement (not block).</summary>
    [Fact(DisplayName = "GetMaxConcurrencyTokenAsync_UsingStatement_NoWarn")]
    public async Task GetMaxConcurrencyTokenAsync_UsingStatement_NoWarn_Async()
    {
        const string testCode = """
                                using System;
                                using System.Linq;
                                using System.Threading;
                                using System.Threading.Tasks;

                                interface IHasDeletionTime : Gachnang.Core.Entities.ISoftDelete { }
                                interface IHasDeleter { }
                                interface IHasDeletionTimeAndDeleter : IHasDeletionTime, IHasDeleter { }

                                class AuthRight : IHasDeletionTimeAndDeleter, Gachnang.Core.Entities.IHasConcurrencyToken { public bool IsDeleted { get; set; } public long ConcurrencyToken { get; set; } }

                                class AuthRightRepository {
                                    public DbContext DbContext { get; } = new DbContext();
                                    public async Task<long> GetMaxConcurrencyTokenAsync(CancellationToken cancellationToken = default)
                                    {
                                        using IDisposable _ = DbContext.DatabaseFilters.SoftDelete.Disable();
                                        return await GetQueryable().GetMaxConcurrencyTokenAsync(cancellationToken);
                                    }
                                    private IQueryable<AuthRight> GetQueryable() => null!;
                                }
                                """;

        await VerifyAnalyzerAsync(testCode);
    }

    /// <summary>Verifies the analyzer diagnostics for the given source code.</summary>
    private static Task VerifyAnalyzerAsync(string source, params DiagnosticResult[] expected)
    {
        const string stubs = @"
namespace Gachnang.Core.Entities
{
    public interface ISoftDelete { bool IsDeleted { get; set; } }
    public interface IHasConcurrencyToken { long ConcurrencyToken { get; set; } }
}

public static class QueryableExtensions
{
    public static System.Threading.Tasks.Task<long> GetMaxConcurrencyTokenAsync<T>(
        this System.Linq.IQueryable<T> query, 
        System.Threading.CancellationToken cancellationToken = default)
    {
        return System.Threading.Tasks.Task.FromResult(0L);
    }
}

class DbContext { public DatabaseFiltersClass DatabaseFilters { get; } = new DatabaseFiltersClass(); }
class DatabaseFiltersClass { public SoftDeleteFilter SoftDelete { get; } = new SoftDeleteFilter(); }
class SoftDeleteFilter { public System.IDisposable Disable() => null; }

";
        CSharpAnalyzerTestLangVersion12<GetMaxConcurrencyTokenAnalyzer, DefaultVerifier> test = new()
        {
            TestCode = source + stubs,
        };
        test.ExpectedDiagnostics.AddRange(expected);
        return test.RunAsync();
    }
}
