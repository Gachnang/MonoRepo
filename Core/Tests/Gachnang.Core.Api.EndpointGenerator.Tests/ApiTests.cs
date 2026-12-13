using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;
using Gachnang.Core.Api.EndpointGeneration.TestData.Input;
using Gachnang.Core.Pagination;
using Gachnang.Core.Problems;
using Gachnang.Core.Types;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Refit;
using TestJsonSerializerContext = Gachnang.Core.Api.EndpointGeneration.TestData.Input.TestJsonSerializerContext;

namespace Gachnang.Core.Api.EndpointGeneration;

/// <summary>End-to-end tests that exercise the generated Refit endpoints through a real HTTP server.</summary>
public sealed class ApiTests : IClassFixture<ApiTests.Server>, IDisposable
{
    private readonly IExampleService _client;

    /// <summary>Builds a fresh client host per test instance against the shared server.</summary>
    public ApiTests(Server server)
    {
        Host = BuildClientHost(server);
        _client = Host.Services.GetRequiredService<IExampleService>();
    }

    /// <summary>The client host used to resolve the generated Refit service.</summary>
    public IHost Host { get; }

    /// <summary>Releases the host resources.</summary>
    public void Dispose()
    {
        Host.Dispose();
    }

#region DELETE /examples/{id} Tests

    /// <summary>DeleteExampleAsync_WithValidId_ReturnsOkStatusCode</summary>
    [Fact]
    public async Task DeleteExampleAsync_WithValidId_ReturnsOkStatusCode()
    {
        // Arrange - First add a new example to delete
        Result<ExampleDto, Problem> created = await _client.AddExampleAsync(new() { Name = "To Be Deleted" });

        // Act
        Result<ExampleDto, Problem> result = await _client.DeleteExampleAsync(created.Value!.Id);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal("To Be Deleted", result.Value.Name);
    }

#endregion

#region PATCH /examples/{id} Tests

    /// <summary>PatchExampleNameAsync_WithValidId_ReturnsUpdatedName</summary>
    [Fact]
    public async Task PatchExampleNameAsync_WithValidId_ReturnsUpdatedName()
    {
        // Arrange - create a fresh example to patch
        Result<ExampleDto, Problem> created = await _client.AddExampleAsync(new() { Name = "Before" });

        // Act
        Result<ExampleDto, Problem> result = await _client.PatchExampleNameAsync(
            created.Value!.Id,
            new() { Name = "After" });

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(created.Value.Id, result.Value.Id);
        Assert.Equal("After", result.Value.Name);
    }

#endregion

#region GET /aliased/{key} Tests (AliasAs route parameter)

    /// <summary>GetAliasedAsync_WithExistingId_UsesAliasedRouteParameter</summary>
    [Fact]
    public async Task GetAliasedAsync_WithExistingId_UsesAliasedRouteParameter()
    {
        // Act - the method's keyValue is bound to the {key} route segment via [AliasAs("key")]
        string result = await _client.GetAliasedAsync(1);

        // Assert - the aliased route parameter was bound; JSON-encoded string response may carry quotes
        Assert.Contains("aliased:Test 1", result, StringComparison.Ordinal);
    }

#endregion

#region GET /examples/with-header Tests (static + dynamic headers)

    /// <summary>GetWithCustomHeaderAsync_SendsStaticAndDynamicHeaders</summary>
    [Fact]
    public async Task GetWithCustomHeaderAsync_SendsStaticAndDynamicHeaders()
    {
        // Act - the traceId is sent as X-Trace-Id; static headers come from [Headers(...)]
        string result = await _client.GetWithCustomHeaderAsync("trace-123");

        // Assert
        Assert.Contains("trace:trace-123", result, StringComparison.Ordinal);
    }

#endregion

#region GET /examples/report/{id} Tests

    /// <summary>GetReportAsync_WithValidId_ReturnsOkStatusCode</summary>
    [Fact]
    public async Task GetReportAsync_WithValidId_ReturnsOkStatusCode()
    {
        Result<ExampleDto, Problem> created = await _client.AddExampleAsync(new() { Name = "Report" });

        // Act
        string result = await _client.GetReportAsync(created.Value!.Id);

        // Assert
        Assert.NotNull(result);
        Assert.Contains("Report", result, StringComparison.Ordinal);
    }

#endregion

