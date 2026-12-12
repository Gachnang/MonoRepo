using Gachnang.Core.Analyzers;
using Gachnang.Core.Analyzers.Rules;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Testing;

namespace Gachnang.Core.Rules;

/// <summary>Contains tests for the <see cref="ConcurrencyTokenValidationAnalyzer" />.</summary>
public sealed class ConcurrencyTokenValidationAnalyzerTests
{
    private const string ParameterMarker = "RoleUpdateDto dto)";

    private const string Validation = """
                                      if (_entity.ConcurrencyToken != dto.ConcurrencyToken)
                                      {
                                          return;
                                      }

                                      """;

    /// <summary>The service saving a role from an update dto, the save itself is filled in per case.</summary>
    private const string ServiceSource = """
                                         using System.Threading.Tasks;

                                         class RoleUpdateDto : Gachnang.Core.Entities.IHasConcurrencyToken
                                         {
                                             public long ConcurrencyToken { get; set; }
                                         }

                                         class Role
                                         {
                                             public string Name { get; set; } = string.Empty;
                                             public long ConcurrencyToken { get; set; }
                                         }

                                         class RoleManager
                                         {
                                             public Task UpdateAsync(Role role) => Task.CompletedTask;
                                         }

                                         class RoleService
                                         {
                                             private readonly RoleManager _manager = new();
                                             private readonly Role _entity = new();

                                             public async Task UpdateAsync(
                                                 RoleUpdateDto dto)
                                             {
                                                 /*save*/
                                             }
                                         }
                                         """;

    private const string Save = "await _manager.UpdateAsync(_entity);";

    /// <summary>Validates that a service saving an entity without comparing the token of the update dto warns.</summary>
    [Fact(DisplayName = "UpdateWithoutTokenValidation_Warns")]
    public async Task UpdateWithoutTokenValidation_Warns_Async()
    {
        string testCode = WithSave(Save);

        await VerifyAnalyzerAsync(testCode, Expected(testCode));
    }

    /// <summary>Validates that the same save does not warn when the token of the caller is compared before it.</summary>
    [Fact(DisplayName = "UpdateWithTokenValidationBeforeSave_NoWarn")]
    public async Task UpdateWithTokenValidationBeforeSave_NoWarn_Async()
    {
        await VerifyAnalyzerAsync(WithSave(Validation + Save));
    }

    /// <summary>Validates that comparing the token after the save is too late and still warns.</summary>
    [Fact(DisplayName = "UpdateWithTokenValidationAfterSave_Warns")]
    public async Task UpdateWithTokenValidationAfterSave_Warns_Async()
    {
        string testCode = WithSave(Save + Validation);

        await VerifyAnalyzerAsync(testCode, Expected(testCode));
    }

    /// <summary>Validates that a service method receiving the token but never saving does not warn.</summary>
    [Fact(DisplayName = "NoSave_NoWarn")]
    public async Task NoSave_NoWarn_Async()
    {
        await VerifyAnalyzerAsync(WithSave(string.Empty));
    }

    /// <summary>Validates that a type which is not a service is left alone, a mapper applies a dto without the token.</summary>
    [Fact(DisplayName = "NotAServiceType_NoWarn")]
    public async Task NotAServiceType_NoWarn_Async()
    {
        await VerifyAnalyzerAsync(WithSave(Save).Replace("class RoleService", "class RoleMapper"));
    }

    /// <summary>Validates that a data transfer object without a concurrency token needs no validation.</summary>
    [Fact(DisplayName = "DtoWithoutConcurrencyToken_NoWarn")]
    public async Task DtoWithoutConcurrencyToken_NoWarn_Async()
    {
        const string testCode = """
                                using System.Threading.Tasks;

                                class RoleUpdateDto { public string Name { get; set; } = string.Empty; }

                                class Role { }

                                class RoleManager { public Task UpdateAsync(Role role) => Task.CompletedTask; }

                                class RoleService
                                {
                                    private readonly RoleManager _manager = new();

                                    public async Task UpdateAsync(
                                        RoleUpdateDto dto)
                                    {
                                        await _manager.UpdateAsync(new Role());
                                    }
                                }
                                """;

        await VerifyAnalyzerAsync(testCode);
    }

    private static string WithSave(string save)
    {
        return ServiceSource.Replace("/*save*/", save);
    }

    private static DiagnosticResult Expected(string testCode)
    {
        int index = testCode.IndexOf(ParameterMarker, StringComparison.Ordinal);
        Assert.True(index >= 0, $"the marker '{ParameterMarker}' is not part of the test source");

        int line = testCode.Take(index).Count(c => c == '\n') + 1;
        int column = index - testCode.LastIndexOf('\n', index);

        return new DiagnosticResult(RuleIdentifiers.Application.ConcurrencyTokenValidation, DiagnosticSeverity.Warning)
            .WithLocation(line, column);
    }

    /// <summary>Verifies the analyzer diagnostics for the given source code.</summary>
    private static Task VerifyAnalyzerAsync(string source, params DiagnosticResult[] expected)
    {
        const string stubs = """
                             namespace Gachnang.Core.Entities
                             {
                                 public interface IHasConcurrencyToken { long ConcurrencyToken { get; set; } }
                             }
                             """;

        CSharpAnalyzerTestLangVersion12<ConcurrencyTokenValidationAnalyzer, DefaultVerifier> test = new()
        {
            TestCode = source + stubs,
        };
        test.ExpectedDiagnostics.AddRange(expected);
        return test.RunAsync();
    }
}
