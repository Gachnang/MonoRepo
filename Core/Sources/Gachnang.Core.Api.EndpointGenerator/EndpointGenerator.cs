using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using System.Text;
using Gachnang.Core.Api.EndpointGeneration.Attributes;
using Gachnang.Core.Api.EndpointGeneration.Data;
using Gachnang.Core.Api.EndpointGeneration.Extensions;
using Gachnang.Core.Api.EndpointGeneration.XmlComments;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Gachnang.Core.Api.EndpointGeneration;

/// <summary>Incremental source generator that produces Refit endpoint registration code.</summary>
[Generator]
public class EndpointGenerator : IIncrementalGenerator
{
    private const string ConfigMethodNamePrefix = "ConfigureEndpoint_";

    /// <summary>Appends the construction of a single multipart file part value from an already-bound IFormFile.</summary>
    /// <summary>Maps each multipart file-part simple type name to its fully-qualified generated-code form.</summary>
    private static readonly Dictionary<string, string> MultipartFilePartQualifiedNames = new(StringComparer.Ordinal)
    {
        ["StreamPart"] = "global::Refit.StreamPart",
        ["ByteArrayPart"] = "global::Refit.ByteArrayPart",
        ["FileInfoPart"] = "global::Refit.FileInfoPart",
        ["Stream"] = "global::System.IO.Stream",
        ["FileInfo"] = "global::System.IO.FileInfo",
    };

    private static readonly HashSet<SpecialType> SimpleQuerySpecialTypes = new()
    {
        SpecialType.System_Boolean,
        SpecialType.System_Byte,
        SpecialType.System_SByte,
        SpecialType.System_Int16,
        SpecialType.System_UInt16,
        SpecialType.System_Int32,
        SpecialType.System_UInt32,
        SpecialType.System_Int64,
        SpecialType.System_UInt64,
        SpecialType.System_Single,
        SpecialType.System_Double,
        SpecialType.System_Decimal,
        SpecialType.System_Char,
        SpecialType.System_String,
    };

    private static readonly HashSet<string> SimpleQueryFullTypes = new(StringComparer.Ordinal)
    {
        "global::System.Guid",
        "global::System.DateTime",
        "global::System.DateTimeOffset",
        "global::System.DateOnly",
        "global::System.TimeOnly",
        "global::System.TimeSpan",
        "global::System.Uri",
    };

    /// <summary>Registers the incremental pipeline with the compiler.</summary>
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        // Comments for members defined in referenced assemblies cannot be read via
        // ISymbol.GetDocumentationCommentXml() (dotnet/roslyn#23673), so they are resolved from the compiler-generated
        // .xml files passed as AdditionalFiles. Source symbols keep their inline documentation.
        IncrementalValueProvider<ImmutableDictionary<string, XmlComment>> xmlDocComments
            = GetAdditionalXmlDocumentation(context);

