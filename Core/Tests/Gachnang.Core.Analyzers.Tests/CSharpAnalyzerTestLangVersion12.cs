using System.Reflection;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Testing;

namespace Gachnang.Core;

internal sealed class CSharpAnalyzerTestLangVersion12<TAnalyzer, TVerifier> : CSharpAnalyzerTest<TAnalyzer, TVerifier>
    where TAnalyzer : DiagnosticAnalyzer, new()
    where TVerifier : IVerifier, new()
{
    public CSharpAnalyzerTestLangVersion12()
    {
        // Ensure .NET 9 reference assemblies are used
        TestState.ReferenceAssemblies = ReferenceAssemblies.Net.Net90;
    }

    public void AddReferences<T>()
    {
        AddReferences(typeof(T));
    }

    public void AddReferences(Type type)
    {
        AddReferences(type.Assembly);
    }

    public void AddReferences(Assembly assembly)
    {
        TestState.AdditionalReferences.Add(MetadataReference.CreateFromFile(assembly.Location));
    }

    protected override ParseOptions CreateParseOptions()
    {
        return new CSharpParseOptions(LanguageVersion.CSharp12, DocumentationMode.Diagnose);
    }
}
