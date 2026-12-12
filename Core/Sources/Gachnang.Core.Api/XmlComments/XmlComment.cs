using System.Diagnostics.CodeAnalysis;

namespace Gachnang.Core.XmlComments;

// https://github.com/dotnet/dotnet/blob/main/src/aspnetcore/src/OpenApi/gen/XmlComments/XmlComment.cs
/// <summary>Structured representation of an XML documentation comment applied to a generated endpoint.</summary>
[SuppressMessage(
    "ReSharper",
    "UnusedAutoPropertyAccessor.Global",
    Justification
        = "Public comment-model type: generated endpoint code constructs it through HasXmlComment(new XmlComment(...)) with every parsed documentation field; XmlCommentTransformer consumes Summary, Description, Remarks and Parameters, the remaining properties keep the full comment shape of the public metadata model.")]
public class XmlComment
{
    /// <summary>Initializes a new instance of the <see cref="XmlComment" /> class.</summary>
    /// <param name="summary">The summary text.</param>
    /// <param name="description">The description text.</param>
    /// <param name="value">The value text.</param>
    /// <param name="remarks">The remarks text.</param>
    /// <param name="returns">The returns text.</param>
    /// <param name="deprecated"><see langword="true" /> when the member is deprecated; otherwise <see langword="false" />.</param>
    /// <param name="examples">The example texts.</param>
    /// <param name="parameters">The parameter comments.</param>
    /// <param name="responses">The response comments.</param>
    public XmlComment(
        string? summary = null,
        string? description = null,
        string? value = null,
        string? remarks = null,
        string? returns = null,
        bool? deprecated = null,
        IReadOnlyList<string?>? examples = null,
        IReadOnlyList<XmlParameterComment>? parameters = null,
        IReadOnlyList<XmlResponseComment>? responses = null)
    {
        Summary = summary;
        Description = description;
        Value = value;
        Remarks = remarks;
        Returns = returns;
        Deprecated = deprecated;
        Examples = examples;
        Parameters = parameters ?? new List<XmlParameterComment>();
        Responses = responses ?? new List<XmlResponseComment>();
    }

    /// <summary>The summary text.</summary>
    public string? Summary { get; set; }

    /// <summary>The description text.</summary>
    public string? Description { get; set; }

    /// <summary>The value text.</summary>
    public string? Value { get; set; }

    /// <summary>The remarks text.</summary>
    public string? Remarks { get; set; }

    /// <summary>The returns text.</summary>
    public string? Returns { get; set; }

    /// <summary>Whether the member is deprecated.</summary>
    public bool? Deprecated { get; set; }

    /// <summary>The example texts.</summary>
    public IReadOnlyList<string?>? Examples { get; set; }

    /// <summary>The parameter comments.</summary>
    public IReadOnlyList<XmlParameterComment> Parameters { get; set; }

    /// <summary>The response comments.</summary>
    public IReadOnlyList<XmlResponseComment> Responses { get; set; }
}