    /// <summary>Builds a client host whose generated Refit service is wired to the test server.</summary>
    private static IHost BuildClientHost(Server server)
    {
        HostApplicationBuilder builder = Microsoft.Extensions.Hosting.Host.CreateApplicationBuilder();

        builder.Services.AddGachnangCoreApiClient(ApiAudience.Public);
        builder.Services.AddGachnangCoreRefitClient<IExampleService>(
            new("http://localhost"),
            (_, settings) =>
            {
                settings.HttpMessageHandlerFactory = () => new ApiAudienceHandler(ApiAudience.Private, server.Handler);
                return settings;
            });

        return builder.Build();
    }

    /// <summary>Class-scoped test server shared across all tests.</summary>
    public sealed class Server : IDisposable
    {
        private readonly TestServerHost _host;

        /// <summary>Creates a shared test server hosting the generated endpoints.</summary>
        public Server()
        {
            _host = new(
                services =>
                {
                    services.AddScoped<IExampleService, ExampleService>();
                    services.AddRefitEndpoints();
                    services.AddGachnangCoreApi();
                    services
                        .Configure<JsonSerializerOptions>(options =>
                            options.TypeInfoResolverChain.Add(TestJsonSerializerContext.Default))
                        .Configure<JsonOptions>(options =>
                            options.SerializerOptions.TypeInfoResolverChain.Add(TestJsonSerializerContext.Default));
                },
                app =>
                {
                    app.UseGachnangCoreApi();
                    app.MapRefitEndpoints();
                });
        }

        /// <summary>The handler used by the client host to reach the test server.</summary>
        public HttpMessageHandler Handler => _host.Handler;

        /// <summary>Releases the shared test server.</summary>
        public void Dispose()
        {
            _host.Dispose();
        }
    }

#region Result deserialization Tests

    /// <summary>ResultJsonConverter_DeserializesSuccessValueShape</summary>
    [Fact]
    public void ResultJsonConverter_DeserializesSuccessValueShape()
    {
        // Arrange - a raw value body (what the server sends on 2xx)
        const string json = "{\"id\":1,\"name\":\"Test 1\"}";

        // Act
        Result<ExampleDto, Problem> result = JsonSerializer.Deserialize<Result<ExampleDto, Problem>>(
            json,
            Host.Services.GetRequiredService<JsonSerializerOptions>());

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(1, result.Value.Id);
        Assert.Equal("Test 1", result.Value.Name);
    }

    /// <summary>ResultJsonConverter_DeserializesFaultedProblemShape</summary>
    [Fact]
    public void ResultJsonConverter_DeserializesFaultedProblemShape()
    {
        // Arrange - an RFC7807 problem body (what the server sends on 4xx/5xx)
        const string json = "{\"instanceType\":\"ForbiddenProblem\",\"status\":403,\"title\":\"Forbidden\"}";

        // Act
        Result<ExampleDto, Problem> result = JsonSerializer.Deserialize<Result<ExampleDto, Problem>>(
            json,
            Host.Services.GetRequiredService<JsonSerializerOptions>());

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal("Forbidden", result.Problem.Title);
    }

#endregion

#region Result serialization Tests (Write path)

    /// <summary>ResultJsonConverter_SerializesSuccessValueAsRawBody</summary>
    [Fact]
    public void ResultJsonConverter_SerializesSuccessValueAsRawBody()
    {
        // Arrange - a successful result wraps the raw value, not an envelope.
        JsonSerializerOptions options = Host.Services.GetRequiredService<JsonSerializerOptions>();

        // Act
        string json = JsonSerializer.Serialize(
            (Result<ExampleDto, Problem>)new ExampleDto { Id = 1, Name = "Test 1" },
            options);

        // Assert - the value is serialized directly so a plain ExampleDto body round-trips.
        Result<ExampleDto, Problem> roundTripped
            = JsonSerializer.Deserialize<Result<ExampleDto, Problem>>(json, options);

        Assert.True(roundTripped.IsSuccess);
        Assert.Equal(1, roundTripped.Value.Id);
    }

