using Gachnang.Core.Pagination;
using Gachnang.Core.Problems;
using Gachnang.Core.Types;
using Refit;

namespace Gachnang.Core.Api.EndpointGeneration.TestData.Input;

/// <summary>Defines the contract for interacting with example resources.</summary>
[WithTags("Example")]
public interface IExampleService
{
    /// <summary>Retrieves a list of <see cref="ExampleDto" />s.</summary>
    /// <param name="request">The request to get the paginated list of the <see cref="ExampleDto" />s.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    [Get(ApiConsts.ApiBaseRoute + "/example/examples")]
    [HasLocalization]
    [MapApiAudience(ApiAudience.Public)]
    [MapApiAudience(ApiAudience.Private)]
    [ProducesResponse<IReadOnlyList<ExampleDto>>]
    Task<Result<PagedResult<ExampleDto>, Problem>> GetExamplesAsync(
        [Query] ExampleRequest? request = null,
        CancellationToken cancellationToken = default);

    /// <summary>Retrieves a <see cref="ExampleDto" /> by its <see cref="ExampleDto.Id" />.</summary>
    /// <param name="id">The <see cref="ExampleDto.Id" /> of the <see cref="ExampleDto" /> to retrieve.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    [Get(ApiConsts.ApiBaseRoute + "/example/examples/{id}")]
    [HasLocalization]
    [MapApiAudience(ApiAudience.Public)]
    [MapApiAudience(ApiAudience.Private)]
    [ProducesResponse<ExampleDto>]
    [ProducesProblem(404)]
    Task<Result<ExampleDto, Problem>> GetExampleAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>Adds a <see cref="ExampleDto" />.</summary>
    /// <param name="exampleDto">The <see cref="ExampleDto" /> to add.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    [Post(ApiConsts.ApiBaseRoute + "/example/examples")]
    [MapApiAudience(ApiAudience.Private)]
    [ProducesResponse<ExampleDto>(201)]
    [ProducesValidationProblem]
    Task<Result<ExampleDto, Problem>> AddExampleAsync(
        [Body] ExampleDto exampleDto,
        CancellationToken cancellationToken = default);

    /// <summary>Updates a <see cref="ExampleDto" /> by its <see cref="ExampleDto.Id" />.</summary>
    /// <param name="id">The <see cref="ExampleDto.Id" /> of the <see cref="ExampleDto" /> to update.</param>
    /// <param name="exampleDto">The <see cref="ExampleDto" /> to update.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    [Put(ApiConsts.ApiBaseRoute + "/example/examples/{id}")]
    [ProducesResponse<ExampleDto>]
    [ProducesProblem(404)]
    [ProducesValidationProblem]
    Task<Result<ExampleDto, Problem>> UpdateExampleAsync(
        int id,
        [Body] ExampleDto exampleDto,
        CancellationToken cancellationToken = default);

    /// <summary>Deletes a <see cref="ExampleDto" /> by its <see cref="ExampleDto.Id" />.</summary>
    /// <param name="id">The <see cref="ExampleDto.Id" /> of the <see cref="ExampleDto" /> to delete.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    [Delete(ApiConsts.ApiBaseRoute + "/example/examples/{id}")]
    [ProducesResponse<ExampleDto>]
    [ProducesProblem(404)]
    Task<Result<ExampleDto, Problem>> DeleteExampleAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>Uploads a file as multipart form data.</summary>
    /// <param name="file">The file to upload.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    [Multipart]
    [Post(ApiConsts.ApiBaseRoute + "/example/examples/upload")]
    [ProducesResponse<ExampleDto>(201)]
    Task<ExampleDto> UploadFileAsync(StreamPart file, CancellationToken cancellationToken = default);

    /// <summary>Uploads a byte array part as multipart form data.</summary>
    /// <param name="file">The ByteArrayPart to upload.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    [Multipart]
    [Post(ApiConsts.ApiBaseRoute + "/example/examples/upload-bytearraypart")]
    [ProducesResponse<ExampleDto>(201)]
    Task<ExampleDto> UploadByteArrayPartAsync(ByteArrayPart file, CancellationToken cancellationToken = default);

