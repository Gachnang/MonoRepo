using System.Diagnostics.CodeAnalysis;
using Gachnang.Core.Pagination;
using Gachnang.Core.Problems;
using Gachnang.Core.Types;
using Refit;

namespace Gachnang.Core.Api.EndpointGeneration.TestData.Input;

[SuppressMessage(
    "CA1859",
    "CA1859",
    Justification = "Generator test fixture input; the concrete/interface shapes are intentional.")]
internal sealed class ExampleService : IExampleService
{
    private static readonly Dictionary<int, ExampleDto> Examples = new()
    {
        { 1, new() { Id = 1, Name = "Test 1" } },
        { 2, new() { Id = 2, Name = "Test 2" } },
        { 3, new() { Id = 3, Name = "Test 3" } },
    };

    private static readonly string[] NameRequiredErrors = ["Name is required"];

    public Task<Result<PagedResult<ExampleDto>, Problem>> GetExamplesAsync(
        ExampleRequest? request = null,
        CancellationToken cancellationToken = default)
    {
        IReadOnlyList<ExampleDto> filtered;
        lock (Examples)
        {
            // In-memory data source: paginate manually instead of using the EF Core async helpers.
            filtered = (string.IsNullOrEmpty(request?.SearchTerm)
                ? Examples.Values
                : Examples.Values.Where(x => x.Name.Contains(request.SearchTerm))).ToList();
        }

        int skip = request?.Skip ?? PagedRequest.SkipDefault;
        int take = request?.Take ?? PagedRequest.TakeDefault;

        IReadOnlyList<ExampleDto> data = filtered.OrderByDescending(x => x.Id).Skip(skip).Take(take).ToList();
        return Task.FromResult(
            (Result<PagedResult<ExampleDto>, Problem>)new PagedResult<ExampleDto>(filtered.Count, data));
    }

    public Task<Result<ExampleDto, Problem>> GetExampleAsync(int id, CancellationToken cancellationToken = default)
    {
        lock (Examples)
        {
            return Task.FromResult(
                Examples.TryGetValue(id, out ExampleDto? example)
                    ? (Result<ExampleDto, Problem>)example
                    : (Result<ExampleDto, Problem>)NotFoundProblem.Instance);
        }
    }

    public Task<Result<ExampleDto, Problem>> AddExampleAsync(
        ExampleDto exampleDto,
        CancellationToken cancellationToken = default)
    {
        ValidationProblem? validationProblem = Validate(exampleDto);
        if (validationProblem != null)
        {
            return Task.FromResult((Result<ExampleDto, Problem>)validationProblem);
        }

        lock (Examples)
        {
            exampleDto.Id = Examples.Keys.Max() + 1;
            Examples[exampleDto.Id] = exampleDto;
        }

        return Task.FromResult((Result<ExampleDto, Problem>)exampleDto);
    }

    public Task<Result<ExampleDto, Problem>> UpdateExampleAsync(
        int id,
        ExampleDto exampleDto,
        CancellationToken cancellationToken = default)
    {
        ValidationProblem? validationProblem = Validate(exampleDto);
        if (validationProblem != null)
        {
            return Task.FromResult((Result<ExampleDto, Problem>)validationProblem);
        }

        lock (Examples)
        {
            if (!Examples.TryGetValue(id, out ExampleDto? example))
            {
                return Task.FromResult((Result<ExampleDto, Problem>)NotFoundProblem.Instance);
            }

            example.Name = exampleDto.Name;
            return Task.FromResult((Result<ExampleDto, Problem>)example);
        }
    }

    public Task<Result<ExampleDto, Problem>> DeleteExampleAsync(int id, CancellationToken cancellationToken = default)
    {
        lock (Examples)
        {
            return Task.FromResult(
                !Examples.Remove(id, out ExampleDto? example)
                    ? (Result<ExampleDto, Problem>)NotFoundProblem.Instance
                    : (Result<ExampleDto, Problem>)example);
        }
    }