    /// <summary>ResultJsonConverter_SerializesNullValueAsNull</summary>
    [Fact]
    public void ResultJsonConverter_SerializesNullValueAsNull()
    {
        // Arrange - a successful result whose value is null serializes as the JSON literal null.
        JsonSerializerOptions options = Host.Services.GetRequiredService<JsonSerializerOptions>();

        // Act / Assert
        string json = JsonSerializer.Serialize(new Result<ExampleDto?, Problem>(value: null), options);

        Assert.Equal("null", json.Trim());
    }

    /// <summary>ResultJsonConverter_SerializesFaultedProblemAsBody</summary>
    [Fact]
    public void ResultJsonConverter_SerializesFaultedProblemAsBody()
    {
        // Arrange - a faulted result serializes the problem payload with its discriminator.
        ForbiddenProblem problem = new("some.right");

        // Act
        string json = JsonSerializer.Serialize(
            (Result<ExampleDto, Problem>)problem,
            Host.Services.GetRequiredService<JsonSerializerOptions>());

        // Assert - the discriminator survives so deserialization can route back to the concrete subtype.
        Assert.Contains("\"instanceType\":\"ForbiddenProblem\"", json);
    }

#endregion

#region GET /examples Tests

    /// <summary>GetExamplesAsync_ReturnsOkStatusCode</summary>
    [Fact]
    public async Task GetExamplesAsync_ReturnsOkStatusCode()
    {
        // Act
        Result<PagedResult<ExampleDto>, Problem> response = await _client.GetExamplesAsync();

        // Assert
        Assert.True(response.IsSuccess);
        Assert.NotEmpty(response.Value.Data);
    }

    /// <summary>GetExamplesAsync_ReturnsCorrectInitialData</summary>
    [Fact]
    public async Task GetExamplesAsync_ReturnsCorrectInitialData()
    {
        // Act
        Result<PagedResult<ExampleDto>, Problem> result = await _client.GetExamplesAsync();

        // Assert - Check that we get some initial data (the exact count may vary based on test order)
        Assert.True(result.IsSuccess);
        Assert.True(result.Value.TotalCount >= 3, $"Expected at least 3 examples, but got {result.Value.Data.Count}");
        Assert.Contains(result.Value.Data, e => e.Id == 1 && string.Equals(e.Name, "Test 1", StringComparison.Ordinal));
        Assert.Contains(result.Value.Data, e => e.Id == 2 && string.Equals(e.Name, "Test 2", StringComparison.Ordinal));
        Assert.Contains(result.Value.Data, e => e.Id == 3 && string.Equals(e.Name, "Test 3", StringComparison.Ordinal));
    }

#endregion

#region GET /examples/{id} Tests

    /// <summary>GetExampleAsync_WithValidId_ReturnsOkStatusCode</summary>
    [Fact]
    public async Task GetExampleAsync_WithValidId_ReturnsOkStatusCode()
    {
        // Act
        Result<ExampleDto, Problem> result = await _client.GetExampleAsync(1);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(1, result.Value.Id);
        Assert.Equal("Test 1", result.Value.Name);
    }

    /// <summary>GetExampleAsync_WithValidId_ReturnsCorrectData</summary>
    [Fact]
    public async Task GetExampleAsync_WithValidId_ReturnsCorrectData()
    {
        // Act
        Result<ExampleDto, Problem> result = await _client.GetExampleAsync(2);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(2, result.Value.Id);
        Assert.Equal("Test 2", result.Value.Name);
    }

    /// <summary>GetExampleAsync_WithUnknownId_ReturnsProblem</summary>
    [Fact]
    public async Task GetExampleAsync_WithUnknownId_ReturnsProblem()
    {
        // Act
        Result<ExampleDto, Problem> result = await _client.GetExampleAsync(999);

        // Assert
        Assert.True(result.IsFaulted);
        Assert.Equal(404, result.Problem.Status);
    }

#endregion

#region POST /examples Tests

