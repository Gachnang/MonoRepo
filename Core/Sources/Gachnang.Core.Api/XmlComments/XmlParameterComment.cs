using System.Diagnostics.CodeAnalysis;

namespace Gachnang.Core.XmlComments;

/// <summary>Structured representation of a &lt;param&gt; element from an XML documentation comment.</summary>
[SuppressMessage(
    "ReSharper",
    "UnusedAutoPropertyAccessor.Global",
    Justification
        = "Public comment-model type: generated endpoint code constructs it through XmlComment.Parameters (new XmlParameterComment(...)) with the parsed parameter documentation; XmlCommentTransformer consumes Name and Description, Example and Deprecated keep the parameter shape of the public metadata model.")]
public class XmlParameterComment
{
    /// <summary>Initializes a new instance of the <see cref="XmlParameterComment" /> class.</summary>
    /// <param name="name">The parameter name.</param>
    /// <param name="description">The parameter description.</param>
    /// <param name="example">An optional per-parameter example.</param>
    /// <param name="deprecated"><see langword="true" /> when the parameter is deprecated; otherwise <see langword="false" />.</param>
    public XmlParameterComment(string name, string? description = null, string? example = null, bool? deprecated = null)
    {
        Name = name;
        Description = description;
        Example = example;
        Deprecated = deprecated;
    }

    /// <summary>The parameter name.</summary>
    public string Name { get; set; }

    /// <summary>The parameter description.</summary>
    public string? Description { get; set; }

    /// <summary>An optional per-parameter example.</summary>
    public string? Example { get; set; }

    /// <summary>Whether the parameter is deprecated.</summary>
    public bool? Deprecated { get; set; }
}
