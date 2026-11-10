using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Testing;
using Gachnang.Core.Analyzers;
using Gachnang.Core.Analyzers.Rules;
using Gachnang.Core.Problems;
using Gachnang.Core.Types;

namespace Gachnang.Core.Rules;

/// <summary>Contains tests for the <see cref="ResultPatternCheckAnalyzer" />.</summary>
public sealed class ResultPatternCheckAnalyzerTests
{
    /// <summary>Validates that no warning is produced when result is returned as Task.</summary>
    [Fact(DisplayName = "ResultPattern_NoWarns_WhenReturned_Task")]
    public async Task ResultPattern_NoWarns_WhenReturned_Task_Async()
    {
        const string testCode = @"
using System.Linq;
using System.Threading.Tasks;
using Gachnang.Core.Types;
using Gachnang.Core.Problems;

class TestClass {
    public Task<Result<long, Problem>> TestMethod() {
        return TestMethod2();
    }

    private async Task<Result<long, Problem>> TestMethod2() {
        return 1;
    }
}
";

        await VerifyAnalyzerAsync(testCode);
    }

    /// <summary>Validates that no warning is produced when result is returned as Task (awaited).</summary>
    [Fact(DisplayName = "ResultPattern_NoWarns_WhenReturned_AwaitedTask")]
    public async Task ResultPattern_NoWarns_WhenReturned_AwaitedTask_Async()
    {
        const string testCode = @"
using System.Linq;
using System.Threading.Tasks;
using Gachnang.Core.Types;
using Gachnang.Core.Problems;

class TestClass {
    public async Task<Result<long, Problem>> TestMethod() {
        return await TestMethod2();
    }

    private async Task<Result<long, Problem>> TestMethod2() {
        return 1;
    }
}
";

        await VerifyAnalyzerAsync(testCode);
    }

    /// <summary>Validates that no warning is produced when result is returned.</summary>
    [Fact(DisplayName = "ResultPattern_NoWarns_WhenReturned")]
    public async Task ResultPattern_NoWarns_WhenReturned_Async()
    {
        const string testCode = @"
using System.Linq;
using System.Threading.Tasks;
using Gachnang.Core.Types;
using Gachnang.Core.Problems;

class TestClass {
    public Result<long, Problem> TestMethod() {
        return TestMethod2();
    }

    private Result<long, Problem> TestMethod2() {
        return 1;
    }
}
";

        await VerifyAnalyzerAsync(testCode);
    }

    /// <summary>Validates that no warning is produced when result is saved in a variable (Task).</summary>
    [Fact(DisplayName = "ResultPattern_NoWarns_WhenSaved_Task")]
    public async Task ResultPattern_NoWarns_WhenSaved_Task_Async()
    {
        const string testCode = @"
using System.Linq;
using System.Threading.Tasks;
using Gachnang.Core.Types;
using Gachnang.Core.Problems;

class TestClass {
    public async Task TestMethod() {
        Result<long, Problem> result = await TestMethod2();
    }

    private async Task<Result<long, Problem>> TestMethod2() {
        return 1;
    }
}
";

        await VerifyAnalyzerAsync(testCode);
    }

    /// <summary>Validates that no warning is produced when result is saved in a variable.</summary>
    [Fact(DisplayName = "ResultPattern_NoWarns_WhenSaved")]
    public async Task ResultPattern_NoWarns_WhenSaved_Async()
    {
        const string testCode = @"
using System.Linq;
using System.Threading.Tasks;
using Gachnang.Core.Types;
using Gachnang.Core.Problems;

class TestClass {
    public async Task TestMethod() {
        Result<long, Problem> result = TestMethod2();
    }

    private Result<long, Problem> TestMethod2() {
        return 1;
    }
}
";

        await VerifyAnalyzerAsync(testCode);
    }

