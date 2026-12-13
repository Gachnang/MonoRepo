namespace Gachnang.Core.Api.EndpointGeneration.XmlComments;

// https://github.com/dotnet/dotnet/blob/main/src/aspnetcore/src/OpenApi/gen/XmlComments/XmlComment.cs
/// <summary>Structured representation of an XML documentation comment for a generated endpoint.</summary>
public sealed class XmlComment
{
    /// <summary>Creates a structured XML comment from the given sections.</summary>
    public XmlComment(
        string? summary,
        string? description,
        string? value,
        string? remarks,
        string? returns,
        bool? deprecated,
        IReadOnlyList<string?>? examples,
        IReadOnlyList<XmlParameterComment> parameters,
        IReadOnlyList<XmlResponseComment> responses)
    {
        Summary = summary;
        Description = description;
        Value = value;
        Remarks = remarks;
        Returns = returns;
        Deprecated = deprecated;
        Examples = examples;
        Parameters = parameters;
        Responses = responses;
    }

    /// <summary>The summary text.</summary>
    public string? Summary { get; }

    /// <summary>The description text.</summary>
    public string? Description { get; }

    /// <summary>The value text.</summary>
    public string? Value { get; }

    /// <summary>The remarks text.</summary>
    public string? Remarks { get; }

    /// <summary>The returns text.</summary>
    public string? Returns { get; }

    /// <summary>Whether the member is deprecated.</summary>
    public bool? Deprecated { get; }

    /// <summary>The example texts.</summary>
    public IReadOnlyList<string?>? Examples { get; }

    /// <summary>The parameter comments.</summary>
    public IReadOnlyList<XmlParameterComment> Parameters { get; }

    /// <summary>The response comments.</summary>
    public IReadOnlyList<XmlResponseComment> Responses { get; }
}
