namespace Gachnang.Core.Api.EndpointGeneration.Attributes;

/// <summary>Defines the attributes used by Refit.</summary>
internal static class RefitAttributes
{
    private const string RefitNameSpace = "Refit";

    // MethodParameter and RouteParameterName same name or [AliasAs("RouteParameterName")] on parameter
    // should correspond to a Microsoft.AspNetCore.Http.Metadata.IFromRouteMetadata
    internal const string AliasAsAttribute = $"{RefitNameSpace}.{nameof(AliasAsAttribute)}";

    // Not RouteParameter (including [AliasAs("NotRouteParameterName")]) and no other attribute or [Query] on parameter
    // should correspond to a Microsoft.AspNetCore.Http.Metadata.IFromQueryMetadata

    // ParameterTyp is object (not int/string/etc) and [Query], 
    // should correspond to a Microsoft.AspNetCore.Http.AsParameters
    internal const string QueryAttribute = $"{RefitNameSpace}.{nameof(QueryAttribute)}";

    // Has [Body] on MethodParameter
    // should correspond to a Microsoft.AspNetCore.Http.Metadata.IFromBodyMetadata
    internal const string BodyAttribute = $"{RefitNameSpace}.{nameof(BodyAttribute)}";

    // Has [Header(HeaderName)] on MethodParameter
    // should correspond to a Microsoft.AspNetCore.Http.Metadata.IFromHeaderMetadata
    internal const string HeaderAttribute = $"{RefitNameSpace}.{nameof(HeaderAttribute)}";

    // Has [Multipart] on Method, [AliasAs()] means on the multipart.
    // should correspond to a Microsoft.AspNetCore.Http.Metadata.?
    // only byte array, Stream, FileInfo and ByteArrayPart, StreamPart and FileInfoPart are supported
    internal const string MultipartAttribute = $"{RefitNameSpace}.{nameof(MultipartAttribute)}";

    internal static class HttpMethodAttributes
    {
        internal const string GetAttribute = $"{RefitNameSpace}.{nameof(GetAttribute)}";
        internal const string PostAttribute = $"{RefitNameSpace}.{nameof(PostAttribute)}";
        internal const string PutAttribute = $"{RefitNameSpace}.{nameof(PutAttribute)}";
        internal const string DeleteAttribute = $"{RefitNameSpace}.{nameof(DeleteAttribute)}";
        internal const string PatchAttribute = $"{RefitNameSpace}.{nameof(PatchAttribute)}";
        internal const string OptionsAttribute = $"{RefitNameSpace}.{nameof(OptionsAttribute)}";
        internal const string HeadAttribute = $"{RefitNameSpace}.{nameof(HeadAttribute)}";
    }
}
