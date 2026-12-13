using Gachnang.Core.Localization;
using Microsoft.Extensions.Localization;

namespace Gachnang.Core.Unit.Localization;

/// <summary>Tests for <see cref="NullStringLocalizerFactory" />.</summary>
public class NullStringLocalizerFactoryTests
{
    private readonly NullStringLocalizerFactory _factory = new();

    /// <summary>
    ///     Tests the <see cref="NullStringLocalizerFactory.Create(string, string)" /> method. Ensures that it returns an
    ///     instance of <see cref="NullStringLocalizer{T}" />.
    /// </summary>
    [Fact(DisplayName = "Create_WithBaseNameAndLocation_ShouldReturnNullStringLocalizer")]
    public void Create_WithBaseNameAndLocation_ShouldReturnNullStringLocalizer()
    {
        // Act
        IStringLocalizer localizer = _factory.Create("BaseName", "Location");

        // Assert
        Assert.IsAssignableFrom<NullStringLocalizer<object>>(localizer);
    }

    /// <summary>
    ///     Tests the <see cref="NullStringLocalizerFactory.Create(Type)" /> method. Ensures that it returns an instance
    ///     of <see cref="NullStringLocalizer{T}" />.
    /// </summary>
    [Fact(DisplayName = "Create_WithResourceSource_ShouldReturnNullStringLocalizer")]
    public void Create_WithResourceSource_ShouldReturnNullStringLocalizer()
    {
        // Act
        IStringLocalizer localizer = _factory.Create(typeof(string));

        // Assert
        Assert.IsAssignableFrom<NullStringLocalizer<string>>(localizer);
    }

    /// <summary>
    ///     Tests the <see cref="NullStringLocalizerFactory.Create(Type)" /> method. Throws an
    ///     <see cref="ArgumentNullException" /> when the resource source is null.
    /// </summary>
    [Fact(DisplayName = "Create_WithNullResourceSource_ShouldThrowArgumentNullException")]
    public void Create_WithNullResourceSource_ShouldThrowArgumentNullException()
    {
        // Act & Assert
        Assert.Throws<ArgumentNullException>(() => _factory.Create(null!));
    }
}