    public Task<ExampleDto> UploadFileAsync(StreamPart file, CancellationToken cancellationToken = default)
    {
        lock (Examples)
        {
            ExampleDto exampleDto = new() { Id = Examples.Keys.Max() + 1, Name = $"Uploaded: {file.FileName}" };
            Examples[exampleDto.Id] = exampleDto;
            return Task.FromResult(exampleDto);
        }
    }

    public Task<ExampleDto> UploadByteArrayPartAsync(ByteArrayPart file, CancellationToken cancellationToken = default)
    {
        lock (Examples)
        {
            ExampleDto exampleDto = new() { Id = Examples.Keys.Max() + 1, Name = $"ByteArrayPart: {file.FileName}" };
            Examples[exampleDto.Id] = exampleDto;
            return Task.FromResult(exampleDto);
        }
    }

    public Task<ExampleDto> UploadFileInfoPartAsync(FileInfoPart file, CancellationToken cancellationToken = default)
    {
        lock (Examples)
        {
            ExampleDto exampleDto = new() { Id = Examples.Keys.Max() + 1, Name = $"FileInfoPart: {file.FileName}" };
            Examples[exampleDto.Id] = exampleDto;
            return Task.FromResult(exampleDto);
        }
    }

    public Task<ExampleDto> UploadRawStreamAsync(Stream file, CancellationToken cancellationToken = default)
    {
        lock (Examples)
        {
            ExampleDto exampleDto = new() { Id = Examples.Keys.Max() + 1, Name = $"RawStream: {file.Length}" };
            Examples[exampleDto.Id] = exampleDto;
            return Task.FromResult(exampleDto);
        }
    }

    public Task<ExampleDto> UploadBytesAsync(byte[] file, CancellationToken cancellationToken = default)
    {
        lock (Examples)
        {
            ExampleDto exampleDto = new() { Id = Examples.Keys.Max() + 1, Name = $"RawBytes: {file.Length}" };
            Examples[exampleDto.Id] = exampleDto;
            return Task.FromResult(exampleDto);
        }
    }

    public Task<ExampleDto> UploadRawFileInfoAsync(FileInfo file, CancellationToken cancellationToken = default)
    {
        lock (Examples)
        {
            ExampleDto exampleDto = new() { Id = Examples.Keys.Max() + 1, Name = $"RawFileInfo: {file.Length}" };
            Examples[exampleDto.Id] = exampleDto;
            return Task.FromResult(exampleDto);
        }
    }

    public Task<string> GetReportAsync(int id, CancellationToken cancellationToken = default)
    {
        lock (Examples)
        {
            return !Examples.TryGetValue(id, out ExampleDto? example)
                ? throw new KeyNotFoundException($"Example with id {id} not found.")
                : Task.FromResult($"Report for {example.Name}: {example.Id}");
        }
    }

    public Task<Result<ExampleDto, Problem>> PatchExampleNameAsync(
        int id,
        ExampleNameUpdate patch,
        CancellationToken cancellationToken = default)
    {
        lock (Examples)
        {
            if (!Examples.TryGetValue(id, out ExampleDto? example))
            {
                return Task.FromResult((Result<ExampleDto, Problem>)NotFoundProblem.Instance);
            }

            example.Name = string.IsNullOrEmpty(patch.Name) ? example.Name : patch.Name;
            return Task.FromResult((Result<ExampleDto, Problem>)example);
        }
    }

    public Task<string> GetAliasedAsync(int keyValue, CancellationToken cancellationToken = default)
    {
        lock (Examples)
        {
            bool exists = Examples.TryGetValue(keyValue, out ExampleDto? example);
            return Task.FromResult(exists ? $"aliased:{example!.Name}" : "aliased:<missing>");
        }
    }

    public Task<string> GetWithCustomHeaderAsync(string traceId, CancellationToken cancellationToken = default)
    {
        return Task.FromResult($"trace:{traceId}");
    }

    /// <summary>Validates the example object and returns a ValidationProblem if validation fails, otherwise returns null.</summary>
    /// <param name="example"></param>
    /// <returns></returns>
    private static ValidationProblem? Validate(IExample example)
    {
        if (string.IsNullOrEmpty(example.Name))
        {
            return new() { Errors = { { nameof(example.Name), NameRequiredErrors }, }, };
        }

        return null;
    }
}
