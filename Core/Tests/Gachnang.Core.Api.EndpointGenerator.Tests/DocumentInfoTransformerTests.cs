using System.Reflection;
using Microsoft.Extensions.Options;

namespace Gachnang.Core.Api.EndpointGeneration;

/// <summary>
///     Guards the document info transformer: configured title and description land in every document's info,
///     unset values leave the document untouched. Reached by reflection because the transformer is internal.
/// </summary>
public sealed class DocumentInfoTransformerTests
{
    /// <summary>A configured title and description overwrite the document's info.</summary>
    [Fact]
    public async Task Configured_title_and_description_are_written_into_the_document()
    {
        (string? Title, string? Description) info = await TransformAsync(
            new OpenApiOption.OpenApiDocumentOptions { Title = "Shortener API", Description = "Short links" });

        Assert.Equal("Shortener API", info.Title);
        Assert.Equal("Short links", info.Description);
    }

    /// <summary>Unset values leave the info the document arrived with untouched.</summary>
    [Fact]
    public async Task Unset_title_and_description_leave_the_document_untouched()
    {
        (string? Title, string? Description) info = await TransformAsync(new OpenApiOption.OpenApiDocumentOptions());

        Assert.Equal("Arrived Title", info.Title);
        Assert.Equal("Arrived Description", info.Description);
    }

    /// <summary>An empty value counts as unset and cannot blank the document's title.</summary>
    [Fact]
    public async Task Empty_title_and_description_leave_the_document_untouched()
    {
        (string? Title, string? Description) info = await TransformAsync(
            new OpenApiOption.OpenApiDocumentOptions { Title = string.Empty, Description = string.Empty });

        Assert.Equal("Arrived Title", info.Title);
        Assert.Equal("Arrived Description", info.Description);
    }

    private static async Task<(string? Title, string? Description)> TransformAsync(
        OpenApiOption.OpenApiDocumentOptions documentOptions)
    {
        Type transformerType = typeof(CorsOption).Assembly.GetType(
            "Gachnang.Core.OpenApiTransformers.DocumentInfoTransformer",
            true);
        object transformer =
            transformerType.GetConstructor([typeof(IOptions<OpenApiOption>)])!.Invoke(
                [Options.Create(new OpenApiOption { Document = documentOptions })]);

        MethodInfo transform = transformerType.GetMethod("TransformAsync")!;
        Type documentType = transform.GetParameters()[0].ParameterType;
        object document = Activator.CreateInstance(documentType)!;
        PropertyInfo infoProperty = documentType.GetProperty("Info")!;
        object info = Activator.CreateInstance(infoProperty.PropertyType)!;
        Set(info, "Title", "Arrived Title");
        Set(info, "Description", "Arrived Description");
        infoProperty.SetValue(document, info);

        await (Task)transform.Invoke(transformer, [document, null!, CancellationToken.None])!;

        return (Get<string?>(info, "Title"), Get<string?>(info, "Description"));

        static void Set(object target, string name, object value) =>
            target.GetType().GetProperty(name)!.SetValue(target, value);

        static T Get<T>(object target, string name) => (T)target.GetType().GetProperty(name)!.GetValue(target)!;
    }
}