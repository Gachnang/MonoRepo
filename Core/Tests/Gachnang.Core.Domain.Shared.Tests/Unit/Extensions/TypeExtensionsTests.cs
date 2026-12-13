using Gachnang.Core.Extensions;

namespace Gachnang.Core.Unit.Extensions;

/// <summary>Tests for <see cref="TypeExtensions" />.</summary>
public class TypeExtensionsTests
{
    /// <summary>Tests the <see cref="TypeExtensions.IsNullable" /> method for a nullable struct.</summary>
    [Fact(DisplayName = "IsNullable_ShouldReturnTrue_WhenTypeIsNullable")]
    public void IsNullable_ShouldReturnTrue_WhenTypeIsNullable()
    {
        // Arrange
        Type nullableType = typeof(int?);

        // Act
        bool result = nullableType.IsNullable();

        // Assert
        Assert.True(result);
    }

    /// <summary>Tests the <see cref="TypeExtensions.IsNullable" /> method for a nullable type.</summary>
    [Fact(DisplayName = "IsNullable_ShouldReturnTrue_WhenTypeIsClass")]
    public void IsNullable_ShouldReturnTrue_WhenTypeIsClass()
    {
        // Arrange
        Type classType = typeof(string);

        // Act
        bool result = classType.IsNullable();

        // Assert
        Assert.True(result);
    }

    /// <summary>Tests the <see cref="TypeExtensions.IsNullable" /> method for a non-nullable struct.</summary>
    [Fact(DisplayName = "IsNullable_ShouldReturnFalse_WhenTypeIsNotNullable")]
    public void IsNullable_ShouldReturnFalse_WhenTypeIsNotNullable()
    {
        // Arrange
        Type nonNullableType = typeof(int);

        // Act
        bool result = nonNullableType.IsNullable();

        // Assert
        Assert.False(result);
    }
}