    /// <summary>AddExampleAsync_WithValidData_ReturnsCreatedStatusCode</summary>
    [Fact]
    public async Task AddExampleAsync_WithValidData_ReturnsCreatedStatusCode()
    {
        // Arrange
        ExampleDto newExample = new() { Name = "New Example" };

        // Act
        Result<ExampleDto, Problem> result = await _client.AddExampleAsync(newExample);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.NotEqual(0, result.Value.Id);
        Assert.Equal("New Example", result.Value.Name);
    }

    /// <summary>AddExampleAsync_WithInvalidData_ReturnsValidationProblem</summary>
    [Fact]
    public async Task AddExampleAsync_WithInvalidData_ReturnsValidationProblem()
    {
        // Arrange
        ExampleDto newExample = new() { Name = string.Empty };

        // Act
        Result<ExampleDto, Problem> result = await _client.AddExampleAsync(newExample);

        // Assert
        Assert.True(result.IsFaulted);
        Assert.Equal(400, result.Problem.Status);
        Assert.IsType<ValidationProblem>(result.Problem);
        if (result.Problem is ValidationProblem validationProblem)
        {
            Assert.Contains(nameof(ExampleDto.Name), validationProblem.Errors.Keys, StringComparer.Ordinal);
            Assert.Equal("Name is required", validationProblem.Errors[nameof(ExampleDto.Name)][0]);
        }
    }

#endregion

#region PUT /examples/{id} Tests

    /// <summary>UpdateExampleAsync_WithValidData_ReturnsOkStatusCode</summary>
    [Fact]
    public async Task UpdateExampleAsync_WithValidData_ReturnsOkStatusCode()
    {
        // First create a new example to update
        Result<ExampleDto, Problem> created = await _client.AddExampleAsync(new() { Name = "To Update" });

        // Arrange
        ExampleDto updateExample = new() { Name = "Updated Name" };

        // Act
        Result<ExampleDto, Problem> result = await _client.UpdateExampleAsync(created.Value!.Id, updateExample);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(created.Value.Id, result.Value.Id);
        Assert.Equal("Updated Name", result.Value.Name);
    }

    /// <summary>UpdateExampleAsync_WithValidData_ReturnsOkStatusCode</summary>
    [Fact]
    public async Task UpdateExampleAsync_WithInvalidData_ReturnsValidationProblem()
    {
        // First create a new example to update
        Result<ExampleDto, Problem> created = await _client.AddExampleAsync(new() { Name = "To Update" });

        // Arrange
        ExampleDto updateExample = new() { Name = string.Empty };

        // Act
        Result<ExampleDto, Problem> result = await _client.UpdateExampleAsync(created.Value!.Id, updateExample);

        // Assert
        Assert.True(result.IsFaulted);
        Assert.Equal(400, result.Problem.Status);
        Assert.IsType<ValidationProblem>(result.Problem);
        if (result.Problem is ValidationProblem validationProblem)
        {
            Assert.Contains(nameof(ExampleDto.Name), validationProblem.Errors.Keys, StringComparer.Ordinal);
            Assert.Equal("Name is required", validationProblem.Errors[nameof(ExampleDto.Name)][0]);
        }
    }

#endregion

#region Upload Tests

    /// <summary>GetReportAsync_MissingId_ReturnsNotFoundProblem</summary>
    [Fact]
    public async Task GetReportAsync_MissingId_ReturnsNotFoundProblem()
    {
        // GetReportAsync for a missing id makes the server return 404 with problem details. 
        // It does not use Result-Pattern, so Refit client throws an ApiException for non-success status codes.
        try
        {
            await _client.GetReportAsync(9999);
            throw new InvalidOperationException("expected exception");
        }
        catch (ApiException ex)
        {
            // expected: non-JSON error body -> ApiException with 404 status
            Assert.Equal(HttpStatusCode.NotFound, ex.StatusCode);
        }
    }

    /// <summary>UploadFileAsync_WithValidData_ReturnsOkStatusCode</summary>
    [Fact]
    public async Task UploadFileAsync_WithValidData_ReturnsOkStatusCode()
    {
        // Arrange
        byte[] fileContent = Encoding.UTF8.GetBytes("Test file content");
        MemoryStream stream = new(fileContent);
        StreamPart streamPart = new(stream, "test.txt", "text/plain");

        // Act
        ExampleDto result = await _client.UploadFileAsync(streamPart);

        // Assert
        Assert.NotNull(result);
    }

