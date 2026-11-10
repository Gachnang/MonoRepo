using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Gachnang.Core.Pagination;
using Gachnang.Core.Problems;

namespace Gachnang.Core.Unit.Serialization;

/// <summary>
///     Tests for the JSON serializer contexts registered by
///     <see cref="ServiceRegistrationCoreApplicationContract" />, exercising them through the configured
///     <see cref="JsonSerializerOptions" />.
/// </summary>
public class JsonSerializerContextTests
{
    private readonly JsonSerializerOptions _options;

    /// <summary>
    ///     Initializes the configured <see cref="JsonSerializerOptions" /> from
    ///     <see cref="ServiceRegistrationCoreApplicationContract" />.
    /// </summary>
    public JsonSerializerContextTests()
    {
        ServiceCollection services = new();
        services.AddGachnangCoreApplicationContract();

        // Resolve the singleton configured by the registration, mirroring how ApiTests reads it from the host.
        _options = services.BuildServiceProvider().GetRequiredService<JsonSerializerOptions>();
    }

    #region CoreGenericJsonSerializerContext - PagedResult<T>

    /// <summary>PagedResultOfString_RoundTripsThroughConfiguredOptions</summary>
    [Fact]
    public void PagedResult_OfInt32_RoundTripsPreservingData()
    {
        // Arrange
        PagedResult<int> paged = new(3, [1, 2, 42]);

        // Act
        string json = JsonSerializer.Serialize(paged, _options);
        PagedResult<int>? result = JsonSerializer.Deserialize<PagedResult<int>>(json, _options);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(3, result.TotalCount);
        Assert.Equal([1, 2, 42], result.Data);
    }

    #endregion

    #region CoreJsonSerializerContext - concrete types

    /// <summary>PagedRequest_RoundTripsThroughConfiguredOptions</summary>
    [Fact]
    public void PagedRequest_RoundTripsPreservingProperties()
    {
        // Arrange
        PagedRequest request = new() { Skip = 10, Take = 25, SortOrder = "name desc" };

        // Act
        string json = JsonSerializer.Serialize(request, _options);
        PagedRequest? result = JsonSerializer.Deserialize<PagedRequest>(json, _options);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(10, result.Skip);
        Assert.Equal(25, result.Take);
        Assert.Equal("name desc", result.SortOrder);
    }

    #endregion

    #region CoreJsonSerializerContext - Problem polymorphism

    /// <summary>Problem_BaseType_RoundTripsThroughConfiguredOptions</summary>
    [Fact]
    public void Problem_ConcreteSubtype_SerializesWithDiscriminator()
    {
        // Arrange
        ForbiddenProblem problem = new("some.right");

        // Act - serialize as the base type so polymorphism must kick in.
        string json = JsonSerializer.Serialize<Problem>(problem, _options);

        // Assert - source generation must write exactly ONE discriminator key (the camelCase "instanceType")
        // and not the CLR-cased property separately (the pre-fix bug wrote both "InstanceType" and "instanceType").
        using JsonDocument document = JsonDocument.Parse(json);
        JsonElement root = document.RootElement;
        Assert.Equal(nameof(ForbiddenProblem), root.GetProperty("instanceType").GetString());
    }

    /// <summary>Problem_ConcreteSubtype_RoundTripsToSameRuntimeType</summary>
    [Fact]
    public void Problem_DeserializesBackToConcreteSubtype()
    {
        // Arrange
        ForbiddenProblem problem = new("some.right");

        string json = JsonSerializer.Serialize<Problem>(problem, _options);

        // Act - deserialize as the base type; STJ resolves the concrete type from the discriminator.
        Problem? result = JsonSerializer.Deserialize<Problem>(json, _options);

        // Assert
        Assert.IsType<ForbiddenProblem>(result);
        Assert.Equal("some.right", ((ForbiddenProblem)result).MissingRight);
    }

    /// <summary>ValidationProblem_RoundTripsPreservingErrors</summary>
    [Fact]
    public void ValidationProblem_DeserializesBackToConcreteSubtype()
    {
        // Arrange
        ValidationProblem problem = new();
        problem.Errors["name"] = ["Name is required"];

        string json = JsonSerializer.Serialize<Problem>(problem, _options);

        // Act
        Problem? result = JsonSerializer.Deserialize<Problem>(json, _options);

        // Assert
        ValidationProblem validationProblem = Assert.IsType<ValidationProblem>(result);
        Assert.Equal(["Name is required"], validationProblem.Errors["name"]);
    }

    #endregion

    #region CoreJsonSerializerContext - all Problem subtypes round-trip

    /// <summary>All_ProblemSubtypes_RoundTripToSameRuntimeType</summary>
    [Theory]
    [MemberData(nameof(Problems))]
    public void All_ProblemSubtypes_RoundTripToTheirConcreteType(Problem problem)
    {
        // Act - serialize as the base type, then deserialize back.
        string json = JsonSerializer.Serialize(problem, _options);
        Problem? result = JsonSerializer.Deserialize<Problem>(json, _options);

        // Assert
        Assert.Equal(problem.GetType(), result?.GetType());
    }

    /// <summary>Provides one instance of every registered problem subtype.</summary>
    public static TheoryData<Problem> Problems()
    {
        return new()
        {
            new ForbiddenProblem("some.right"),
            ConcurrencyProblem.Instance,
            new NotFoundProblem(),
            UnauthorizedProblem.Instance,
            new ValidationProblem { Title = "Validation failed" },
        };
    }

    #endregion
}