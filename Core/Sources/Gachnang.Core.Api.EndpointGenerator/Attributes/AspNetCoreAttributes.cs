namespace Gachnang.Core.Api.EndpointGeneration.Attributes;

/// <summary>Fully qualified names of the ASP.NET Core attributes mapped onto generated endpoints.</summary>
internal static class AspNetCoreAttributes
{
    /// <summary>The fully qualified name of the FromRoute attribute.</summary>
    public const string FromRouteAttribute = "Microsoft.AspNetCore.Mvc.FromRouteAttribute";

    /// <summary>The fully qualified name of the FromQuery attribute.</summary>
    public const string FromQueryAttribute = "Microsoft.AspNetCore.Mvc.FromQueryAttribute";

    /// <summary>The fully qualified name of the FromBody attribute.</summary>
    public const string FromBodyAttribute = "Microsoft.AspNetCore.Mvc.FromBodyAttribute";

    /// <summary>The fully qualified name of the FromForm attribute.</summary>
    public const string FromFormAttribute = "Microsoft.AspNetCore.Mvc.FromFormAttribute";

    /// <summary>The fully qualified name of the FromHeader attribute.</summary>
    public const string FromHeaderAttribute = "Microsoft.AspNetCore.Mvc.FromHeaderAttribute";

    /// <summary>The fully qualified name of the AsParameters attribute.</summary>
    public const string AsParametersAttribute = "Microsoft.AspNetCore.Http.AsParameters";
}