    /// <summary>Uploads a FileInfo part as multipart form data.</summary>
    /// <param name="file">The FileInfoPart to upload.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    [Multipart]
    [Post(ApiConsts.ApiBaseRoute + "/example/examples/upload-fileinfopart")]
    [ProducesResponse<ExampleDto>(201)]
    Task<ExampleDto> UploadFileInfoPartAsync(FileInfoPart file, CancellationToken cancellationToken = default);

    /// <summary>Uploads a raw stream as multipart form data.</summary>
    /// <param name="file">The Stream to upload.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    [Multipart]
    [Post(ApiConsts.ApiBaseRoute + "/example/examples/upload-stream")]
    [ProducesResponse<ExampleDto>(201)]
    Task<ExampleDto> UploadRawStreamAsync(Stream file, CancellationToken cancellationToken = default);

    /// <summary>Uploads a raw byte array as multipart form data.</summary>
    /// <param name="file">The byte[] to upload.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    [Multipart]
    [Post(ApiConsts.ApiBaseRoute + "/example/examples/upload-bytes")]
    [ProducesResponse<ExampleDto>(201)]
    Task<ExampleDto> UploadBytesAsync(byte[] file, CancellationToken cancellationToken = default);

    /// <summary>Uploads a raw FileInfo as multipart form data.</summary>
    /// <param name="file">The FileInfo to upload.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    [Multipart]
    [Post(ApiConsts.ApiBaseRoute + "/example/examples/upload-fileinfo")]
    [ProducesResponse<ExampleDto>(201)]
    Task<ExampleDto> UploadRawFileInfoAsync(FileInfo file, CancellationToken cancellationToken = default);

    /// <summary>
    ///     Partially updates the <see cref="ExampleDto.Name" /> of a <see cref="ExampleDto" /> by its
    ///     <see cref="ExampleDto.Id" /> using PATCH.
    /// </summary>
    /// <param name="id">The <see cref="ExampleDto.Id" /> of the <see cref="ExampleDto" /> to patch.</param>
    /// <param name="patch">The partial update containing a new <see cref="ExampleDto.Name" />.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    [Patch(ApiConsts.ApiBaseRoute + "/example/examples/{id}")]
    [ProducesResponse<ExampleDto>]
    [ProducesProblem(404)]
    Task<Result<ExampleDto, Problem>> PatchExampleNameAsync(
        int id,
        [Body] ExampleNameUpdate patch,
        CancellationToken cancellationToken = default);

    /// <summary>Retrieves a value by an aliased route parameter.</summary>
    /// <param name="keyValue">The key whose alias is used in the route template.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    [Get(ApiConsts.ApiBaseRoute + "/example/aliased/{key}")]
    Task<string> GetAliasedAsync([AliasAs("key")] int keyValue, CancellationToken cancellationToken = default);

    /// <summary>Retrieves a value while sending static headers and a dynamic header parameter.</summary>
    /// <param name="traceId">The trace id sent as a request header.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    [Get(ApiConsts.ApiBaseRoute + "/example/examples/with-header")]
    [Headers("X-Api-Version: 1", "Accept: application/json")]
    Task<string> GetWithCustomHeaderAsync(
        [Header("X-Trace-Id")] string traceId,
        CancellationToken cancellationToken = default);

    /// <summary>Gets a detailed report for an example.</summary>
    /// <description>Generates a multi-line report from live data.</description>
    /// <remarks>
    ///     The report is generated from live data.
    ///     <para>It includes historical context.</para>
    ///     <seealso cref="ExampleDto.Id" />
    ///     <code>
    /// var r = await client.GetReportAsync(1);
    /// Console.WriteLine(r);
    /// </code>
    /// </remarks>
    /// <returns>A formatted report string.</returns>
    /// <value>The underlying data value.</value>
    /// <example>Basic usage returns a one-line summary.</example>
    /// <example>A second example shows error handling.</example>
    /// <deprecated>true</deprecated>
    /// <param name="id">The identifier to build the report for, see <see cref="ExampleDto.Id" /> and <paramref name="id" />.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <response code="200" example="Report text">A successful response containing the report.</response>
    [Get(ApiConsts.ApiBaseRoute + "/example/examples/report/{id}")]
    Task<string> GetReportAsync(int id, CancellationToken cancellationToken = default);
}
