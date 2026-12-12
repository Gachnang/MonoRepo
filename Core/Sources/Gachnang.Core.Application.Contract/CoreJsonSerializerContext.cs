using System.Text.Json.Serialization;
using Gachnang.Core.Pagination;
using Gachnang.Core.Problems;

namespace Gachnang.Core;

/// <summary>Defines JsonSerializerContext for Gachnang.Core.</summary>
[JsonSourceGenerationOptions(WriteIndented = true)]
[JsonSerializable(typeof(Problem))]
[JsonSerializable(typeof(ForbiddenProblem))]
[JsonSerializable(typeof(ConcurrencyProblem))]
[JsonSerializable(typeof(NotFoundProblem))]
[JsonSerializable(typeof(ValidationProblem))]
[JsonSerializable(typeof(UnauthorizedProblem))]
[JsonSerializable(typeof(PagedRequest))]
internal partial class CoreJsonSerializerContext : JsonSerializerContext;