        context.RegisterSourceOutput(
            GetControllerForRefitAttributes(context).Combine(xmlDocComments),
            (sourceProductionContext, pair) => GenerateCode(sourceProductionContext, pair.Left, pair.Right));
    }

    /// <summary>Builds a doc-comment-id to XmlComment lookup from AdditionalFiles ending in .xml.</summary>
    private static IncrementalValueProvider<ImmutableDictionary<string, XmlComment>> GetAdditionalXmlDocumentation(
        IncrementalGeneratorInitializationContext context)
    {
        return context
            .AdditionalTextsProvider
            .Where(static file => file.Path.EndsWith(".xml", StringComparison.OrdinalIgnoreCase))
            .Collect()
            .Select((files, cancellationToken) => XmlCommentTransformer.BuildLookup(files, cancellationToken));
    }

    /// <summary>Filters syntax nodes to only those that are class declarations with attribute lists.</summary>
    /// <param name="syntaxNode">The syntax node to check.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>True if the node is a class with attributes.</returns>
    private static bool ControllerForRefitAttributesFilter(SyntaxNode syntaxNode, CancellationToken cancellationToken)
    {
        return syntaxNode is ClassDeclarationSyntax classDeclarationSyntax &&
            classDeclarationSyntax.AttributeLists.Count > 0;
    }

    /// <summary>Gets the incremental value provider that collects all endpoints decorated with EndpointForRefitAttribute.</summary>
    /// <param name="context">The generator initialization context.</param>
    /// <returns>An incremental provider that yields arrays of Endpoint data.</returns>
    private static IncrementalValueProvider<ImmutableArray<Endpoint>> GetControllerForRefitAttributes(
        IncrementalGeneratorInitializationContext context)
    {
        // EndpointForRefitAttribute<TInterface>
        return context
            .SyntaxProvider.ForAttributeWithMetadataName(
                $"{AbstractsAttributes.EndpointForRefitAttribute}`1",
                ControllerForRefitAttributesFilter,
                Transformer.Transform)
            .Collect();
    }

    /// <summary>Entry point for code generation. Generates both registration and endpoint code.</summary>
    /// <param name="sourceProductionContext">The source production context for adding source files.</param>
    /// <param name="controllerForRefits">Array of Endpoint data to generate code for.</param>
    /// <param name="xmlDocComments">Lookup of doc-comment-id to XmlComment built from AdditionalFiles (.xml).</param>
    private static void GenerateCode(
        SourceProductionContext sourceProductionContext,
        ImmutableArray<Endpoint> controllerForRefits,
        ImmutableDictionary<string, XmlComment> xmlDocComments)
    {
        try
        {
            GenerateCodeRegister(sourceProductionContext, controllerForRefits, xmlDocComments);
            GenerateCodeEndpoints(sourceProductionContext, controllerForRefits, xmlDocComments);
        }
        catch (Exception ex)
        {
            sourceProductionContext.ReportDiagnostic(Diagnostics.OnException(ex));
        }
    }

    /// <summary>Appends the shared using directives used by every generated file.</summary>
    private static void AppendUsings(StringBuilder sb)
    {
        sb
            .AppendIndentedLine("using System;")
            .AppendIndentedLine("using System.Collections.Generic;")
            .AppendIndentedLine("using System.Diagnostics;")
            .AppendIndentedLine("using System.Diagnostics.CodeAnalysis;")
            .AppendIndentedLine("using System.Threading.Tasks;")
            .AppendIndentedLine("using Microsoft.AspNetCore.Builder;")
            .AppendIndentedLine("using Microsoft.AspNetCore.Routing;")
            .AppendIndentedLine("using Microsoft.AspNetCore.Http;")
            .AppendIndentedLine("using Microsoft.Extensions.DependencyInjection;")
            .AppendIndentedLine("using Gachnang.Core.Api.Extensions;")
            .AppendIndentedLine("using Gachnang.Core.Extensions;")
            .AppendIndentedLine("using Gachnang.Core.XmlComments;")
            .AppendLine();
    }

    /// <summary>Generates the code for the endpoints.</summary>
    private static void GenerateCodeRegister(
        SourceProductionContext sourceProductionContext,
        ImmutableArray<Endpoint> controllerForRefits,
        ImmutableDictionary<string, XmlComment> xmlDocComments)
    {
        // Schema documentation of the objects the endpoints request and return, once per schema.
        IReadOnlyList<EndpointSchemaWriter.Schema> schemas = EndpointSchemaWriter.CollectSchemas(
            controllerForRefits,
            xmlDocComments,
            IsSchemaParameter);

        StringBuilder sbRegister = new();
        sbRegister.AppendLine(Constants.FileHeader);

        // namespace
        sbRegister.AppendIndentedLine("namespace Gachnang.Core.Api;").AppendLine();

        // usings
        AppendUsings(sbRegister);

        // class declaration
        sbRegister
            .AppendIndentedLine("/// <summary>")
            .AppendIndentedLine("/// Registers the refit endpoints to the <see cref=\"IServiceCollection\" />.")
            .AppendIndentedLine("/// </summary>")
            .AppendIndentedLine("[ExcludeFromCodeCoverage]")
            .AppendIndentedLine("[DebuggerNonUserCode]")
            .AppendIndented("internal static class ")
            .AppendIndentedLine(Constants.RegisterClassName)
            .AppendIndentedLine("{")
            .IncreaseIndentation();

        // methods
        GenerateCodeRegisterMethods(controllerForRefits, sbRegister, schemas.Count > 0);

        // end class
        sbRegister.DecreaseIndentation().AppendIndentedLine("}").AppendLine();

        // schema documentation of this assembly
        if (schemas.Count > 0)
        {
            EndpointSchemaWriter.AppendSourceClass(sbRegister, schemas);
        }

        sbRegister.Append(Constants.FileFooter);

        sourceProductionContext.AddSource(
            $"{Constants.RegisterClassName}.g.cs",
            sbRegister.ToString().Replace("\r\n", "\n"));
    }

    /// <summary>Appends a services.AddScoped registration for each endpoint class against its generated interface.</summary>
    private static void AppendScopedRegistrations(
        ImmutableArray<Endpoint> controllerForRefits,
        StringBuilder sbRegister)
    {
        foreach (Endpoint controllerForRefit in controllerForRefits)
        {
            if (controllerForRefit.EndpointClass is null || controllerForRefit.InterfaceName is null)
            {
                continue;
            }

            // register the concrete endpoint class against its generated interface so that
            // proxies can resolve it from DI via the interface.
            sbRegister
                .AppendIndented("services.AddScoped<")
                .Append(
                    controllerForRefit.EndpointClass.ContainingNamespace.ToDisplayString(
                        SymbolDisplayFormat.FullyQualifiedFormat))
                .Append('.')
                .Append(controllerForRefit.InterfaceName)
                .Append(", ")
                .Append(controllerForRefit.EndpointClass.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat))
                .AppendLine(">();");
        }
    }

    /// <summary>Appends a dictionary entry mapping each endpoint to its configuration method.</summary>
    private static void AppendMapEntries(ImmutableArray<Endpoint> controllerForRefits, StringBuilder sbRegister)
    {
        foreach (Endpoint controllerForRefit in controllerForRefits)
        {
            sbRegister
                .AppendIndentedLine("{")
                .IncreaseIndentation()
                .AppendIndented("nameof(")
                .Append(controllerForRefit.EndpointClass!.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat))
                .AppendLine("),")
                .AppendIndented()
                .Append(
                    controllerForRefit.EndpointClass.ContainingNamespace.ToDisplayString(
                        SymbolDisplayFormat.FullyQualifiedFormat))
                .Append('.')
                .Append(GetConfigurationClassName(controllerForRefit.InterfaceName!))
                .Append(".ConfigureEndpoints(endpointRouteBuilder)")
                .AppendLine()
                .DecreaseIndentation()
                .AppendIndentedLine("},");
        }
    }

    /// <summary>Generates the AddRefitEndpoints and MapRefitEndpoints methods into the register class.</summary>
    private static void GenerateCodeRegisterMethods(
        ImmutableArray<Endpoint> controllerForRefits,
        StringBuilder sbRegister,
        bool hasSchemas)
    {
        // AddRefitEndpoints
        sbRegister
            .AppendIndentedLine("/// <summary>")
            .AppendIndentedLine("/// Registers the refit endpoints to the <see cref=\"IServiceCollection\" />.")
            .AppendIndentedLine("/// </summary>")
            .AppendIndentedLine(
                "internal static IServiceCollection AddRefitEndpoints(this IServiceCollection services)")
            .AppendIndentedLine("{")
            .IncreaseIndentation();

        AppendScopedRegistrations(controllerForRefits, sbRegister);

        if (hasSchemas)
        {
            // The documented schemas of this assembly are handed to the registry through a source.
            sbRegister.AppendIndentedLine(
                $"services.AddSingleton<IXmlCommentSchemaSource, {Constants.SchemaSourceClassName}>();");
        }

        sbRegister.AppendIndentedLine("return services;").DecreaseIndentation().AppendIndentedLine("}").AppendLine();

        // MapRefitEndpoints
        sbRegister
            .AppendIndentedLine("/// <summary>")
            .AppendIndentedLine("/// Maps the refit endpoints to the <see cref=\"IEndpointRouteBuilder\" />.")
            .AppendIndentedLine("/// </summary>")
            .AppendIndentedLine(
                "internal static IReadOnlyDictionary<string, IReadOnlyDictionary<string, IEndpointConventionBuilder>> MapRefitEndpoints(this IEndpointRouteBuilder endpointRouteBuilder)")
            .AppendIndentedLine("{")
            .IncreaseIndentation()
            .AppendIndentedLine(
                "return new Dictionary<string, IReadOnlyDictionary<string, IEndpointConventionBuilder>>")
            .AppendIndentedLine("{")
            .IncreaseIndentation();

        AppendMapEntries(controllerForRefits, sbRegister);

        sbRegister.DecreaseIndentation().AppendIndentedLine("};").DecreaseIndentation().AppendIndentedLine("}");
    }

    /// <summary>Generates the code for all the found endpoints.</summary>
    private static void GenerateCodeEndpoints(
        SourceProductionContext sourceProductionContext,
        ImmutableArray<Endpoint> controllerForRefits,
        ImmutableDictionary<string, XmlComment> xmlDocComments)
    {
        foreach (Endpoint controllerForRefit in controllerForRefits)
        {
            sourceProductionContext.CancellationToken.ThrowIfCancellationRequested();

            foreach (Diagnostic diagnostic in controllerForRefit.Diagnostics)
            {
                sourceProductionContext.ReportDiagnostic(diagnostic);
            }

            if (controllerForRefit.EndpointClass is null ||
                controllerForRefit.InterfaceName is null ||
                controllerForRefit.RefitInterface is null)
            {
                if (controllerForRefit.Diagnostics.Count == 0)
                {
                    sourceProductionContext.ReportDiagnostic(
                        Diagnostics.OnException(new InvalidOperationException("Unexpected null values")));
                }

                continue;
            }

            try
            {
                sourceProductionContext.AddSource(
                    $"{controllerForRefit.InterfaceName}.g.cs",
                    GenerateCodeEndpoint(sourceProductionContext, controllerForRefit, xmlDocComments)
                        .Replace("\r\n", "\n"));
            }
            catch (Exception ex)
            {
                sourceProductionContext.ReportDiagnostic(Diagnostics.OnException(ex));
            }
        }
    }

    /// <summary>Generates the code for endpoint <paramref name="endpoint" />.</summary>
    [SuppressMessage(
        "MA0051",
        "MA0051",
        Justification
            = "Only 2 lines over the limit of 60; emits one generated endpoint file top to bottom (namespace, usings, interface declaration, configuration class) in the order the generated code reads.")]
    private static string GenerateCodeEndpoint(
        SourceProductionContext sourceProductionContext,
        Endpoint endpoint,
        ImmutableDictionary<string, XmlComment> xmlDocComments)
    {
        StringBuilder sb = new();
        sb.AppendLine(Constants.FileHeader);

        // namespace (everything below the namespace block lives one level deeper)
        sb
            .AppendIndented("namespace ")
            .AppendIndentedLine(
                endpoint.EndpointClass!.ContainingNamespace.ToDisplayString(Constants.QualifiedNameOnlyFormat))
            .AppendIndentedLine("{")
            .IncreaseIndentation();

        // usings
        AppendUsings(sb);

        string interfaceName = endpoint.InterfaceName!;
        string configurationClassName = GetConfigurationClassName(interfaceName);

        // interface declaration - the contract that the decorated class implements.
        sb
            .AppendIndentedLine("/// <summary>")
            .AppendIndented("/// Generated endpoint for Refit interface <see cref=\"")
            .Append(endpoint.RefitInterface!.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat))
            .AppendLine("\" />.")
            .AppendIndentedLine("/// </summary>")
            .AppendIndented("public interface ")
            .Append(interfaceName)
            .AppendLine()
            .AppendIndentedLine("{")
            .IncreaseIndentation();

        // abstract method signatures on the interface (implemented by the decorated class).
        GenerateCodeInterfaceMethods(endpoint, sb, sourceProductionContext.CancellationToken);

        sb.DecreaseIndentation().AppendIndentedLine("}").AppendLine();

        // static configuration holder - hosts ConfigureEndpoints and the per-method proxy/config methods.
        sb
            .AppendIndentedLine("/// <summary>")
            .AppendIndented("/// Configuration for ")
            .Append(interfaceName)
            .Append('.')
            .AppendIndentedLine("/// </summary>")
            .AppendIndentedLine("[ExcludeFromCodeCoverage]")
            .AppendIndentedLine("[DebuggerNonUserCode]")
            .AppendIndented("internal static class ")
            .Append(configurationClassName)
            .AppendLine()
            .AppendIndentedLine("{")
            .IncreaseIndentation();

        GenerateCodeEndpointMethods(endpoint, sb, xmlDocComments, sourceProductionContext.CancellationToken);

        // end configuration class / namespace
        sb
            .DecreaseIndentation()
            .AppendIndentedLine("}")
            .DecreaseIndentation()
            .AppendIndentedLine("}")
            .Append(Constants.FileFooter);

        return sb.ToString();
    }

    /// <summary>Generates the code for the methods of the endpoint <paramref name="endpoint" />.</summary>
    /// <summary>Generates the ConfigureEndpoints body plus all per-method configuration into the given builder.</summary>
    private static void GenerateCodeEndpointMethods(
        Endpoint endpoint,
        StringBuilder sb,
        ImmutableDictionary<string, XmlComment> xmlDocComments,
        CancellationToken cancellationToken)
    {
        // configureEndpoints calling the... (own builder, its content is a member of the configuration class)
        StringBuilder sbConfigureEndpoints = new();
        sbConfigureEndpoints.IncreaseIndentation().IncreaseIndentation();
        sbConfigureEndpoints
            .AppendLine()
            // xml comment
            .AppendIndentedLine("/// <summary>")
            .AppendIndentedLine("/// Configures the endpoints for this endpoint.")
            .AppendIndentedLine("/// </summary>")
            .AppendIndentedLine("/// <returns>")
            .AppendIndentedLine("/// Dictionary of endpoint method names and their configuration builders.")
            .AppendIndentedLine("/// </returns>")
            // method signature
            .AppendIndentedLine(
                "public static IReadOnlyDictionary<string, IEndpointConventionBuilder> ConfigureEndpoints(IEndpointRouteBuilder endpointRouteBuilder)")
            // method body
            .AppendIndentedLine("{")
            .IncreaseIndentation()
            .AppendIndentedLine("IEndpointRouteBuilder b = endpointRouteBuilder")
            .IncreaseIndentation()
            .AppendIndented(".MapGroup(")
            .Append(
                !string.IsNullOrEmpty(endpoint.GroupPrefix) ? ToLiteral(endpoint.GroupPrefix!, true) : "string.Empty")
            .Append(')');

        AppendGroupWithTags(sbConfigureEndpoints, endpoint.Tags);

        sbConfigureEndpoints
            .AppendLine(";")
            .DecreaseIndentation()
            .AppendLine()
            .AppendIndentedLine("return new Dictionary<string, IEndpointConventionBuilder>()")
            .AppendIndentedLine("{")
            .IncreaseIndentation();

        // ... single refit methods ...
        foreach (RefitMethod refitMethod in endpoint.RefitMethods)
        {
            cancellationToken.ThrowIfCancellationRequested();
            GenerateCodeEndpointMethod(
                endpoint,
                refitMethod,
                sb,
                sbConfigureEndpoints,
                xmlDocComments,
                cancellationToken);
        }

        // ... and returning their configuration
        sbConfigureEndpoints
            .DecreaseIndentation()
            .AppendIndentedLine("};")
            .DecreaseIndentation()
            .AppendIndentedLine("}");

        sb.AppendLine(sbConfigureEndpoints.ToString());
    }

    /// <summary>Generates the configuration and proxy methods for a single Refit method.</summary>
    private static void GenerateCodeEndpointMethod(
        Endpoint endpoint,
        RefitMethod refitMethod,
        StringBuilder sbMethods,
        StringBuilder sbConfigureEndpoints,
        ImmutableDictionary<string, XmlComment> xmlDocComments,
        CancellationToken cancellationToken)
    {
        // We create two methods:
        // 1. The method which configures the minimal api.
        // 2. The local proxy method called by the minimal api endpoint which proxies the call to the
        //    interface implementation resolved from DI. We add attributes to parameters like [FromBody]
        //    which are necessary for model binding in minimal APIs but not part of the interface signature.

        // For multipart endpoints the proxy delegate binds non-file form fields directly and reads file
        // parts from HttpRequest.Form.Files, so its parameter list excludes file part parameters.
        bool excludeMultipartFileParts = refitMethod.IsMultipart;
        string parameters = GenerateCodeMethodParameters(refitMethod, excludeMultipartFileParts);
        GenerateCodeMethodConfigure(
            endpoint,
            refitMethod,
            sbMethods,
            parameters,
            sbConfigureEndpoints,
            xmlDocComments,
            cancellationToken);
    }

    /// <summary>Generates the interface method signatures (contract) for each Refit method.</summary>
    private static void GenerateCodeInterfaceMethods(
        Endpoint endpoint,
        StringBuilder sbMethods,
        CancellationToken cancellationToken)
    {
        foreach (RefitMethod refitMethod in endpoint.RefitMethods)
        {
            cancellationToken.ThrowIfCancellationRequested();

            string parameters = GenerateCodeMethodParameters(refitMethod);

            sbMethods
                .AppendLine()
                // add xml comment
                .AppendIndentedLine("/// <summary>")
                .AppendIndented("/// Executes the endpoint for <see cref=\"")
                .Append(refitMethod.MethodSymbol.ToDisplayString(Constants.QualifiedNameOnlyFormat))
                .AppendLine("\" />.")
                .AppendIndentedLine("/// </summary>")
                // interface method signature (no body - implemented by the decorated class)
                .AppendIndented("Task<global::Microsoft.AspNetCore.Http.IResult> ")
                .Append(refitMethod.MethodSymbol.Name)
                .Append(parameters)
                .AppendLine(";");
        }
    }

    private static void GenerateCodeMethodProxy(
        Endpoint endpoint,
        RefitMethod refitMethod,
        StringBuilder sbMethods,
        string parameters,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        string interfaceName = endpoint.InterfaceName!;

        sbMethods
            // add method signature
            .AppendIndented("static Task<global::Microsoft.AspNetCore.Http.IResult> ")
            .Append(refitMethod.MethodSymbol.Name)
            .AppendLine(parameters)
            // add method body
            .AppendIndentedLine("{")
            .IncreaseIndentation()
            .AppendIndented()
            .Append(
                endpoint.EndpointClass!.ContainingNamespace.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat))
            .Append('.')
            .Append(interfaceName)
            .Append(" endpoint = ")
            .Append("httpContext.RequestServices.GetRequiredService<")
            .Append(
                endpoint.EndpointClass.ContainingNamespace.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat))
            .Append('.')
            .Append(interfaceName)
            .AppendLine(">();");

        // For multipart endpoints, construct each file part from HttpRequest.Form.Files because minimal APIs
        // cannot model-bind Refit wrapper types (StreamPart/ByteArrayPart/FileInfoPart) or raw stream/bytes.
        if (refitMethod.IsMultipart)
        {
            foreach (RefitParameter parameter in refitMethod.Parameters)
            {
                if (IsMultipartFilePart(parameter))
                {
                    AppendMultipartFileBinding(sbMethods, parameter);
                }
            }
        }

        sbMethods
            .AppendIndented("return endpoint.")
            .Append(refitMethod.MethodSymbol.Name)
            .AppendLine("(")
            .IncreaseIndentation()
            .AppendIndented("httpContext");

        foreach (RefitParameter parameter in refitMethod.Parameters)
        {
            sbMethods.Append(',').AppendLine().AppendIndented().Append(parameter.ParameterSymbol.Name);
        }

        sbMethods.DecreaseIndentation().AppendLine(");").DecreaseIndentation().AppendIndentedLine("}");
    }

    /// <summary>
    ///     Appends statements that read one multipart file part from HttpRequest.Form.Files into an IFormFile, then
    ///     construct the corresponding wrapper/raw value under the parameter's own name so it can be passed to the contract
    ///     method by its original parameter name.
    /// </summary>
    private static void AppendMultipartFileBinding(StringBuilder sbMethods, RefitParameter parameter)
    {
        string fieldName = GetMultipartFieldName(parameter);
        string formVar = $"__form_{parameter.ParameterSymbol.Name}";

        // Read the uploaded part by its multipart field name; require it to be present.
        sbMethods
            .AppendIndented()
            .Append(Constants.GlobalNamespace)
            .Append("Microsoft.AspNetCore.Http.IFormFile? ")
            .Append(formVar)
            .Append(" = httpContext.Request.Form.Files[")
            .Append(ToLiteral(fieldName, true))
            .AppendLine("];")
            .AppendIndented("if (")
            .Append(formVar)
            .Append(" is null) throw new ")
            .Append(Constants.GlobalNamespace)
            .Append("Microsoft.AspNetCore.Http.BadHttpRequestException(\"Missing required multipart part '")
            .Append(fieldName)
            .AppendLine("'.\");");

        sbMethods.AppendIndented();
        AppendMultipartFileConstruction(sbMethods, parameter, formVar);
    }

    [SuppressMessage(
        "MA0051",
        "MA0051",
        Justification
            = "100 lines over the limit of 60; one switch arm per multipart file-part type (StreamPart, ByteArrayPart, FileInfoPart, Stream, FileInfo, raw byte[]) emits the exact snippet that type needs; splitting per arm would fragment the emitted code generation.")]
    private static void AppendMultipartFileConstruction(
        StringBuilder sbMethods,
        RefitParameter parameter,
        string formVar)
    {
        // The generated code needs a fully-qualified type name. These file-part types are framework/Refit types with
        // well-known namespaces, so map the simple name to its qualified form explicitly: Roslyn can render their
        // namespace as <global namespace> in some harness contexts, making symbol-derived qualification unreliable.
        string typeName = parameter.ParameterSymbol.Type.Name;
        MultipartFilePartQualifiedNames.TryGetValue(typeName, out string? resolved);
        string qualified = resolved ?? string.Empty;

        string name = parameter.ParameterSymbol.Name;

        // Switch on the simple type NAME: robust across compilation contexts where fully-qualified display strings differ.
        switch (parameter.ParameterSymbol.Type.Name)
        {
            case "StreamPart":
                sbMethods
                    .Append(qualified)
                    .Append(' ')
                    .Append(name)
                    .Append(" = new ")
                    .Append(qualified)
                    .Append('(')
                    .Append(formVar)
                    .Append(".OpenReadStream(), ")
                    .Append(formVar)
                    .Append(".FileName, ")
                    .Append(formVar)
                    .AppendLine(".ContentType);");
                break;

            case "ByteArrayPart":
                {
                    string ms = $"__ms_{name}";
                    sbMethods
                        .Append(Constants.GlobalNamespace)
                        .Append("System.IO.MemoryStream ")
                        .Append(ms)
                        .Append(" = new();")
                        .AppendLine()
                        .AppendIndented()
                        .Append(formVar)
                        .Append(".CopyTo(")
                        .Append(ms)
                        .AppendLine(");");
                    sbMethods
                        .Append(qualified)
                        .Append(' ')
                        .Append(name)
                        .Append(" = new ")
                        .Append(qualified)
                        .Append('(')
                        .Append(ms)
                        .Append(".ToArray(), ")
                        .Append(formVar)
                        .Append(".FileName, ")
                        .Append(formVar)
                        .AppendLine(".ContentType);");
                }
                break;

            case "FileInfoPart":
                {
                    string tmp = $"__tmp_{name}";
                    string fs = $"__fs_{name}";
                    sbMethods
                        .Append("string ")
                        .Append(tmp)
                        .Append(" = ")
                        .Append(Constants.GlobalNamespace)
                        .AppendLine("System.IO.Path.GetTempFileName();");
                    sbMethods
                        .Append("using (")
                        .Append(Constants.GlobalNamespace)
                        .Append("System.IO.FileStream ")
                        .Append(fs)
                        .Append(" = ")
                        .Append(Constants.GlobalNamespace)
                        .Append("System.IO.File.Create(")
                        .Append(tmp)
                        .AppendLine("))");
                    sbMethods.AppendIndented("{").Append(formVar).Append(".CopyTo(").Append(fs).AppendLine("); }");
                    sbMethods
                        .Append(qualified)
                        .Append(' ')
                        .Append(name)
                        .Append(" = new ")
                        .Append(qualified)
                        .Append("(new ")
                        .Append(Constants.GlobalNamespace)
                        .Append("System.IO.FileInfo(")
                        .Append(tmp)
                        .Append("), ")
                        .Append(formVar)
                        .Append(".FileName, ")
                        .Append(formVar)
                        .AppendLine(".ContentType);");
                }
                break;

            case "Stream":
                sbMethods
                    .Append(qualified)
                    .Append(' ')
                    .Append(name)
                    .Append(" = ")
                    .Append(formVar)
                    .AppendLine(".OpenReadStream();");
                break;

            case "FileInfo":
                {
                    string tmp = $"__tmp_{name}";
                    string fs = $"__fs_{name}";
                    sbMethods
                        .Append("string ")
                        .Append(tmp)
                        .Append(" = ")
                        .Append(Constants.GlobalNamespace)
                        .AppendLine("System.IO.Path.GetTempFileName();");
                    sbMethods
                        .Append("using (")
                        .Append(Constants.GlobalNamespace)
                        .Append("System.IO.FileStream ")
                        .Append(fs)
                        .Append(" = ")
                        .Append(Constants.GlobalNamespace)
                        .Append("System.IO.File.Create(")
                        .Append(tmp)
                        .AppendLine("))");
                    sbMethods.AppendIndented("{").Append(formVar).Append(".CopyTo(").Append(fs).AppendLine("); }");
                    sbMethods
                        .Append(qualified)
                        .Append(' ')
                        .Append(name)
                        .Append(" = new ")
                        .Append(Constants.GlobalNamespace)
                        .Append("System.IO.FileInfo(")
                        .Append(tmp)
                        .AppendLine(");");
                }
                break;

            default:
                // byte[] and any other raw array: read into a byte[] via MemoryStream.
                {
                    string ms = $"__ms_{name}";
                    sbMethods
                        .Append(Constants.GlobalNamespace)
                        .Append("System.IO.MemoryStream ")
                        .Append(ms)
                        .Append(" = new();")
                        .AppendLine()
                        .AppendIndented()
                        .Append(formVar)
                        .Append(".CopyTo(")
                        .Append(ms)
                        .AppendLine(");");
                    sbMethods.Append("byte[] ").Append(name).Append(" = ").Append(ms).AppendLine(".ToArray();");
                }
                break;
        }
    }

    private static void AppendProducesAndAccepts(StringBuilder sbMethods, RefitMethod refitMethod)
    {
        // produce
        sbMethods.AppendIndented(".Produces(").Append(refitMethod.ProducesStatusCode).Append(", ");

        if (refitMethod.ProducesType is not null)
        {
            sbMethods
                .Append("typeof(")
                .Append(refitMethod.ProducesType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat))
                .Append("), ");
        }
        else
        {
            sbMethods.Append("null, ");
        }

        if (string.IsNullOrEmpty(refitMethod.ProducesContentType))
        {
            sbMethods.Append("null)");
        }
        else
        {
            sbMethods.Append(ToLiteral(refitMethod.ProducesContentType!, true)).Append(')');
        }

        // accepts - specify what content types the endpoint accepts (one level deeper than the produce call)
        sbMethods.IncreaseIndentation();
        AppendAccepts(sbMethods, refitMethod);
        sbMethods.DecreaseIndentation();
    }

    /// <summary>Appends the Accepts metadata for a Refit method.</summary>
    private static void AppendAccepts(StringBuilder sbMethods, RefitMethod refitMethod)
    {
        if (refitMethod.IsMultipart)
        {
            // For multipart endpoints, generate Accepts for IFormFile (minimal API can bind this)
            // The parameter type in the generated code is StreamPart/FilePart, but minimal APIs
            // need IFormFile metadata to properly handle multipart form data
            // Also disable anti-forgery since [FromForm] triggers it automatically in ASP.NET Core
            sbMethods.AppendLine().AppendIndented().Append(".DisableAntiforgery()");

            sbMethods
                .AppendLine()
                .AppendIndented()
                .Append(".Accepts(typeof(Microsoft.AspNetCore.Http.IFormFile), ")
                .Append(ToLiteral(refitMethod.AcceptsContentType!, true))
                .Append(')');
            return;
        }

        if (string.IsNullOrEmpty(refitMethod.AcceptsContentType))
        {
            return;
        }

        // For endpoints with body parameters, we need to specify the request type
        RefitParameter? bodyParameter = refitMethod.Parameters.FirstOrDefault(p =>
            p
                .ParameterSymbol.GetAttributes()
                .Any(a => string.Equals(
                    a.AttributeClass?.ToDisplayString(Constants.QualifiedNameOnlyFormat),
                    RefitAttributes.BodyAttribute,
                    StringComparison.Ordinal)));

        if (bodyParameter != null)
        {
            sbMethods
                .AppendLine()
                .AppendIndented()
                .Append(".Accepts(typeof(")
                .Append(bodyParameter.ParameterSymbol.Type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat))
                .Append("), ")
                .Append(ToLiteral(refitMethod.AcceptsContentType!, true))
                .Append(')');
        }
        else
        {
            // For endpoints without explicit body (like string body PATCH), use string type
            sbMethods
                .AppendLine()
                .AppendIndented()
                .Append(".Accepts(typeof(string), ")
                .Append(ToLiteral(refitMethod.AcceptsContentType!, true))
                .Append(')');
        }
    }

    /// <summary>Appends a WithTags call to the group builder when tags are present.</summary>
    private static void AppendGroupWithTags(StringBuilder sbConfigureEndpoints, HashSet<string?> tags)
    {
        if (tags.Count == 0)
        {
            return;
        }

        sbConfigureEndpoints.AppendLine().AppendIndented(".WithTags(");

        bool first = true;
        foreach (string? tag in tags)
        {
            if (!string.IsNullOrWhiteSpace(tag))
            {
                if (!first)
                {
                    sbConfigureEndpoints.Append(", ");
                }

                sbConfigureEndpoints.Append(ToLiteral(tag!, true));
                first = false;
            }
        }

        sbConfigureEndpoints.Append(')');
    }

    /// <summary>Appends produces-problem, tags, audiences, API version and localization conventions.</summary>
    private static void AppendConventions(StringBuilder sbMethods, RefitMethod refitMethod)
    {
        // producesProblem / produceValidationProblem
        AppendProduceProblems(sbMethods, refitMethod.ProducesProblem, "ProducesProblem");
        AppendProduceProblems(sbMethods, refitMethod.ProducesValidationProblem, "ProducesValidationProblem");

        // tags
        AppendGroupWithTags(sbMethods, refitMethod.Tags);

        // audiences
        foreach (string audience in refitMethod.ApiAudiences)
        {
            sbMethods
                .AppendLine()
                .AppendIndented(".HasApiAudience(Gachnang.Core.Api.ApiAudience.")
                .Append(audience)
                .Append(')');
        }

        // localization
        if (refitMethod.HasLocalization)
        {
            sbMethods.AppendLine().AppendIndented(".HasLocalization()");
        }
    }

    /// <summary>Appends a produces-problem method call chain for the given dictionary.</summary>
    private static void AppendProduceProblems(
        StringBuilder sbMethods,
        Dictionary<int, string?> producesProblem,
        string methodName)
    {
        if (producesProblem.Count > 0)
        {
            sbMethods.AppendLine();
        }

        foreach (KeyValuePair<int, string?> keyValuePair in producesProblem)
        {
            sbMethods.AppendIndented(".").Append(methodName).Append('(').Append(keyValuePair.Key);

            if (string.IsNullOrEmpty(keyValuePair.Value))
            {
                sbMethods.Append(')');
            }
            else
            {
                sbMethods.Append(", ").Append(ToLiteral(keyValuePair.Value!, true)).Append(')');
            }
        }
    }

    /// <summary>Appends the HasXmlComment metadata for a Refit method.</summary>
    private static void AppendXmlComment(
        StringBuilder sbMethods,
        XmlComment? xmlComment,
        RefitMethod refitMethod,
        ImmutableDictionary<string, XmlComment> xmlDocComments)
    {
        if (xmlComment is null)
        {
            return;
        }

        // the arguments of the XmlComment constructor live one level deeper than the call itself
        sbMethods.AppendLine().AppendIndentedLine(".HasXmlComment(new XmlComment(").IncreaseIndentation();

        sbMethods
            .AppendIndented()
            .Append(string.IsNullOrEmpty(xmlComment.Summary) ? "null" : ToLiteral(xmlComment.Summary!, true))
            .AppendLine(",")
            .AppendIndented()
            .Append(string.IsNullOrEmpty(xmlComment.Description) ? "null" : ToLiteral(xmlComment.Description!, true))
            .AppendLine(",")
            .AppendIndented()
            .Append(string.IsNullOrEmpty(xmlComment.Value) ? "null" : ToLiteral(xmlComment.Value!, true))
            .AppendLine(",")
            .AppendIndented()
            .Append(string.IsNullOrEmpty(xmlComment.Remarks) ? "null" : ToLiteral(xmlComment.Remarks!, true))
            .AppendLine(",")
            .AppendIndented()
            .Append(string.IsNullOrEmpty(xmlComment.Returns) ? "null" : ToLiteral(xmlComment.Returns!, true))
            .AppendLine(",")
            .AppendIndented()
            .Append(xmlComment.Deprecated.HasValue ? xmlComment.Deprecated.Value.ToString().ToLowerInvariant() : "null")
            .AppendLine(",");

        AppendXmlExamples(sbMethods, xmlComment.Examples);
        AppendXmlParameters(sbMethods, FlattenQueryParameters(xmlComment, refitMethod, xmlDocComments));
        AppendXmlResponses(sbMethods, xmlComment.Responses);

        sbMethods.DecreaseIndentation().Append(')');
    }

    /// <summary>
    ///     Replaces the parameter comment of a bound query object by the comments of its properties: such a parameter is
    ///     generated as [AsParameters], so the documented parameters are the properties and not the object itself.
    /// </summary>
    private static IReadOnlyList<XmlParameterComment> FlattenQueryParameters(
        XmlComment xmlComment,
        RefitMethod refitMethod,
        ImmutableDictionary<string, XmlComment> xmlDocComments)
    {
        if (xmlComment.Parameters.Count == 0)
        {
            return xmlComment.Parameters;
        }

        List<XmlParameterComment> parameters = new(xmlComment.Parameters.Count);
        foreach (XmlParameterComment parameter in xmlComment.Parameters)
        {
            IParameterSymbol? symbol
                = refitMethod.MethodSymbol.Parameters.FirstOrDefault(p => p.Name.Equals(
                    parameter.Name,
                    StringComparison.Ordinal));

            if (symbol is null || !IsBoundQueryObject(symbol))
            {
                parameters.Add(parameter);
                continue;
            }

            foreach (IPropertySymbol property in EndpointSchemaWriter.GetPublicProperties(symbol.Type))
            {
                // Only documented properties are listed; an undocumented one keeps the description the model metadata
                // produced for it instead of inheriting the description of the object it belongs to.
                string? description
                    = EndpointSchemaWriter.GetPropertyDescription(symbol.Type, property, xmlDocComments);
                if (!string.IsNullOrEmpty(description))
                {
                    parameters.Add(new(property.Name, description, null, null));
                }
            }
        }

        return parameters;
    }

    /// <summary>
    ///     Whether the parameter is a query object: a [Query] parameter of a non simple type, which is generated as
    ///     [AsParameters] and therefore documented by its properties.
    /// </summary>
    private static bool IsBoundQueryObject(IParameterSymbol symbol)
    {
        (bool _, bool query, string? _, string? _) = ReadBindingAttributes(new(symbol));
        return query && !IsSimpleQueryType(symbol.Type);
    }

    /// <summary>
    ///     Whether the parameter carries an object that appears as schema in the OpenAPI document: a body or a query
    ///     object.
    /// </summary>
    private static bool IsSchemaParameter(RefitParameter parameter)
    {
        (bool body, bool query, string? _, string? _) = ReadBindingAttributes(parameter);
        return body || (query && !IsSimpleQueryType(parameter.ParameterSymbol.Type));
    }

    /// <summary>Appends the examples array argument of an XmlComment literal.</summary>
    private static void AppendXmlExamples(StringBuilder sbMethods, IReadOnlyList<string?>? examples)
    {
        sbMethods.AppendIndented();
        if (examples is null)
        {
            sbMethods.AppendLine("null,");
        }
        else if (examples.Count == 0)
        {
            sbMethods.AppendLine("Array.Empty<string?>(),");
        }
        else
        {
            sbMethods.Append("new string[]{").IncreaseIndentation();

            bool first = true;
            foreach (string? example in examples)
            {
                if (!first)
                {
                    sbMethods.AppendLine(",");
                }

                first = false;

                sbMethods.AppendIndented();
                if (example is null)
                {
                    sbMethods.Append("null");
                    continue;
                }

                // ToLiteral(value, true) already wraps in quotes; do not add another pair.
                sbMethods.Append(ToLiteral(example, true));
            }

            sbMethods.AppendLine().DecreaseIndentation().AppendIndentedLine("},");
        }
    }

    /// <summary>Appends the parameters array argument of an XmlComment literal.</summary>
    private static void AppendXmlParameters(StringBuilder sbMethods, IReadOnlyList<XmlParameterComment> parameters)
    {
        if (parameters.Count == 0)
        {
            sbMethods.AppendIndentedLine("Array.Empty<XmlParameterComment>(),");
            return;
        }

        sbMethods.AppendIndentedLine("new XmlParameterComment[]{").IncreaseIndentation();

        bool first = true;
        foreach (XmlParameterComment parameter in parameters)
        {
            if (!first)
            {
                sbMethods.AppendLine(",");
            }

            first = false;

            sbMethods.AppendIndentedLine("new XmlParameterComment(").IncreaseIndentation();
            sbMethods.AppendIndented().Append(ToLiteral(parameter.Name, true)).AppendLine(",");
            sbMethods
                .AppendIndented()
                .Append(string.IsNullOrEmpty(parameter.Description) ? "null" : ToLiteral(parameter.Description!, true))
                .AppendLine(",");
            sbMethods
                .AppendIndented()
                .Append(string.IsNullOrEmpty(parameter.Example) ? "null" : ToLiteral(parameter.Example!, true))
                .AppendLine(",");
            sbMethods
                .AppendIndented()
                .Append(
                    parameter.Deprecated.HasValue ? parameter.Deprecated.Value.ToString().ToLowerInvariant() : "null")
                .Append(')')
                .DecreaseIndentation();
        }

        sbMethods.AppendLine().DecreaseIndentation().AppendIndentedLine("},");
    }

    /// <summary>Appends the responses array argument of an XmlComment literal.</summary>
    private static void AppendXmlResponses(StringBuilder sbMethods, IReadOnlyList<XmlResponseComment> responses)
    {
        if (responses.Count == 0)
        {
            sbMethods.AppendIndented().Append("Array.Empty<XmlResponseComment>())");
            return;
        }

        sbMethods.AppendIndentedLine("new XmlResponseComment[]{").IncreaseIndentation();

        bool first = true;
        foreach (XmlResponseComment response in responses)
        {
            if (!first)
            {
                sbMethods.AppendLine(",");
            }

            first = false;

            sbMethods.AppendIndentedLine("new XmlResponseComment(").IncreaseIndentation();
            sbMethods.AppendIndented().Append(ToLiteral(response.Code, true)).AppendLine(",");
            sbMethods
                .AppendIndented()
                .Append(string.IsNullOrEmpty(response.Description) ? "null" : ToLiteral(response.Description!, true))
                .AppendLine(",");
            sbMethods
                .AppendIndented()
                .Append(string.IsNullOrEmpty(response.Example) ? "null" : ToLiteral(response.Example!, true))
                .Append(')')
                .DecreaseIndentation();
        }

        sbMethods.AppendLine().DecreaseIndentation().AppendIndented("})");
    }

    /// <summary>Generates the configuration method body for a single Refit endpoint.</summary>
    [SuppressMessage(
        "MA0051",
        "MA0051",
        Justification
            = "Only 2 lines over the limit of 60; assembles the configuration method for one Refit endpoint (doc comment, header, proxy method, MapMethods, produces and accepts, conventions, xml comment, registration) in emission order.")]
    private static void GenerateCodeMethodConfigure(
        Endpoint endpoint,
        RefitMethod refitMethod,
        StringBuilder sbMethods,
        string parameters,
        StringBuilder sbConfigureEndpoints,
        ImmutableDictionary<string, XmlComment> xmlDocComments,
        CancellationToken cancellationToken)
    {
        sbMethods
            // xml comment
            .AppendIndentedLine("/// <summary>")
            .AppendIndented("/// Configures the endpoint for <see cref=\"")
            .Append(
                endpoint.EndpointClass!.ContainingNamespace.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat))
            .Append('.')
            .Append(endpoint.InterfaceName)
            .Append('.')
            .Append(refitMethod.MethodSymbol.ToDisplayString(Constants.QualifiedNameOnlyFormat))
            .AppendLine("\" />.")
            .AppendIndentedLine("/// </summary>")
            // header    
            .AppendIndented("private static IEndpointConventionBuilder ")
            .Append(ConfigMethodNamePrefix)
            .Append(refitMethod.MethodSymbol.Name)
            .AppendLine("(IEndpointRouteBuilder endpointRouteBuilder)")
            .AppendIndentedLine("{")
            .IncreaseIndentation();

        // local method
        GenerateCodeMethodProxy(endpoint, refitMethod, sbMethods, parameters, cancellationToken);

        sbMethods
            // map
            .AppendIndentedLine("return endpointRouteBuilder")
            .IncreaseIndentation()
            .AppendIndented(".MapMethods(\"")
            .Append(ToLiteral(refitMethod.HttpMethodPath ?? HttpMethod.Get.Method))
            .Append("\", new string[] { \"")
            .Append(ToLiteral(refitMethod.HttpMethod.Method))
            .Append("\" }, (Delegate)")
            .Append(refitMethod.MethodSymbol.Name)
            .AppendLine(")");

        // produce + accepts
        AppendProducesAndAccepts(sbMethods, refitMethod);

        AppendConventions(sbMethods, refitMethod);
        // xmlComment - resolve from AdditionalFiles docs when the inline source comment is absent (metadata symbols).
        XmlComment? xmlComment = refitMethod.XmlComment ??
            XmlCommentTransformer.GetFromLookup(refitMethod.MethodSymbol, xmlDocComments);
        AppendXmlComment(sbMethods, xmlComment, refitMethod, xmlDocComments);

        // return
        sbMethods.AppendLine(";").DecreaseIndentation().DecreaseIndentation().AppendIndentedLine("}");

        // call and add configuration to the list of configureEndpoints
        string interfaceQualified
            = endpoint.EndpointClass.ContainingNamespace.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
        sbConfigureEndpoints
            .AppendIndented("{nameof(")
            .Append(interfaceQualified)
            .Append('.')
            .Append(endpoint.InterfaceName!)
            .Append('.')
            .Append(refitMethod.MethodSymbol.Name)
            .Append("), ")
            .Append(ConfigMethodNamePrefix)
            .Append(refitMethod.MethodSymbol.Name)
            .AppendLine("(b)},");
    }

    /// <summary>Generates the method signature parameters for a Refit method including HttpContext and all method parameters.</summary>
    /// <param name="refitMethod">The Refit method to generate parameters for.</param>
    /// <returns>String representation of the method parameters.</returns>
    /// <param name="excludeMultipartFileParts">
    ///     When true (proxy delegates of multipart endpoints), file part parameters are
    ///     omitted from the signature because they are constructed inside the proxy body from HttpRequest.Form.Files.
    /// </param>
    private static string GenerateCodeMethodParameters(RefitMethod refitMethod, bool excludeMultipartFileParts = false)
    {
        // the parameters continue the signature, so they always sit at depth 3.
        StringBuilder sb = new();
        sb.IncreaseIndentation().IncreaseIndentation().IncreaseIndentation();

        sb.AppendLine("(").AppendIndented("global::Microsoft.AspNetCore.Http.HttpContext httpContext");

        foreach (RefitParameter parameter in refitMethod.Parameters)
        {
            if (excludeMultipartFileParts && IsMultipartFilePart(parameter))
            {
                continue;
            }

            sb.Append(',').AppendLine().AppendIndented();

            AppendMethodParameterAttribute(sb, refitMethod, parameter);

            sb
                .Append(parameter.ParameterSymbol.Type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat))
                .Append(' ')
                .Append(parameter.ParameterSymbol.Name);
        }

        sb.Append(')');

        return sb.ToString();
    }

    /// <summary>
    ///     Appends the appropriate ASP.NET Core binding attribute for a method parameter. Determines whether to use
    ///     FromRoute, FromQuery, FromHeader, FromBody, or FromForm based on parameter metadata.
    /// </summary>
    /// <param name="sbMethods">StringBuilder to append the attribute to.</param>
    /// <param name="refitMethod">The containing Refit method.</param>
    /// <param name="parameter">The parameter to generate attribute for.</param>
    [SuppressMessage(
        "MA0051",
        "MA0051",
        Justification
            = "Only 3 lines over the limit of 60; picks the binding attribute for one parameter (multipart form, header, route, body, query or AsParameters); the early-return chain mirrors the documented binding precedence.")]
    private static void AppendMethodParameterAttribute(
        StringBuilder sbMethods,
        RefitMethod refitMethod,
        RefitParameter parameter)
    {
        (bool body, bool query, string? header, string? aliasAs) = ReadBindingAttributes(parameter);

        if (refitMethod.IsMultipart)
        {
            if (IsMultipartFilePart(parameter))
            {
                // File parts are bound from HttpRequest.Form.Files inside the generated proxy body,
                // not via model binding, so no [FromForm] attribute is emitted.
                return;
            }

            // Non-file multipart fields (string, Guid, DateTime, ...) bind as form values via [FromForm].
            AppendNamedAttribute(sbMethods, AspNetCoreAttributes.FromFormAttribute, GetMultipartFieldName(parameter));
            return;
        }

        bool isAliasAs = !string.IsNullOrEmpty(aliasAs);

        // is header
        if (!string.IsNullOrEmpty(header))
        {
            AppendNamedAttribute(sbMethods, AspNetCoreAttributes.FromHeaderAttribute, header!);
            return;
        }

        // is Route when ParameterName or AliasAs equals RouteParameterName
        bool isRoute = refitMethod.HttpMethodPathParameters.Any(p =>
            isAliasAs
                ? p.Equals(aliasAs, StringComparison.OrdinalIgnoreCase)
                : p.Equals(parameter.ParameterSymbol.Name, StringComparison.OrdinalIgnoreCase));
        if (isRoute)
        {
            AppendNamedAttribute(
                sbMethods,
                AspNetCoreAttributes.FromRouteAttribute,
                isAliasAs ? aliasAs! : parameter.ParameterSymbol.Name);
            return;
        }

        // is body
        if (body)
        {
            AppendSimpleAttribute(sbMethods, AspNetCoreAttributes.FromBodyAttribute);
            return;
        }

        // is query or otherwise... 
        if (query || (!body && !isRoute))
        {
            string attributeName = IsSimpleQueryType(parameter.ParameterSymbol.Type)
                ? AspNetCoreAttributes.FromQueryAttribute
                : AspNetCoreAttributes.AsParametersAttribute;

            sbMethods.Append('[').Append(Constants.GlobalNamespace).Append(attributeName);

            if (isAliasAs)
            {
                sbMethods.Append("(Name = ").Append(ToLiteral(aliasAs!, true)).Append(')');
            }

            sbMethods.Append("] ");
        }
    }

    /// <summary>Reads the Refit binding attributes of a parameter into its body/query/header/alias flags.</summary>
    private static (bool Body, bool Query, string? Header, string? AliasAs) ReadBindingAttributes(
        RefitParameter parameter)
    {
        bool body = false;
        bool query = false;
        string? header = null;
        string? aliasAs = null;

        foreach (AttributeData attribute in parameter.ParameterSymbol.GetAttributes())
        {
            // AttributeClass can be null for error/obsolete bindings; skip instead of crashing the whole endpoint.
            string? attributeName = attribute.AttributeClass?.ToDisplayString(Constants.QualifiedNameOnlyFormat);
            if (attributeName is null)
            {
                continue;
            }

            switch (attributeName)
            {
                case RefitAttributes.AliasAsAttribute:
                    aliasAs = attribute.GetConstructorStringValue();
                    break;
                case RefitAttributes.BodyAttribute:
                    body = true;
                    break;
                case RefitAttributes.HeaderAttribute:
                    header = attribute.GetConstructorStringValue();
                    break;
                case RefitAttributes.QueryAttribute:
                    query = true;
                    break;
            }
        }

        return (body, query, header, aliasAs);
    }

    /// <summary>Appends a parameter attribute carrying a Name = "..." argument.</summary>
    private static void AppendNamedAttribute(StringBuilder sbMethods, string fullyQualifiedName, string name)
    {
        sbMethods
            .Append('[')
            .Append(Constants.GlobalNamespace)
            .Append(fullyQualifiedName)
            .Append("(Name = ")
            .Append(ToLiteral(name, true))
            .Append(")] ");
    }

    /// <summary>Appends a parameter attribute with no constructor arguments.</summary>
    private static void AppendSimpleAttribute(StringBuilder sbMethods, string fullyQualifiedName)
    {
        sbMethods.Append('[').Append(Constants.GlobalNamespace).Append(fullyQualifiedName).Append("] ");
    }

    /// <summary>
    ///     Determines if a type can be used as a simple query parameter (bound from query string). Checks for primitive
    ///     types, strings, DateTime, Guid, etc.
    /// </summary>
    /// <param name="typeSymbol">The type symbol to check.</param>
    /// <returns>True if the type is a simple query type.</returns>
    private static bool IsSimpleQueryType(ITypeSymbol typeSymbol)
    {
        if (typeSymbol is INamedTypeSymbol namedType &&
            namedType.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T &&
            namedType.TypeArguments.Length == 1)
        {
            typeSymbol = namedType.TypeArguments[0];
        }

        if (typeSymbol.TypeKind == TypeKind.Enum)
        {
            return true;
        }

        if (SimpleQuerySpecialTypes.Contains(typeSymbol.SpecialType))
        {
            return true;
        }

        string fullName = typeSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
        if (SimpleQueryFullTypes.Contains(fullName))
        {
            return true;
        }

        // Strongly typed ids (TypeConverter + static TryParse) bind as scalar query parameters, like Guid? does.
        if (typeSymbol
            .GetAttributes()
            .Any(static a => string.Equals(
                a.AttributeClass?.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
                "global::System.ComponentModel.TypeConverterAttribute",
                StringComparison.Ordinal)))
        {
            return true;
        }

        if (typeSymbol is IArrayTypeSymbol arrayType)
        {
            return IsSimpleQueryType(arrayType.ElementType);
        }

        // Generic single-element collections (List<T>, IEnumerable<T>, ...) bind from the query string as repeated keys.
        if (typeSymbol is INamedTypeSymbol genericCollection &&
            genericCollection.TypeArguments.Length == 1 &&
            IsSystemCollectionsGeneric(genericCollection))
        {
            return IsSimpleQueryType(genericCollection.TypeArguments[0]);
        }

        return false;
    }

    /// <summary>
    ///     Determines whether an INamedTypeSymbol is a generic collection type under the System.Collections namespace
    ///     (e.g. List&lt;T&gt;, IEnumerable&lt;T&gt;).
    /// </summary>
    private static bool IsSystemCollectionsGeneric(INamedTypeSymbol symbol)
    {
        return symbol.ContainingNamespace?.ToDisplayString() is { } ns &&
            (ns.StartsWith("System.Collections.Generic", StringComparison.Ordinal) ||
                ns.StartsWith("System.Collections.Concurrent", StringComparison.Ordinal));
    }

    /// <summary>
    ///     Determines whether a multipart parameter represents an uploaded file part (wrapper or raw stream/bytes), which
    ///     minimal APIs cannot model-bind directly. Such parameters are bound from <c>HttpContext.Request.Form.Files</c>
    ///     inside the generated proxy instead of via <c>[FromForm]</c>.
    /// </summary>
    private static bool IsMultipartFilePart(RefitParameter parameter)
    {
        ITypeSymbol type = parameter.ParameterSymbol.Type;

        // byte[] parts are an array type whose element is a byte.
        if (type is IArrayTypeSymbol arrayType && arrayType.ElementType.SpecialType == SpecialType.System_Byte)
        {
            return true;
        }

        // Match by simple type name only; this stays robust across compilation contexts where fully-qualified or
        // namespace display strings can render differently for framework types (e.g. System.IO.Stream).
        return type.Name is "StreamPart" or "ByteArrayPart" or "FileInfoPart" or "Stream" or "FileInfo";
    }

    /// <summary>
    ///     Resolves the multipart field name for a file part: the <c>[AliasAs]</c> value when present, otherwise the
    ///     parameter name. This matches how Refit names each multipart part on the wire.
    /// </summary>
    private static string GetMultipartFieldName(RefitParameter parameter)
    {
        (_, _, _, string? aliasAs) = ReadBindingAttributes(parameter);
        return !string.IsNullOrEmpty(aliasAs) ? aliasAs! : parameter.ParameterSymbol.Name;
    }

    /// <summary>Converts a string value to a C# literal representation.</summary>
    /// <param name="valueTextForCompiler">The string value to convert.</param>
    /// <param name="quote">Whether to wrap in quotes.</param>
    /// <returns>The literal representation of the string.</returns>
    private static string ToLiteral(string valueTextForCompiler, bool quote = false)
    {
        return SymbolDisplay.FormatLiteral(valueTextForCompiler, quote);
    }

    /// <summary>Derives the name of the generated static configuration class from the endpoint interface name.</summary>
    private static string GetConfigurationClassName(string interfaceName)
    {
        // e.g. IExampleServiceEndpoints -> ExampleServiceEndpointsConfiguration
        string withoutPrefix = interfaceName.StartsWith("I", StringComparison.Ordinal)
            ? interfaceName.Substring(1)
            : interfaceName;
        return $"{withoutPrefix}Configuration";
    }
}
