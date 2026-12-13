using System.Text.Json;
using Gachnang.Core.Extensions;
using Gachnang.Core.Pagination;
using Gachnang.Core.Problems;
using Gachnang.Core.Types;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Refit;

namespace Gachnang.Core.Api.EndpointGeneration.TestData.Input;

/// <summary>Test endpoint implementation used to exercise generated Refit endpoints.</summary>
[EndpointForRefit<IExampleService>]
public sealed class ExampleServiceEndpoints : IExampleServiceEndpoints
{
    private readonly JsonSerializerOptions _jsonOptions;

    /// <summary>Creates the test endpoint with the given JSON options.</summary>
    public ExampleServiceEndpoints(JsonSerializerOptions jsonOptions)
    {
        _jsonOptions = jsonOptions;
    }

    /// <summary>Handles the GetExamplesAsync endpoint request.</summary>
    public async Task<IResult> GetExamplesAsync(HttpContext httpContext, ExampleRequest request)
    {
        Result<PagedResult<ExampleDto>, Problem> result = await httpContext
            .RequestServices.GetRequiredService<IExampleService>()
            .GetExamplesAsync(request, httpContext.RequestAborted);
        return result.ToOkResult(_jsonOptions);
    }

    /// <summary>Handles the GetExampleAsync endpoint request.</summary>
    public async Task<IResult> GetExampleAsync(HttpContext httpContext, int id)
    {
        Result<ExampleDto, Problem> result = await httpContext
            .RequestServices.GetRequiredService<IExampleService>()
            .GetExampleAsync(id, httpContext.RequestAborted);
        return result.ToOkResult(_jsonOptions);
    }

    /// <summary>Handles the AddExampleAsync endpoint request.</summary>
    public async Task<IResult> AddExampleAsync(HttpContext httpContext, ExampleDto exampleDto)
    {
        Result<ExampleDto, Problem> result = await httpContext
            .RequestServices.GetRequiredService<IExampleService>()
            .AddExampleAsync(exampleDto, httpContext.RequestAborted);
        return result.ToCreatedResult(_jsonOptions);
    }

    /// <summary>Handles the UpdateExampleAsync endpoint request.</summary>
    public async Task<IResult> UpdateExampleAsync(HttpContext httpContext, int id, ExampleDto exampleDto)
    {
        Result<ExampleDto, Problem> result = await httpContext
            .RequestServices.GetRequiredService<IExampleService>()
            .UpdateExampleAsync(id, exampleDto, httpContext.RequestAborted);
        return result.ToOkResult(_jsonOptions);
    }

    /// <summary>Handles the DeleteExampleAsync endpoint request.</summary>
    public async Task<IResult> DeleteExampleAsync(HttpContext httpContext, int id)
    {
        Result<ExampleDto, Problem> result = await httpContext
            .RequestServices.GetRequiredService<IExampleService>()
            .DeleteExampleAsync(id, httpContext.RequestAborted);
        return result.ToOkResult(_jsonOptions);
    }

    /// <summary>Handles the UploadFileAsync endpoint request.</summary>
    public async Task<IResult> UploadFileAsync(HttpContext httpContext, StreamPart file)
    {
        ExampleDto result = await httpContext
            .RequestServices.GetRequiredService<IExampleService>()
            .UploadFileAsync(file, httpContext.RequestAborted);
        return Results.Created((string?)null, result);
    }

    /// <summary>Handles the UploadByteArrayPartAsync endpoint request.</summary>
    public async Task<IResult> UploadByteArrayPartAsync(HttpContext httpContext, ByteArrayPart file)
    {
        ExampleDto result = await httpContext
            .RequestServices.GetRequiredService<IExampleService>()
            .UploadByteArrayPartAsync(file, httpContext.RequestAborted);
        return Results.Created((string?)null, result);
    }

    /// <summary>Handles the UploadFileInfoPartAsync endpoint request.</summary>
    public async Task<IResult> UploadFileInfoPartAsync(HttpContext httpContext, FileInfoPart file)
    {
        ExampleDto result = await httpContext
            .RequestServices.GetRequiredService<IExampleService>()
            .UploadFileInfoPartAsync(file, httpContext.RequestAborted);
        return Results.Created((string?)null, result);
    }

    /// <summary>Handles the UploadRawStreamAsync endpoint request.</summary>
    public async Task<IResult> UploadRawStreamAsync(HttpContext httpContext, Stream file)
    {
        ExampleDto result = await httpContext
            .RequestServices.GetRequiredService<IExampleService>()
            .UploadRawStreamAsync(file, httpContext.RequestAborted);
        return Results.Created((string?)null, result);
    }

    /// <summary>Handles the UploadBytesAsync endpoint request.</summary>
    public async Task<IResult> UploadBytesAsync(HttpContext httpContext, byte[] file)
    {
        ExampleDto result = await httpContext
            .RequestServices.GetRequiredService<IExampleService>()
            .UploadBytesAsync(file, httpContext.RequestAborted);
        return Results.Created((string?)null, result);
    }

    /// <summary>Handles the UploadRawFileInfoAsync endpoint request.</summary>
    public async Task<IResult> UploadRawFileInfoAsync(HttpContext httpContext, FileInfo file)
    {
        ExampleDto result = await httpContext
            .RequestServices.GetRequiredService<IExampleService>()
            .UploadRawFileInfoAsync(file, httpContext.RequestAborted);
        return Results.Created((string?)null, result);
    }

    /// <summary>Handles the GetReportAsync endpoint request.</summary>
    public async Task<IResult> GetReportAsync(HttpContext httpContext, int id)
    {
        string result = await httpContext
            .RequestServices.GetRequiredService<IExampleService>()
            .GetReportAsync(id, httpContext.RequestAborted);
        return Results.Ok(result);
    }

    /// <summary>Handles the PatchExampleNameAsync endpoint request.</summary>
    public async Task<IResult> PatchExampleNameAsync(HttpContext httpContext, int id, ExampleNameUpdate patch)
    {
        Result<ExampleDto, Problem> result = await httpContext
            .RequestServices.GetRequiredService<IExampleService>()
            .PatchExampleNameAsync(id, patch, httpContext.RequestAborted);
        return result.ToOkResult(_jsonOptions);
    }

    /// <summary>Handles the GetAliasedAsync endpoint request.</summary>
    public async Task<IResult> GetAliasedAsync(HttpContext httpContext, int keyValue)
    {
        string result = await httpContext
            .RequestServices.GetRequiredService<IExampleService>()
            .GetAliasedAsync(keyValue, httpContext.RequestAborted);
        return Results.Ok(result);
    }

    /// <summary>Handles the GetWithCustomHeaderAsync endpoint request.</summary>
    public async Task<IResult> GetWithCustomHeaderAsync(HttpContext httpContext, string traceId)
    {
        string result = await httpContext
            .RequestServices.GetRequiredService<IExampleService>()
            .GetWithCustomHeaderAsync(traceId, httpContext.RequestAborted);
        return Results.Ok(result);
    }
}