    /// <summary>Validates that no warning is produced when result is explicitly discarded.</summary>
    [Fact(DisplayName = "ResultPattern_NoWarns_WhenDiscarded")]
    public async Task ResultPattern_NoWarns_WhenDiscarded_Async()
    {
        const string testCode = @"
using System.Linq;
using System.Threading.Tasks;
using Gachnang.Core.Types;
using Gachnang.Core.Problems;

class TestClass {
    public async Task TestMethod() {
        Result<long, Problem> _ = TestMethod2();
    }

    private Result<long, Problem> TestMethod2() {
        return 1;
    }
}
";

        await VerifyAnalyzerAsync(testCode);
    }

    /// <summary>Validates that no warning is produced when result is explicitly discarded (Task).</summary>
    [Fact(DisplayName = "ResultPattern_NoWarns_WhenDiscarded_Task")]
    public async Task ResultPattern_NoWarns_WhenDiscarded_Task_Async()
    {
        const string testCode = @"
using System.Linq;
using System.Threading.Tasks;
using Gachnang.Core.Types;
using Gachnang.Core.Problems;

class TestClass {
    public async Task TestMethod() {
        Result<long, Problem> _ = await TestMethod2();
    }

    private async Task<Result<long, Problem>> TestMethod2() {
        return 1;
    }
}
";

        await VerifyAnalyzerAsync(testCode);
    }

    /// <summary>Validates that a warning is produced when result is not saved or used (Task).</summary>
    [Fact(DisplayName = "ResultPattern_Warns_Single_Task")]
    public async Task ResultPattern_Warns_Single_Task_Async()
    {
        const string testCode = @"
using System.Linq;
using System.Threading.Tasks;
using Gachnang.Core.Types;
using Gachnang.Core.Problems;

class TestClass {
    public async Task TestMethod() {
        await TestMethod2();
    }

    private async Task<Result<long, Problem>> TestMethod2() {
        return 1;
    }
}
";
        DiagnosticResult expected =
            new DiagnosticResult(RuleIdentifiers.Common.ResultPatternCheck, DiagnosticSeverity.Warning).WithLocation(
                9,
                15);

        await VerifyAnalyzerAsync(testCode, expected);
    }

    /// <summary>Validates that a warning is produced when result is not saved or used.</summary>
    [Fact(DisplayName = "ResultPattern_Warns_Single")]
    public async Task ResultPattern_Warns_Single_Async()
    {
        const string testCode = @"
using System.Linq;
using System.Threading.Tasks;
using Gachnang.Core.Types;
using Gachnang.Core.Problems;

class TestClass {
    public void TestMethod() {
        TestMethod2();
    }

    private Result<long, Problem> TestMethod2() {
        return 1;
    }
}
";
        DiagnosticResult expected = new DiagnosticResult(
            RuleIdentifiers.Common.ResultPatternCheck,
            DiagnosticSeverity.Warning).WithLocation(9, 9);

        await VerifyAnalyzerAsync(testCode, expected);
    }

    /// <summary>Validates that warnings are produced when multiple results are not saved or used (Task).</summary>
    [Fact(DisplayName = "ResultPattern_Warns_Multiple_Task")]
    public async Task ResultPattern_Warns_Multiple_Task_Async()
    {
        const string testCode = @"
using System.Linq;
using System.Threading.Tasks;
using Gachnang.Core.Types;
using Gachnang.Core.Problems;

class TestClass {
    public async Task TestMethod() {
        await TestMethod2();
        await TestMethod3();

        IService service = new Service();
        await service.DoWorkAsync();

        Service service2 = new Service();
        await service2.DoWorkAsync();
    }

    private async Task<Result<long, Problem>> TestMethod2() {
        return 1;
    }

    private async Task<Result<long, Problem>> TestMethod3() {
        return NotFoundProblem.Instance;
    }
}

public interface IService {
    Task<Result<string, Problem>> DoWorkAsync();
}

public class Service : IService {
    public async Task<Result<string, Problem>> DoWorkAsync() {
        return ""Cookies"";
    }
}
";
        DiagnosticResult expected1 =
            new DiagnosticResult(RuleIdentifiers.Common.ResultPatternCheck, DiagnosticSeverity.Warning).WithLocation(
                9,
                15);

        DiagnosticResult expected2 =
            new DiagnosticResult(RuleIdentifiers.Common.ResultPatternCheck, DiagnosticSeverity.Warning).WithLocation(
                10,
                15);

        DiagnosticResult expected3 =
            new DiagnosticResult(RuleIdentifiers.Common.ResultPatternCheck, DiagnosticSeverity.Warning).WithLocation(
                13,
                15);

        DiagnosticResult expected4 =
            new DiagnosticResult(RuleIdentifiers.Common.ResultPatternCheck, DiagnosticSeverity.Warning).WithLocation(
                16,
                15);

        await VerifyAnalyzerAsync(testCode, expected1, expected2, expected3, expected4);
    }

