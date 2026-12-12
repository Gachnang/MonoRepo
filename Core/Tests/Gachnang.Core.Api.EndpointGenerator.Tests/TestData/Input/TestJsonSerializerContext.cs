using System.Text.Json.Serialization;

namespace Gachnang.Core.Api.EndpointGeneration.TestData.Input;

/// <summary>JSON serializer context used to serialize example types in the test server.</summary>
[JsonSerializable(typeof(ExampleDto))]
public partial class TestJsonSerializerContext : JsonSerializerContext;