    /// <summary>UploadByteArrayPartAsync_WithValidData_ReturnsCreatedExample</summary>
    [Fact]
    public async Task UploadByteArrayPartAsync_WithValidData_ReturnsCreatedExample()
    {
        // Arrange
        byte[] fileContent = Encoding.UTF8.GetBytes("Test file content");
        ByteArrayPart part = new(fileContent, "test.txt", "text/plain");

        // Act
        ExampleDto result = await _client.UploadByteArrayPartAsync(part);

        // Assert - the generated proxy reads the uploaded bytes and wraps them into a ByteArrayPart with its filename.
        Assert.NotNull(result);
        Assert.Equal("test.txt", result.Name.Split(':')[1].Trim());
    }

    /// <summary>UploadFileInfoPartAsync_WithValidData_ReturnsCreatedExample</summary>
    [Fact]
    public async Task UploadFileInfoPartAsync_WithValidData_ReturnsCreatedExample()
    {
        // Arrange - a real temp file on disk so Refit can stream it as a FileInfoPart.
        string path = Path.GetTempFileName();
        try
        {
            await File.WriteAllBytesAsync(path, Encoding.UTF8.GetBytes("Test file content"));
            FileInfoPart part = new(new(path), "test.txt", "text/plain");

            // Act
            ExampleDto result = await _client.UploadFileInfoPartAsync(part);

            // Assert - the proxy copies the uploaded bytes to a temp file and wraps it into a FileInfoPart.
            Assert.NotNull(result);
            Assert.Equal("test.txt", result.Name.Split(':')[1].Trim());
        }
        finally
        {
            File.Delete(path);
        }
    }

    /// <summary>UploadRawStreamAsync_WithValidData_ReturnsCreatedExample</summary>
    [Fact]
    public async Task UploadRawStreamAsync_WithValidData_ReturnsCreatedExample()
    {
        // Arrange - a bare Stream; Refit sends it as the multipart part named "file" without filename/content-type.
        byte[] fileContent = Encoding.UTF8.GetBytes("Test stream content");
        MemoryStream stream = new(fileContent);

        // Act
        ExampleDto result = await _client.UploadRawStreamAsync(stream);

        // Assert - the proxy binds the raw Stream from Form.Files and forwards it; service records its Length.
        Assert.NotNull(result);
        Assert.Equal(
            "Test stream content".Length.ToString(CultureInfo.InvariantCulture),
            result.Name.Split(':')[1].Trim());
    }

    /// <summary>UploadBytesAsync_WithValidData_ReturnsCreatedExample</summary>
    [Fact]
    public async Task UploadBytesAsync_WithValidData_ReturnsCreatedExample()
    {
        // Arrange - a bare byte[]; Refit sends it as the multipart part named "file".
        byte[] fileContent = Encoding.UTF8.GetBytes("Test bytes content");

        // Act
        ExampleDto result = await _client.UploadBytesAsync(fileContent);

        // Assert - the proxy reads the uploaded bytes and forwards them; service records their Length.
        Assert.NotNull(result);
        Assert.Equal(fileContent.Length.ToString(CultureInfo.InvariantCulture), result.Name.Split(':')[1].Trim());
    }

    /// <summary>UploadRawFileInfoAsync_WithValidData_ReturnsCreatedExample</summary>
    [Fact]
    public async Task UploadRawFileInfoAsync_WithValidData_ReturnsCreatedExample()
    {
        // Arrange - a bare FileInfo; Refit streams the file content as the multipart part named "file".
        string path = Path.GetTempFileName();
        try
        {
            byte[] fileContent = Encoding.UTF8.GetBytes("Test file info content");
            await File.WriteAllBytesAsync(path, fileContent);
            FileInfo file = new(path);

            // Act
            ExampleDto result = await _client.UploadRawFileInfoAsync(file);

            // Assert - the proxy copies the upload to a temp file and forwards it; service records its Length.
            Assert.NotNull(result);
            Assert.Equal(fileContent.Length.ToString(CultureInfo.InvariantCulture), result.Name.Split(':')[1].Trim());
        }
        finally
        {
            File.Delete(path);
        }
    }

#endregion
}