    /// <summary>Validates that warnings are produced when multiple results are not saved or used.</summary>
    [Fact(DisplayName = "ResultPattern_Warns_Multiple")]
    public async Task ResultPattern_Warns_Multiple_Async()
    {
        const string testCode = @"
using System.Linq;
using System.Threading.Tasks;
using Gachnang.Core.Types;
using Gachnang.Core.Problems;

class TestClass {
    public void TestMethod() {
        TestMethod2();
        TestMethod3();

        IService service = new Service();
        service.DoWork();

        Service service2 = new Service();
        service2.DoWork();
    }

    private Result<long, Problem> TestMethod2() {
        return 1;
    }

    private Result<long, Problem> TestMethod3() {
        return NotFoundProblem.Instance;
    }
}

public interface IService {
    Result<string, Problem> DoWork();
}

public class Service : IService {
    public Result<string, Problem> DoWork() {
        return ""Cookies"";
    }
}
";
        DiagnosticResult expected1 = new DiagnosticResult(
            RuleIdentifiers.Common.ResultPatternCheck,
            DiagnosticSeverity.Warning).WithLocation(9, 9);

        DiagnosticResult expected2 =
            new DiagnosticResult(RuleIdentifiers.Common.ResultPatternCheck, DiagnosticSeverity.Warning).WithLocation(
                10,
                9);

        DiagnosticResult expected3 =
            new DiagnosticResult(RuleIdentifiers.Common.ResultPatternCheck, DiagnosticSeverity.Warning).WithLocation(
                13,
                9);

        DiagnosticResult expected4 =
            new DiagnosticResult(RuleIdentifiers.Common.ResultPatternCheck, DiagnosticSeverity.Warning).WithLocation(
                16,
                9);

        await VerifyAnalyzerAsync(testCode, expected1, expected2, expected3, expected4);
    }

    /// <summary>Verifies the analyzer diagnostics for the given source code.</summary>
    private static Task VerifyAnalyzerAsync(string source, params DiagnosticResult[] expected)
    {
        const string stubs = @"
namespace Gachnang.Core.Types
{
    public readonly struct Result<TValue, TProblem>
    {
        public bool IsSuccess { get; }
        public TValue Value => throw new System.NotImplementedException();
        public TProblem Problem => throw new System.NotImplementedException();

        public Result(TValue value) { IsSuccess = true; }
        public Result(TProblem problem) { IsSuccess = false; }

        public static implicit operator Result<TValue, TProblem>(TValue value) => new(value);
        public static implicit operator Result<TValue, TProblem>(TProblem problem) => new(problem);
    }
}

namespace Gachnang.Core.Problems
{
    public class Problem { }
    public sealed class NotFoundProblem : Problem
    {
        public static NotFoundProblem Instance { get; } = new();
    }
}
";

        CSharpAnalyzerTestLangVersion12<ResultPatternCheckAnalyzer, DefaultVerifier> test = new()
        {
            TestCode = source + stubs,
        };

        test.AddReferences(typeof(Result<,>));
        test.AddReferences<Problem>();

        test.ExpectedDiagnostics.AddRange(expected);
        return test.RunAsync();
    }
}