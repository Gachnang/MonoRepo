using Gachnang.Auth.Contexts;

namespace Gachnang.Auth.Unit.Contexts;

/// <summary>Unit tests for <see cref="AuthDbContext" />.</summary>
public class AuthDbContextTests
{
    /// <summary>Verifies that the default schema is set to "Auth".</summary>
    [Fact(DisplayName = "Schema_ShouldBeAuth")]
    public void Schema_ShouldBeAuth()
    {
        Assert.Equal(nameof(Auth), AuthDbContext.Schema);
    }
}
