using System.Diagnostics.CodeAnalysis;
using Gachnang.Core.Extensions;

namespace Gachnang.Core.Unit.Extensions;

/// <summary>Tests for <see cref="QueryableExtensions" />.</summary>
public class QueryableExtensionsTests
{
    private readonly IQueryable<int> _queryableInt;
    private readonly IQueryable<TestEntity> _queryableTestEntity;

    /// <summary>Initializes a new instance of the <see cref="QueryableExtensionsTests" /> class.</summary>
    public QueryableExtensionsTests()
    {
        _queryableInt = Enumerable.Range(1, 100).AsQueryable();
        _queryableTestEntity = new List<TestEntity>
        {
            new() { Id = 3, Name = "C" },
            new() { Id = 4, Name = "B" },
            new() { Id = 1, Name = "A" },
            new() { Id = 2, Name = "B" },
            new() { Id = 5, Name = "C" },
        }.AsQueryable();
    }

    /// <summary>Tests the <see cref="QueryableExtensions.PageBy{T}" /> method.</summary>
    [Fact(DisplayName = "PageBy_ShouldReturnCorrectPage")]
    public void PageBy_ShouldReturnCorrectPage()
    {
        // Act
        List<int> result = _queryableInt.PageBy(10, 10).ToList();

        // Assert
        Assert.Equal(Enumerable.Range(11, 10), result);
    }

    /// <summary>Tests the WhereIf method when condition is true.</summary>
    [Fact(DisplayName = "WhereIf_ShouldFilterWhenConditionIsTrue")]
    public void WhereIf_ShouldFilterWhenConditionIsTrue()
    {
        // Act
        List<int> result = _queryableInt.WhereIf(true, x => x > 50).ToList();

        // Assert
        Assert.Equal(Enumerable.Range(51, 50), result);
    }

    /// <summary>Tests the WhereIf method when condition is false.</summary>
    [Fact(DisplayName = "WhereIf_ShouldNotFilterWhenConditionIsFalse")]
    public void WhereIf_ShouldNotFilterWhenConditionIsFalse()
    {
        // Act
        List<int> result = _queryableInt.WhereIf(false, x => x > 50).ToList();

        // Assert
        Assert.Equal(Enumerable.Range(1, 100), result);
    }

    /// <summary>Tests the WhereIf method with index when condition is true.</summary>
    [Fact(DisplayName = "WhereIf_WithIndex_ShouldFilterWhenConditionIsTrue")]
    public void WhereIf_WithIndex_ShouldFilterWhenConditionIsTrue()
    {
        // Act
        List<int> result = _queryableInt.WhereIf(true, (_, index) => index > 50).ToList();

        // Assert
        Assert.Equal(Enumerable.Range(52, 49), result);
    }

    /// <summary>Tests the WhereIf method with index when condition is false.</summary>
    [Fact(DisplayName = "WhereIf_WithIndex_ShouldNotFilterWhenConditionIsFalse")]
    public void WhereIf_WithIndex_ShouldNotFilterWhenConditionIsFalse()
    {
        // Act
        List<int> result = _queryableInt.WhereIf(false, (_, index) => index > 50).ToList();

        // Assert
        Assert.Equal(Enumerable.Range(1, 100), result);
    }

    /// <summary>Tests the OrderBy method with a single property.</summary>
    [Fact(DisplayName = "OrderBy_ShouldOrderBySingleProperty")]
    public void OrderBy_ShouldOrderBySingleProperty()
    {
        // Act
        List<TestEntity> result = _queryableTestEntity.OrderBy("Name").ToList();

        // Assert
        Assert.Equal(["A", "B", "B", "C", "C"], result.Select(x => x.Name), StringComparer.Ordinal);
    }

    /// <summary>Tests the OrderBy method with multiple properties.</summary>
    [Fact(DisplayName = "OrderBy_ShouldOrderByMultipleProperties")]
    public void OrderBy_ShouldOrderByMultipleProperties()
    {
        // Act
        List<TestEntity> result = _queryableTestEntity.OrderBy("Name, Id desc").ToList();

        // Assert
        Assert.Equal([1, 4, 2, 5, 3], result.Select(x => x.Id));
    }

