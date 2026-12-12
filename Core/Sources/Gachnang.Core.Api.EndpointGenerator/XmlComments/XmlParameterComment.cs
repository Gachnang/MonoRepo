namespace Gachnang.Core.Api.EndpointGeneration.XmlComments;

/// <summary>Structured representation of a &lt;param&gt; element from an XML documentation comment.</summary>
public sealed class XmlParameterComment
{
    /// <summary>Creates a structured parameter comment.</summary>
    public XmlParameterComment(string name, string? description, string? example, bool? deprecated)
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
