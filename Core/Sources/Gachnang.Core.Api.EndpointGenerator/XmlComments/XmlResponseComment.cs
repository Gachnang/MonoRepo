namespace Gachnang.Core.Api.EndpointGeneration.XmlComments;

/// <summary>Structured representation of a &lt;response&gt; element from an XML documentation comment.</summary>
public sealed class XmlResponseComment
{
    /// <summary>Creates a structured response comment.</summary>
    public XmlResponseComment(string code, string? description, string? example)
    {
        Code = code;
        Description = description;
        Example = example;
    }

    /// <summary>The HTTP status code.</summary>
    public string Code { get; }

    /// <summary>The response description.</summary>
    public string? Description { get; }

    /// <summary>An optional per-response example.</summary>
    public string? Example { get; }
}