    /// <summary>Tests the OrderBy method with a single property and direction.</summary>
    [Fact(DisplayName = "OrderBy_ShouldOrderBySinglePropertyWithDirection")]
    public void OrderBy_ShouldOrderBySinglePropertyWithDirection()
    {
        // Act
        List<TestEntity> result = _queryableTestEntity.OrderBy("Name", true).ToList();

        // Assert
        Assert.Equal(["C", "C", "B", "B", "A"], result.Select(x => x.Name), StringComparer.Ordinal);
    }

    /// <summary>Tests the OrderBy method with an empty ordering string.</summary>
    [Fact(DisplayName = "OrderBy_ShouldReturnOriginalQuery_WhenOrderStringIsEmpty")]
    public void OrderBy_ShouldReturnOriginalQuery_WhenOrderStringIsEmpty()
    {
        // Act
        List<TestEntity> result = _queryableTestEntity.OrderBy("").ToList();

        // Assert
        Assert.Equal([3, 4, 1, 2, 5], result.Select(x => x.Id));
    }

    /// <summary>Tests the OrderBy method with a non-existent property.</summary>
    [Fact(DisplayName = "OrderBy_ShouldIgnoreNonExistentProperty")]
    public void OrderBy_ShouldIgnoreNonExistentProperty()
    {
        // Act
        List<TestEntity> result = _queryableTestEntity.OrderBy("NonExistentProperty").ToList();

        // Assert
        Assert.Equal([3, 4, 1, 2, 5], result.Select(x => x.Id));
    }

    /// <summary>Tests the OrderBy method with a mix of valid and non-existent properties.</summary>
    [Fact(DisplayName = "OrderBy_ShouldIgnoreNonExistentPropertyAndOrderByValidProperty")]
    public void OrderBy_ShouldIgnoreNonExistentPropertyAndOrderByValidProperty()
    {
        // Act
        List<TestEntity> result = _queryableTestEntity.OrderBy("NonExistentProperty, Name").ToList();

        // Assert
        Assert.Equal(["A", "B", "B", "C", "C"], result.Select(x => x.Name), StringComparer.Ordinal);
    }

    /// <summary>Tests the OrderBy method with multiple commas without property names.</summary>
    [Fact(DisplayName = "OrderBy_ShouldIgnoreEmptyOrderings")]
    public void OrderBy_ShouldIgnoreEmptyOrderings()
    {
        // Act
        List<TestEntity> result = _queryableTestEntity.OrderBy(",,Name,,").ToList();

        // Assert
        Assert.Equal(["A", "B", "B", "C", "C"], result.Select(x => x.Name), StringComparer.Ordinal);
    }

    /// <summary>Tests the OrderBy method with an already ordered expression.</summary>
    [Fact(DisplayName = "OrderBy_ShouldHandleAlreadyOrderedExpression")]
    [SuppressMessage(
        "ReSharper",
        "S3169",
        Justification
            = "The string-based OrderBy extension under test chains as ThenBy when the query is already ordered; that chaining is the behaviour under test, so the calls cannot be rewritten with ThenBy.")]
    public void OrderBy_ShouldHandleAlreadyOrderedExpression()
    {
        // Act
        List<TestEntity> result = _queryableTestEntity.OrderBy(x => x.Name).OrderBy("Id").ToList();

        // Assert
        Assert.Equal(["A", "B", "B", "C", "C"], result.Select(x => x.Name), StringComparer.Ordinal);
        Assert.Equal([1, 2, 4, 3, 5], result.Select(x => x.Id));
    }

    /// <summary>Tests the OrderBy method with irrelevant strings in the order parameter.</summary>
    [Fact(DisplayName = "OrderBy_ShouldIgnoreIrrelevantStringsInOrderParam")]
    public void OrderBy_ShouldIgnoreIrrelevantStringsInOrderParam()
    {
        // Act
        List<TestEntity> result = _queryableTestEntity.OrderBy("Name irrelevant, Id asc").ToList();

        // Assert
        Assert.Equal(["A", "B", "B", "C", "C"], result.Select(x => x.Name), StringComparer.Ordinal);
        Assert.Equal([1, 2, 4, 3, 5], result.Select(x => x.Id));
    }

    private sealed class TestEntity
    {
        public int Id { get; init; }
        public string Name { get; init; } = string.Empty;
    }
}
