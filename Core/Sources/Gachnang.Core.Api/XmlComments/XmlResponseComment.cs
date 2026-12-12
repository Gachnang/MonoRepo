using System.Diagnostics.CodeAnalysis;

namespace Gachnang.Core.XmlComments;

/// <summary>Structured representation of a &lt;response&gt; element from an XML documentation comment.</summary>
[SuppressMessage(
    "ReSharper",
    "UnusedAutoPropertyAccessor.Global",
    Justification
        = "Public comment-model type: generated endpoint code constructs it through XmlComment.Responses (new XmlResponseComment(...)) with the parsed response documentation; the properties keep the response shape of the public metadata model.")]
public class XmlResponseComment
{
    /// <summary>Initializes a new instance of the <see cref="XmlResponseComment" /> class.</summary>
    /// <param name="code">The HTTP status code.</param>
    /// <param name="description">The response description.</param>
    /// <param name="example">An optional per-response example.</param>
    public XmlResponseComment(string code, string? description, string? example)
    {
        Code = code;
        Description = description;
        Example = example;
    }

    /// <summary>The HTTP status code.</summary>
    public string Code { get; set; }

    /// <summary>The response description.</summary>
    public string? Description { get; set; }

    /// <summary>An optional per-response example.</summary>
    public string? Example { get; set; }
}
