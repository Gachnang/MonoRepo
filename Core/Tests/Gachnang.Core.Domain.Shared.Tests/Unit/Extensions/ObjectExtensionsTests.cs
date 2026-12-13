using Gachnang.Core.Extensions;

namespace Gachnang.Core.Unit.Extensions;

/// <summary>Tests for <see cref="ObjectExtensions" />.</summary>
public class ObjectExtensionsTests
{
    private const string Key = "testKey";
    private const string Value = "testValue";

    /// <summary>Sets up the test scope.</summary>
    private static TestClass GetTestScope()
    {
        return new();
    }

    /// <summary>Tests the <see cref="ObjectExtensions.SetWeakReferenceValue(object, string, object?)" /> method.</summary>
    [Fact(DisplayName = "SetWeakReferenceValue_ShouldSetValueCorrectly")]
    public void SetWeakReferenceValue_ShouldSetValueCorrectly()
    {
        // Arrange
        TestClass testClass = GetTestScope();

        // Act
        testClass.SetWeakReferenceValue(Key, Value);

        // Assert
        Assert.Equal(Value, testClass.GetWeakReferenceValue(Key));
    }

    /// <summary>Tests the <see cref="ObjectExtensions.SetWeakReferenceValue(object, string, object?)" /> method.</summary>
    [Fact(DisplayName = "SetWeakReferenceValue_ShouldOverwriteValueCorrectly")]
    public void SetWeakReferenceValue_ShouldOverwriteValueCorrectly()
    {
        // Arrange
        TestClass testClass = GetTestScope();

        // Act
        testClass.SetWeakReferenceValue(Key, Value);
        testClass.SetWeakReferenceValue(Key, Value);

        // Assert
        Assert.Equal(Value, testClass.GetWeakReferenceValue(Key));
    }

    /// <summary>Tests the <see cref="ObjectExtensions.GetWeakReferenceValue(object, string)" /> method.</summary>
    [Fact(DisplayName = "GetWeakReferenceValue_ShouldReturnCorrectValue")]
    public void GetWeakReferenceValue_ShouldReturnCorrectValue()
    {
        // Arrange
        TestClass testClass = GetTestScope();
        testClass.SetWeakReferenceValue(Key, Value);

        // Act
        object? result = testClass.GetWeakReferenceValue(Key);

        // Assert
        Assert.Equal(Value, result);
    }

    /// <summary>Tests the <see cref="ObjectExtensions.GetWeakReferenceValue{TValue}(object, string)" /> method.</summary>
    [Fact(DisplayName = "GetWeakReferenceValue_Typed_ShouldReturnCorrectValue")]
    public void GetWeakReferenceValue_Typed_ShouldReturnCorrectValue()
    {
        // Arrange
        TestClass testClass = GetTestScope();
        testClass.SetWeakReferenceValue(Key, Value);

        // Act
        string? result = testClass.GetWeakReferenceValue<string?>(Key);

        // Assert
        Assert.Equal(Value, result);
    }

    /// <summary>Tests the <see cref="ObjectExtensions.SetWeakReferenceValue(object, string, object?)" /> method.</summary>
    [Fact(DisplayName = "GetWeakReferenceValue_ShouldReturnNullWhenSetToNull")]
    public void GetWeakReferenceValue_ShouldReturnNullWhenSetToNull()
    {
        // Arrange
        TestClass testClass = GetTestScope();
        testClass.SetWeakReferenceValue(Key, null);

        // Act
        object? result = testClass.GetWeakReferenceValue(Key);

        // Assert
        Assert.Null(result);
    }

    /// <summary>
    ///     Tests the <see cref="ObjectExtensions.GetWeakReferenceValue(object, string)" /> method returns null when not
    ///     found.
    /// </summary>
    [Fact(DisplayName = "GetWeakReferenceValue_ShouldReturnNullWhenNotFound")]
    public void GetWeakReferenceValue_ShouldReturnNullWhenNotFound()
    {
        // Arrange
        TestClass testClass = GetTestScope();

        // Act
        object? result = testClass.GetWeakReferenceValue(Key);

        // Assert
        Assert.Null(result);
    }

    /// <summary>Tests the <see cref="ObjectExtensions.TryGetWeakReferenceValue(object, string, out object?)" /> method.</summary>
    [Fact(DisplayName = "TryGetWeakReferenceValue_ShouldReturnTrueAndCorrectValue")]
    public void TryGetWeakReferenceValue_ShouldReturnTrueAndCorrectValue()
    {
        // Arrange
        TestClass testClass = GetTestScope();
        testClass.SetWeakReferenceValue(Key, Value);

        // Act
        bool found = testClass.TryGetWeakReferenceValue(Key, out object? result);

        // Assert
        Assert.True(found);
        Assert.Equal(Value, result);
    }

    /// <summary>
    ///     Tests the <see cref="ObjectExtensions.TryGetWeakReferenceValue(object, string, out object?)" /> method returns
    ///     false when not found.
    /// </summary>
    [Fact(DisplayName = "TryGetWeakReferenceValue_ShouldReturnFalseWhenNotFound")]
    public void TryGetWeakReferenceValue_ShouldReturnFalseWhenNotFound()
    {
        // Arrange
        TestClass testClass = GetTestScope();

        // Act
        bool found = testClass.TryGetWeakReferenceValue(Key, out object? result);

        // Assert
        Assert.False(found);
        Assert.Null(result);
    }

    /// <summary>
    ///     Tests the <see cref="ObjectExtensions.TryGetWeakReferenceValue(object, string, out object?)" /> method returns
    ///     false when set to null.
    /// </summary>
    [Fact(DisplayName = "TryGetWeakReferenceValue_ShouldReturnFalseWhenSetToNull")]
    public void TryGetWeakReferenceValue_ShouldReturnFalseWhenSetToNull()
    {
        // Arrange
        TestClass testClass = GetTestScope();

        // Act
        testClass.SetWeakReferenceValue(Key, Value);
        testClass.SetWeakReferenceValue(Key, null);
        bool found = testClass.TryGetWeakReferenceValue(Key, out object? result);

        // Assert
        Assert.False(found);
        Assert.Null(result);
    }

    /// <summary>
    ///     Tests the <see cref="ObjectExtensions.TryGetWeakReferenceValue(object, string, out object?)" /> method returns
    ///     false when key not found.
    /// </summary>
    [Fact(DisplayName = "TryGetWeakReferenceValue_Typed_ShouldReturnFalseWhenKeyNotFound")]
    public void TryGetWeakReferenceValue_Typed_ShouldReturnFalseWhenKeyNotFound()
    {
        // Arrange
        TestClass testClass = GetTestScope();

        // Act
        bool found = testClass.TryGetWeakReferenceValue(Key, out string? result);

        // Assert
        Assert.False(found);
        Assert.Null(result);
    }

    /// <summary>
    ///     Tests the <see cref="ObjectExtensions.TryGetWeakReferenceValue(object, string, out object?)" /> method returns
    ///     default value when key not found.
    /// </summary>
    [Fact(DisplayName = "TryGetWeakReferenceValue_Typed_ShouldReturnDefaultValueWhenKeyNotFound")]
    public void TryGetWeakReferenceValue_Typed_ShouldReturnDefaultValueWhenKeyNotFound()
    {
        // Arrange
        TestClass testClass = GetTestScope();

        // Act
        bool found = testClass.TryGetWeakReferenceValue(Key, out int result);

        // Assert
        Assert.False(found);
        Assert.Equal(0, result);
    }

#pragma warning disable S2094 // remove empty class - Test class is used for testing purposes
    private sealed class TestClass;
#pragma warning restore S2094
}
