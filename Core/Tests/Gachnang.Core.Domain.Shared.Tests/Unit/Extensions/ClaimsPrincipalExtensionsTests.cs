using System.Globalization;
using System.Security.Claims;
using Gachnang.Core.Extensions;
using Gachnang.Core.Identity;
using Gachnang.Core.StronglyTypedIds;

namespace Gachnang.Core.Unit.Extensions;

/// <summary>Tests for <see cref="ClaimsPrincipalExtensions" />.</summary>
public class ClaimsPrincipalExtensionsTests
{
    private const string UserName = "testuser";
    private const string PreferredUsername = "preferreduser";
    private const string Email = "testuser@example.com";
    private const string EmailVerified = "true";
    private const string TenantName = "testtenant";
    private const string ImpersonatorUserName = "impersonatoruser";
    private const string ImpersonatorTenantName = "impersonatortenant";
    private const string AdminRole = "admin";
    private const string UserRole = "user";

    private static readonly Guid UserIdGuid = new("00000001-0001-0001-0001-000000000001");
    private static readonly Guid TenantIdGuid = new("00000002-0002-0002-0002-000000000002");
    private static readonly Guid ImpersonatorUserIdGuid = new("00000003-0003-0003-0003-000000000003");
    private static readonly Guid ImpersonatorTenantIdGuid = new("00000004-0004-0004-0004-000000000004");

    private readonly ClaimsPrincipal _claimsPrincipal;

    /// <summary>Initializes a new instance of the <see cref="ClaimsPrincipalExtensionsTests" /> class.</summary>
    public ClaimsPrincipalExtensionsTests()
    {
        List<Claim> claims =
        [
            new(GachnangClaimTypes.UserId, UserIdGuid.ToString()),
            new(GachnangClaimTypes.UserName, UserName),
            new(GachnangClaimTypes.PreferredUsername, PreferredUsername),
            new(GachnangClaimTypes.Email, Email),
            new(GachnangClaimTypes.EmailVerified, EmailVerified),
            new(GachnangClaimTypes.TenantId, TenantIdGuid.ToString()),
            new(GachnangClaimTypes.TenantName, TenantName),
            new(GachnangClaimTypes.ImpersonatorUserId, ImpersonatorUserIdGuid.ToString()),
            new(GachnangClaimTypes.ImpersonatorUserName, ImpersonatorUserName),
            new(GachnangClaimTypes.ImpersonatorTenantId, ImpersonatorTenantIdGuid.ToString()),
            new(GachnangClaimTypes.ImpersonatorTenantName, ImpersonatorTenantName),
            new(GachnangClaimTypes.Role, AdminRole),
            new(GachnangClaimTypes.Role, UserRole),
        ];

        ClaimsIdentity identity = new(claims, "TestAuthType");
        _claimsPrincipal = new(identity);
    }

    /// <summary>
    ///     Tests the <see cref="ClaimsPrincipalExtensions.GetIsAuthenticated(ClaimsPrincipal?)" /> method. Ensures that
    ///     it returns true when the user ID is present.
    /// </summary>
    [Fact(DisplayName = "GetIsAuthenticated_ShouldReturnTrue_WhenUserIdIsPresent")]
    public void GetIsAuthenticated_ShouldReturnTrue_WhenUserIdIsPresent()
    {
        // Act
        bool result = _claimsPrincipal.GetIsAuthenticated();

        // Assert
        Assert.True(result);
    }

    /// <summary>
    ///     Tests the <see cref="ClaimsPrincipalExtensions.GetIsAuthenticated(ClaimsPrincipal?)" /> method. Ensures that
    ///     it returns false when the user ID is not present.
    /// </summary>
    [Fact(DisplayName = "GetIsAuthenticated_ShouldReturnFalse_WhenUserIdIsNotPresent")]
    public void GetIsAuthenticated_ShouldReturnFalse_WhenUserIdIsNotPresent()
    {
        // Arrange
        ClaimsPrincipal claimsPrincipal = new(new ClaimsIdentity());

        // Act
        bool result = claimsPrincipal.GetIsAuthenticated();

        // Assert
        Assert.False(result);
    }

    /// <summary>
    ///     Tests the <see cref="ClaimsPrincipalExtensions.GetIsAuthenticated(ClaimsPrincipal?)" /> method. Ensures that
    ///     it returns false when the ClaimsPrincipal is null.
    /// </summary>
    [Fact(DisplayName = "GetIsAuthenticated_ShouldReturnFalse_WhenClaimsPrincipalIsNull")]
    public void GetIsAuthenticated_ShouldReturnFalse_WhenClaimsPrincipalIsNull()
    {
        // Act
        bool result = ClaimsPrincipalExtensions.GetIsAuthenticated(null);

        // Assert
        Assert.False(result);
    }

    /// <summary>
    ///     Tests the <see cref="ClaimsPrincipalExtensions.GetUserId(ClaimsPrincipal?)" /> method. Ensures that it returns
    ///     the user ID when it is present.
    /// </summary>
    [Fact(DisplayName = "GetUserId_ShouldReturnUserId_WhenUserIdIsPresent")]
    public void GetUserId_ShouldReturnUserId_WhenUserIdIsPresent()
    {
        // Act
        UserId? result = _claimsPrincipal.GetUserId();

        // Assert
        Assert.NotNull(result);
        Assert.Equal(UserIdGuid, result.Value.Value);
    }

    /// <summary>
    ///     Tests the <see cref="ClaimsPrincipalExtensions.GetUserId(ClaimsPrincipal?)" /> method. Ensures that it returns
    ///     null when the user ID is not present.
    /// </summary>
    [Fact(DisplayName = "GetUserId_ShouldReturnNull_WhenUserIdIsNotPresent")]
    public void GetUserId_ShouldReturnNull_WhenUserIdIsNotPresent()
    {
        // Arrange
        ClaimsPrincipal claimsPrincipal = new(new ClaimsIdentity());

        // Act
        UserId? result = claimsPrincipal.GetUserId();

        // Assert
        Assert.Null(result);
    }

    /// <summary>
    ///     Tests the <see cref="ClaimsPrincipalExtensions.GetUserId(ClaimsPrincipal?)" /> method. Ensures that it returns
    ///     null when the ClaimsPrincipal is null.
    /// </summary>
    [Fact(DisplayName = "GetUserId_ShouldReturnNull_WhenClaimsPrincipalIsNull")]
    public void GetUserId_ShouldReturnNull_WhenClaimsPrincipalIsNull()
    {
        // Act
        UserId? result = ClaimsPrincipalExtensions.GetUserId(null);

        // Assert
        Assert.Null(result);
    }

    /// <summary>
    ///     Tests the <see cref="ClaimsPrincipalExtensions.GetUserName(ClaimsPrincipal?)" /> method. Ensures that it
    ///     returns the user name when it is present.
    /// </summary>
    [Fact(DisplayName = "GetUserName_ShouldReturnUserName_WhenUserNameIsPresent")]
    public void GetUserName_ShouldReturnUserName_WhenUserNameIsPresent()
    {
        // Act
        string? result = _claimsPrincipal.GetUserName();

        // Assert
        Assert.Equal(UserName, result);
    }

    /// <summary>
    ///     Tests the <see cref="ClaimsPrincipalExtensions.GetUserName(ClaimsPrincipal?)" /> method. Ensures that it
    ///     returns null when the user name is not present.
    /// </summary>
    [Fact(DisplayName = "GetUserName_ShouldReturnNull_WhenUserNameIsNotPresent")]
    public void GetUserName_ShouldReturnNull_WhenUserNameIsNotPresent()
    {
        // Arrange
        ClaimsPrincipal claimsPrincipal = new(new ClaimsIdentity());

        // Act
        string? result = claimsPrincipal.GetUserName();

        // Assert
        Assert.Null(result);
    }

    /// <summary>
    ///     Tests the <see cref="ClaimsPrincipalExtensions.GetUserName(ClaimsPrincipal?)" /> method. Ensures that it
    ///     returns null when the ClaimsPrincipal is null.
    /// </summary>
    [Fact(DisplayName = "GetUserName_ShouldReturnNull_WhenClaimsPrincipalIsNull")]
    public void GetUserName_ShouldReturnNull_WhenClaimsPrincipalIsNull()
    {
        // Act
        string? result = ClaimsPrincipalExtensions.GetUserName(null);

        // Assert
        Assert.Null(result);
    }

    /// <summary>
    ///     Tests the <see cref="ClaimsPrincipalExtensions.GetPreferredUsername(ClaimsPrincipal?)" /> method. Ensures that
    ///     it returns the preferred username when it is present.
    /// </summary>
    [Fact(DisplayName = "GetPreferredUsername_ShouldReturnPreferredUsername_WhenPreferredUsernameIsPresent")]
    public void GetPreferredUsername_ShouldReturnPreferredUsername_WhenPreferredUsernameIsPresent()
    {
        // Act
        string? result = _claimsPrincipal.GetPreferredUsername();

        // Assert
        Assert.Equal(PreferredUsername, result);
    }

    /// <summary>
    ///     Tests the <see cref="ClaimsPrincipalExtensions.GetPreferredUsername(ClaimsPrincipal?)" /> method. Ensures that
    ///     it returns the user name when the preferred username is not present.
    /// </summary>
    [Fact(DisplayName = "GetPreferredUsername_ShouldReturnUserName_WhenPreferredUsernameIsNotPresent")]
    public void GetPreferredUsername_ShouldReturnUserName_WhenPreferredUsernameIsNotPresent()
    {
        // Arrange
        List<Claim> claims = [new(GachnangClaimTypes.UserName, "testuser")];
        ClaimsPrincipal claimsPrincipal = new(new ClaimsIdentity(claims, "TestAuthType"));

        // Act
        string? result = claimsPrincipal.GetPreferredUsername();

        // Assert
        Assert.Equal("testuser", result);
    }

    /// <summary>
    ///     Tests the <see cref="ClaimsPrincipalExtensions.GetPreferredUsername(ClaimsPrincipal?)" /> method. Ensures that
    ///     it returns null when the preferred username and user name are not present.
    /// </summary>
    [Fact(DisplayName = "GetPreferredUsername_ShouldReturnNull_WhenPreferredUsernameAndUserNameAreNotPresent")]
    public void GetPreferredUsername_ShouldReturnNull_WhenPreferredUsernameAndUserNameAreNotPresent()
    {
        // Arrange
        ClaimsPrincipal claimsPrincipal = new(new ClaimsIdentity());

        // Act
        string? result = claimsPrincipal.GetPreferredUsername();

        // Assert
        Assert.Null(result);
    }

    /// <summary>
    ///     Tests the <see cref="ClaimsPrincipalExtensions.GetPreferredUsername(ClaimsPrincipal?)" /> method. Ensures that
    ///     it returns null when the ClaimsPrincipal is null.
    /// </summary>
    [Fact(DisplayName = "GetPreferredUsername_ShouldReturnNull_WhenClaimsPrincipalIsNull")]
    public void GetPreferredUsername_ShouldReturnNull_WhenClaimsPrincipalIsNull()
    {
        // Act
        string? result = ClaimsPrincipalExtensions.GetPreferredUsername(null);

        // Assert
        Assert.Null(result);
    }

    /// <summary>
    ///     Tests the <see cref="ClaimsPrincipalExtensions.GetEmail(ClaimsPrincipal?)" /> method. Ensures that it returns
    ///     the email when it is present.
    /// </summary>
    [Fact(DisplayName = "GetEmail_ShouldReturnEmail_WhenEmailIsPresent")]
    public void GetEmail_ShouldReturnEmail_WhenEmailIsPresent()
    {
        // Act
        string? result = _claimsPrincipal.GetEmail();

        // Assert
        Assert.Equal(Email, result);
    }

    /// <summary>
    ///     Tests the <see cref="ClaimsPrincipalExtensions.GetEmail(ClaimsPrincipal?)" /> method. Ensures that it returns
    ///     null when the email is not present.
    /// </summary>
    [Fact(DisplayName = "GetEmail_ShouldReturnNull_WhenEmailIsNotPresent")]
    public void GetEmail_ShouldReturnNull_WhenEmailIsNotPresent()
    {
        // Arrange
        ClaimsPrincipal claimsPrincipal = new(new ClaimsIdentity());

        // Act
        string? result = claimsPrincipal.GetEmail();

        // Assert
        Assert.Null(result);
    }

    /// <summary>
    ///     Tests the <see cref="ClaimsPrincipalExtensions.GetEmail(ClaimsPrincipal?)" /> method. Ensures that it returns
    ///     null when the ClaimsPrincipal is null.
    /// </summary>
    [Fact(DisplayName = "GetEmail_ShouldReturnNull_WhenClaimsPrincipalIsNull")]
    public void GetEmail_ShouldReturnNull_WhenClaimsPrincipalIsNull()
    {
        // Act
        string? result = ClaimsPrincipalExtensions.GetEmail(null);

        // Assert
        Assert.Null(result);
    }

    /// <summary>
    ///     Tests the <see cref="ClaimsPrincipalExtensions.GetEmailVerified(ClaimsPrincipal?)" /> method. Ensures that it
    ///     returns true when the email is verified.
    /// </summary>
    [Fact(DisplayName = "GetEmailVerified_ShouldReturnTrue_WhenEmailVerifiedIsTrue")]
    public void GetEmailVerified_ShouldReturnTrue_WhenEmailVerifiedIsTrue()
    {
        // Act
        bool result = _claimsPrincipal.GetEmailVerified();

        // Assert
        Assert.True(result);
    }

    /// <summary>
    ///     Tests the <see cref="ClaimsPrincipalExtensions.GetEmailVerified(ClaimsPrincipal?)" /> method. Ensures that it
    ///     returns false when the email is not verified.
    /// </summary>
    [Fact(DisplayName = "GetEmailVerified_ShouldReturnFalse_WhenEmailVerifiedIsFalse")]
    public void GetEmailVerified_ShouldReturnFalse_WhenEmailVerifiedIsFalse()
    {
        // Arrange
        List<Claim> claims = [new(GachnangClaimTypes.EmailVerified, "false")];
        ClaimsPrincipal claimsPrincipal = new(new ClaimsIdentity(claims, "TestAuthType"));

        // Act
        bool result = claimsPrincipal.GetEmailVerified();

        // Assert
        Assert.False(result);
    }

    /// <summary>
    ///     Tests the <see cref="ClaimsPrincipalExtensions.GetEmailVerified(ClaimsPrincipal?)" /> method. Ensures that it
    ///     returns false when the email verified claim is not present.
    /// </summary>
    [Fact(DisplayName = "GetEmailVerified_ShouldReturnFalse_WhenEmailVerifiedClaimIsNotPresent")]
    public void GetEmailVerified_ShouldReturnFalse_WhenEmailVerifiedClaimIsNotPresent()
    {
        // Arrange
        ClaimsPrincipal claimsPrincipal = new(new ClaimsIdentity());

        // Act
        bool result = claimsPrincipal.GetEmailVerified();

        // Assert
        Assert.False(result);
    }

    /// <summary>
    ///     Tests the <see cref="ClaimsPrincipalExtensions.GetEmailVerified(ClaimsPrincipal?)" /> method. Ensures that it
    ///     returns false when the ClaimsPrincipal is null.
    /// </summary>
    [Fact(DisplayName = "GetEmailVerified_ShouldReturnFalse_WhenClaimsPrincipalIsNull")]
    public void GetEmailVerified_ShouldReturnFalse_WhenClaimsPrincipalIsNull()
    {
        // Act
        bool result = ClaimsPrincipalExtensions.GetEmailVerified(null);

        // Assert
        Assert.False(result);
    }

    /// <summary>
    ///     Tests the <see cref="ClaimsPrincipalExtensions.GetTenantId(ClaimsPrincipal?)" /> method. Ensures that it
    ///     returns the tenant ID when it is present.
    /// </summary>
    [Fact(DisplayName = "GetTenantId_ShouldReturnTenantId_WhenTenantIdIsPresent")]
    public void GetTenantId_ShouldReturnTenantId_WhenTenantIdIsPresent()
    {
        // Act
        TenantId? result = _claimsPrincipal.GetTenantId();

        // Assert
        Assert.NotNull(result);
        Assert.Equal(TenantIdGuid, result.Value.Value);
    }

    /// <summary>
    ///     Tests the <see cref="ClaimsPrincipalExtensions.GetTenantId(ClaimsPrincipal?)" /> method. Ensures that it
    ///     returns null when the tenant ID is not present.
    /// </summary>
    [Fact(DisplayName = "GetTenantId_ShouldReturnNull_WhenTenantIdIsNotPresent")]
    public void GetTenantId_ShouldReturnNull_WhenTenantIdIsNotPresent()
    {
        // Arrange
        ClaimsPrincipal claimsPrincipal = new(new ClaimsIdentity());

        // Act
        TenantId? result = claimsPrincipal.GetTenantId();

        // Assert
        Assert.Null(result);
    }

    /// <summary>
    ///     Tests the <see cref="ClaimsPrincipalExtensions.GetTenantId(ClaimsPrincipal?)" /> method. Ensures that it
    ///     returns null when the ClaimsPrincipal is null.
    /// </summary>
    [Fact(DisplayName = "GetTenantId_ShouldReturnNull_WhenClaimsPrincipalIsNull")]
    public void GetTenantId_ShouldReturnNull_WhenClaimsPrincipalIsNull()
    {
        // Act
        TenantId? result = ClaimsPrincipalExtensions.GetTenantId(null);

        // Assert
        Assert.Null(result);
    }

    /// <summary>
    ///     Tests the <see cref="ClaimsPrincipalExtensions.GetTenantName(ClaimsPrincipal?)" /> method. Ensures that it
    ///     returns the tenant name when it is present.
    /// </summary>
    [Fact(DisplayName = "GetTenantName_ShouldReturnTenantName_WhenTenantNameIsPresent")]
    public void GetTenantName_ShouldReturnTenantName_WhenTenantNameIsPresent()
    {
        // Act
        string? result = _claimsPrincipal.GetTenantName();

        // Assert
        Assert.Equal(TenantName, result);
    }

    /// <summary>
    ///     Tests the <see cref="ClaimsPrincipalExtensions.GetTenantName(ClaimsPrincipal?)" /> method. Ensures that it
    ///     returns null when the tenant name is not present.
    /// </summary>
    [Fact(DisplayName = "GetTenantName_ShouldReturnNull_WhenTenantNameIsNotPresent")]
    public void GetTenantName_ShouldReturnNull_WhenTenantNameIsNotPresent()
    {
        // Arrange
        ClaimsPrincipal claimsPrincipal = new(new ClaimsIdentity());

        // Act
        string? result = claimsPrincipal.GetTenantName();

        // Assert
        Assert.Null(result);
    }

    /// <summary>
    ///     Tests the <see cref="ClaimsPrincipalExtensions.GetTenantName(ClaimsPrincipal?)" /> method. Ensures that it
    ///     returns null when the ClaimsPrincipal is null.
    /// </summary>
    [Fact(DisplayName = "GetTenantName_ShouldReturnNull_WhenClaimsPrincipalIsNull")]
    public void GetTenantName_ShouldReturnNull_WhenClaimsPrincipalIsNull()
    {
        // Act
        string? result = ClaimsPrincipalExtensions.GetTenantName(null);

        // Assert
        Assert.Null(result);
    }

    /// <summary>
    ///     Tests the <see cref="ClaimsPrincipalExtensions.GetIsImpersonator(ClaimsPrincipal?)" /> method. Ensures that it
    ///     returns true when the impersonator user ID is present.
    /// </summary>
    [Fact(DisplayName = "GetIsImpersonator_ShouldReturnTrue_WhenImpersonatorUserIdIsPresent")]
    public void GetIsImpersonator_ShouldReturnTrue_WhenImpersonatorUserIdIsPresent()
    {
        // Act
        bool result = _claimsPrincipal.GetIsImpersonator();

        // Assert
        Assert.True(result);
    }

    /// <summary>
    ///     Tests the <see cref="ClaimsPrincipalExtensions.GetIsImpersonator(ClaimsPrincipal?)" /> method. Ensures that it
    ///     returns false when the impersonator user ID is not present.
    /// </summary>
    [Fact(DisplayName = "GetIsImpersonator_ShouldReturnFalse_WhenImpersonatorUserIdIsNotPresent")]
    public void GetIsImpersonator_ShouldReturnFalse_WhenImpersonatorUserIdIsNotPresent()
    {
        // Arrange
        ClaimsPrincipal claimsPrincipal = new(new ClaimsIdentity());

        // Act
        bool result = claimsPrincipal.GetIsImpersonator();

        // Assert
        Assert.False(result);
    }

    /// <summary>
    ///     Tests the <see cref="ClaimsPrincipalExtensions.GetIsImpersonator(ClaimsPrincipal?)" /> method. Ensures that it
    ///     returns false when the ClaimsPrincipal is null.
    /// </summary>
    [Fact(DisplayName = "GetIsImpersonator_ShouldReturnFalse_WhenClaimsPrincipalIsNull")]
    public void GetIsImpersonator_ShouldReturnFalse_WhenClaimsPrincipalIsNull()
    {
        // Act
        bool result = ClaimsPrincipalExtensions.GetIsImpersonator(null);

        // Assert
        Assert.False(result);
    }

    /// <summary>
    ///     Tests the <see cref="ClaimsPrincipalExtensions.GetImpersonatorUserId(ClaimsPrincipal?)" /> method. Ensures
    ///     that it returns the impersonator user ID when it is present.
    /// </summary>
    [Fact(DisplayName = "GetImpersonatorUserId_ShouldReturnImpersonatorUserId_WhenImpersonatorUserIdIsPresent")]
    public void GetImpersonatorUserId_ShouldReturnImpersonatorUserId_WhenImpersonatorUserIdIsPresent()
    {
        // Act
        UserId? result = _claimsPrincipal.GetImpersonatorUserId();

        // Assert
        Assert.NotNull(result);
        Assert.Equal(ImpersonatorUserIdGuid, result.Value.Value);
    }

    /// <summary>
    ///     Tests the <see cref="ClaimsPrincipalExtensions.GetImpersonatorUserId(ClaimsPrincipal?)" /> method. Ensures
    ///     that it returns null when the impersonator user ID is not present.
    /// </summary>
    [Fact(DisplayName = "GetImpersonatorUserId_ShouldReturnNull_WhenImpersonatorUserIdIsNotPresent")]
    public void GetImpersonatorUserId_ShouldReturnNull_WhenImpersonatorUserIdIsNotPresent()
    {
        // Arrange
        ClaimsPrincipal claimsPrincipal = new(new ClaimsIdentity());

        // Act
        UserId? result = claimsPrincipal.GetImpersonatorUserId();

        // Assert
        Assert.Null(result);
    }

    /// <summary>
    ///     Tests the <see cref="ClaimsPrincipalExtensions.GetImpersonatorUserId(ClaimsPrincipal?)" /> method. Ensures
    ///     that it returns null when the ClaimsPrincipal is null.
    /// </summary>
    [Fact(DisplayName = "GetImpersonatorUserId_ShouldReturnNull_WhenClaimsPrincipalIsNull")]
    public void GetImpersonatorUserId_ShouldReturnNull_WhenClaimsPrincipalIsNull()
    {
        // Act
        UserId? result = ClaimsPrincipalExtensions.GetImpersonatorUserId(null);

        // Assert
        Assert.Null(result);
    }

    /// <summary>
    ///     Tests the <see cref="ClaimsPrincipalExtensions.GetImpersonatorUserName(ClaimsPrincipal?)" /> method. Ensures
    ///     that it returns the impersonator user name when it is present.
    /// </summary>
    [Fact(DisplayName = "GetImpersonatorUserName_ShouldReturnImpersonatorUserName_WhenImpersonatorUserNameIsPresent")]
    public void GetImpersonatorUserName_ShouldReturnImpersonatorUserName_WhenImpersonatorUserNameIsPresent()
    {
        // Act
        string? result = _claimsPrincipal.GetImpersonatorUserName();

        // Assert
        Assert.Equal(ImpersonatorUserName, result);
    }

    /// <summary>
    ///     Tests the <see cref="ClaimsPrincipalExtensions.GetImpersonatorUserName(ClaimsPrincipal?)" /> method. Ensures
    ///     that it returns null when the impersonator user name is not present.
    /// </summary>
    [Fact(DisplayName = "GetImpersonatorUserName_ShouldReturnNull_WhenImpersonatorUserNameIsNotPresent")]
    public void GetImpersonatorUserName_ShouldReturnNull_WhenImpersonatorUserNameIsNotPresent()
    {
        // Arrange
        ClaimsPrincipal claimsPrincipal = new(new ClaimsIdentity());

        // Act
        string? result = claimsPrincipal.GetImpersonatorUserName();

        // Assert
        Assert.Null(result);
    }

    /// <summary>
    ///     Tests the <see cref="ClaimsPrincipalExtensions.GetImpersonatorUserName(ClaimsPrincipal?)" /> method. Ensures
    ///     that it returns null when the ClaimsPrincipal is null.
    /// </summary>
    [Fact(DisplayName = "GetImpersonatorUserName_ShouldReturnNull_WhenClaimsPrincipalIsNull")]
    public void GetImpersonatorUserName_ShouldReturnNull_WhenClaimsPrincipalIsNull()
    {
        // Act
        string? result = ClaimsPrincipalExtensions.GetImpersonatorUserName(null);

        // Assert
        Assert.Null(result);
    }

    /// <summary>
    ///     Tests the <see cref="ClaimsPrincipalExtensions.GetImpersonatorTenantId(ClaimsPrincipal?)" /> method. Ensures
    ///     that it returns the impersonator tenant ID when it is present.
    /// </summary>
    [Fact(DisplayName = "GetImpersonatorTenantId_ShouldReturnImpersonatorTenantId_WhenImpersonatorTenantIdIsPresent")]
    public void GetImpersonatorTenantId_ShouldReturnImpersonatorTenantId_WhenImpersonatorTenantIdIsPresent()
    {
        // Act
        TenantId? result = _claimsPrincipal.GetImpersonatorTenantId();

        // Assert
        Assert.NotNull(result);
        Assert.Equal(ImpersonatorTenantIdGuid, result.Value.Value);
    }

    /// <summary>
    ///     Tests the <see cref="ClaimsPrincipalExtensions.GetImpersonatorTenantId(ClaimsPrincipal?)" /> method. Ensures
    ///     that it returns null when the impersonator tenant ID is not present.
    /// </summary>
    [Fact(DisplayName = "GetImpersonatorTenantId_ShouldReturnNull_WhenImpersonatorTenantIdIsNotPresent")]
    public void GetImpersonatorTenantId_ShouldReturnNull_WhenImpersonatorTenantIdIsNotPresent()
    {
        // Arrange
        ClaimsPrincipal claimsPrincipal = new(new ClaimsIdentity());

        // Act
        TenantId? result = claimsPrincipal.GetImpersonatorTenantId();

        // Assert
        Assert.Null(result);
    }

    /// <summary>
    ///     Tests the <see cref="ClaimsPrincipalExtensions.GetImpersonatorTenantId(ClaimsPrincipal?)" /> method. Ensures
    ///     that it returns null when the ClaimsPrincipal is null.
    /// </summary>
    [Fact(DisplayName = "GetImpersonatorTenantId_ShouldReturnNull_WhenClaimsPrincipalIsNull")]
    public void GetImpersonatorTenantId_ShouldReturnNull_WhenClaimsPrincipalIsNull()
    {
        // Act
        TenantId? result = ClaimsPrincipalExtensions.GetImpersonatorTenantId(null);

        // Assert
        Assert.Null(result);
    }

    /// <summary>
    ///     Tests the <see cref="ClaimsPrincipalExtensions.GetImpersonatorTenantName(ClaimsPrincipal?)" /> method. Ensures
    ///     that it returns the impersonator tenant name when it is present.
    /// </summary>
    [Fact(
        DisplayName
            = "GetImpersonatorTenantName_ShouldReturnImpersonatorTenantName_WhenImpersonatorTenantNameIsPresent")]
    public void GetImpersonatorTenantName_ShouldReturnImpersonatorTenantName_WhenImpersonatorTenantNameIsPresent()
    {
        // Act
        string? result = _claimsPrincipal.GetImpersonatorTenantName();

        // Assert
        Assert.Equal(ImpersonatorTenantName, result);
    }

    /// <summary>
    ///     Tests the <see cref="ClaimsPrincipalExtensions.GetImpersonatorTenantName(ClaimsPrincipal?)" /> method. Ensures
    ///     that it returns null when the impersonator tenant name is not present.
    /// </summary>
    [Fact(DisplayName = "GetImpersonatorTenantName_ShouldReturnNull_WhenImpersonatorTenantNameIsNotPresent")]
    public void GetImpersonatorTenantName_ShouldReturnNull_WhenImpersonatorTenantNameIsNotPresent()
    {
        // Arrange
        ClaimsPrincipal claimsPrincipal = new(new ClaimsIdentity());

        // Act
        string? result = claimsPrincipal.GetImpersonatorTenantName();

        // Assert
        Assert.Null(result);
    }

    /// <summary>
    ///     Tests the <see cref="ClaimsPrincipalExtensions.GetImpersonatorTenantName(ClaimsPrincipal?)" /> method. Ensures
    ///     that it returns null when the ClaimsPrincipal is null.
    /// </summary>
    [Fact(DisplayName = "GetImpersonatorTenantName_ShouldReturnNull_WhenClaimsPrincipalIsNull")]
    public void GetImpersonatorTenantName_ShouldReturnNull_WhenClaimsPrincipalIsNull()
    {
        // Act
        string? result = ClaimsPrincipalExtensions.GetImpersonatorTenantName(null);

        // Assert
        Assert.Null(result);
    }

    /// <summary>
    ///     Tests the <see cref="ClaimsPrincipalExtensions.GetRoles(ClaimsPrincipal?)" /> method. Ensures that it returns
    ///     the roles when they are present.
    /// </summary>
    [Fact(DisplayName = "GetRoles_ShouldReturnRoles_WhenRolesArePresent")]
    public void GetRoles_ShouldReturnRoles_WhenRolesArePresent()
    {
        // Act
        string[] result = _claimsPrincipal.GetRoles();

        // Assert
        Assert.Equal(
            new[]
            {
                AdminRole,
                UserRole,
            },
            result);
    }

    /// <summary>
    ///     Tests the <see cref="ClaimsPrincipalExtensions.GetRoles(ClaimsPrincipal?)" /> method. Ensures that it returns
    ///     an empty array when roles are not present.
    /// </summary>
    [Fact(DisplayName = "GetRoles_ShouldReturnEmptyArray_WhenRolesAreNotPresent")]
    public void GetRoles_ShouldReturnEmptyArray_WhenRolesAreNotPresent()
    {
        // Arrange
        ClaimsPrincipal claimsPrincipal = new(new ClaimsIdentity());

        // Act
        string[] result = claimsPrincipal.GetRoles();

        // Assert
        Assert.Empty(result);
    }

    /// <summary>
    ///     Tests the <see cref="ClaimsPrincipalExtensions.GetRoles(ClaimsPrincipal?)" /> method. Ensures that it returns
    ///     an empty array when the ClaimsPrincipal is null.
    /// </summary>
    [Fact(DisplayName = "GetRoles_ShouldReturnEmptyArray_WhenClaimsPrincipalIsNull")]
    public void GetRoles_ShouldReturnEmptyArray_WhenClaimsPrincipalIsNull()
    {
        // Act
        string[] result = ClaimsPrincipalExtensions.GetRoles(null);

        // Assert
        Assert.Empty(result);
    }

    /// <summary>
    ///     Tests the <see cref="ClaimsPrincipalExtensions.GetExpirationTime(ClaimsPrincipal?)" /> method. Ensures that it
    ///     returns the expiration time when it is present.
    /// </summary>
    [Fact(DisplayName = "GetExpirationTime_ShouldReturnExpirationTime_WhenPresent")]
    public void GetExpirationTime_ShouldReturnExpirationTime_WhenPresent()
    {
        // Arrange
        long expirationUnixTime = 1735689600; // 2025-01-01 00:00:00 UTC
        List<Claim> claims =
        [
            new(
                GachnangClaimTypes.ExpirationTime,
                expirationUnixTime.ToString(CultureInfo.InvariantCulture)),
        ];
        ClaimsPrincipal claimsPrincipal = new(new ClaimsIdentity(claims));

        // Act
        DateTimeOffset? result = claimsPrincipal.GetExpirationTime();

        // Assert
        Assert.NotNull(result);
        Assert.Equal(DateTimeOffset.FromUnixTimeSeconds(expirationUnixTime), result.Value);
    }

    /// <summary>
    ///     Tests the <see cref="ClaimsPrincipalExtensions.GetExpirationTime(ClaimsPrincipal?)" /> method. Ensures that it
    ///     returns null when the expiration time is not present.
    /// </summary>
    [Fact(DisplayName = "GetExpirationTime_ShouldReturnNull_WhenNotPresent")]
    public void GetExpirationTime_ShouldReturnNull_WhenNotPresent()
    {
        // Arrange
        ClaimsPrincipal claimsPrincipal = new(new ClaimsIdentity());

        // Act
        DateTimeOffset? result = claimsPrincipal.GetExpirationTime();

        // Assert
        Assert.Null(result);
    }

    /// <summary>
    ///     Tests the <see cref="ClaimsPrincipalExtensions.GetExpirationTime(ClaimsPrincipal?)" /> method. Ensures that it
    ///     returns null when the ClaimsPrincipal is null.
    /// </summary>
    [Fact(DisplayName = "GetExpirationTime_ShouldReturnNull_WhenClaimsPrincipalIsNull")]
    public void GetExpirationTime_ShouldReturnNull_WhenClaimsPrincipalIsNull()
    {
        // Act
        DateTimeOffset? result = ClaimsPrincipalExtensions.GetExpirationTime(null);

        // Assert
        Assert.Null(result);
    }

    /// <summary>
    ///     Tests the <see cref="ClaimsPrincipalExtensions.GetExpirationTime(ClaimsPrincipal?)" /> method. Ensures that it
    ///     returns null when the claim value is not a numeric date.
    /// </summary>
    [Fact(DisplayName = "GetExpirationTime_ShouldReturnNull_WhenValueIsInvalid")]
    public void GetExpirationTime_ShouldReturnNull_WhenValueIsInvalid()
    {
        // Arrange
        List<Claim> claims =
        [
            new(GachnangClaimTypes.ExpirationTime, "not-a-numeric-date"),
        ];
        ClaimsPrincipal claimsPrincipal = new(new ClaimsIdentity(claims));

        // Act
        DateTimeOffset? result = claimsPrincipal.GetExpirationTime();

        // Assert
        Assert.Null(result);
    }

    /// <summary>
    ///     Tests the <see cref="ClaimsPrincipalExtensions.GetIssuedAt(ClaimsPrincipal?)" /> method. Ensures that it
    ///     returns the issued at time when it is present.
    /// </summary>
    [Fact(DisplayName = "GetIssuedAt_ShouldReturnIssuedAt_WhenPresent")]
    public void GetIssuedAt_ShouldReturnIssuedAt_WhenPresent()
    {
        // Arrange
        long issuedAtUnixTime = 1735603200; // 2024-12-31 00:00:00 UTC
        List<Claim> claims =
        [
            new(
                GachnangClaimTypes.IssuedAt,
                issuedAtUnixTime.ToString(CultureInfo.InvariantCulture)),
        ];
        ClaimsPrincipal claimsPrincipal = new(new ClaimsIdentity(claims));

        // Act
        DateTimeOffset? result = claimsPrincipal.GetIssuedAt();

        // Assert
        Assert.NotNull(result);
        Assert.Equal(DateTimeOffset.FromUnixTimeSeconds(issuedAtUnixTime), result.Value);
    }

    /// <summary>
    ///     Tests the <see cref="ClaimsPrincipalExtensions.GetIssuedAt(ClaimsPrincipal?)" /> method. Ensures that it
    ///     returns null when the issued at time is not present.
    /// </summary>
    [Fact(DisplayName = "GetIssuedAt_ShouldReturnNull_WhenNotPresent")]
    public void GetIssuedAt_ShouldReturnNull_WhenNotPresent()
    {
        // Arrange
        ClaimsPrincipal claimsPrincipal = new(new ClaimsIdentity());

        // Act
        DateTimeOffset? result = claimsPrincipal.GetIssuedAt();

        // Assert
        Assert.Null(result);
    }

    /// <summary>
    ///     Tests the <see cref="ClaimsPrincipalExtensions.GetIssuedAt(ClaimsPrincipal?)" /> method. Ensures that it
    ///     returns null when the ClaimsPrincipal is null.
    /// </summary>
    [Fact(DisplayName = "GetIssuedAt_ShouldReturnNull_WhenClaimsPrincipalIsNull")]
    public void GetIssuedAt_ShouldReturnNull_WhenClaimsPrincipalIsNull()
    {
        // Act
        DateTimeOffset? result = ClaimsPrincipalExtensions.GetIssuedAt(null);

        // Assert
        Assert.Null(result);
    }

    /// <summary>
    ///     Tests the <see cref="ClaimsPrincipalExtensions.GetIssuedAt(ClaimsPrincipal?)" /> method. Ensures that it
    ///     returns null when the claim value is not a numeric date.
    /// </summary>
    [Fact(DisplayName = "GetIssuedAt_ShouldReturnNull_WhenValueIsInvalid")]
    public void GetIssuedAt_ShouldReturnNull_WhenValueIsInvalid()
    {
        // Arrange
        List<Claim> claims =
        [
            new(GachnangClaimTypes.IssuedAt, "not-a-numeric-date"),
        ];
        ClaimsPrincipal claimsPrincipal = new(new ClaimsIdentity(claims));

        // Act
        DateTimeOffset? result = claimsPrincipal.GetIssuedAt();

        // Assert
        Assert.Null(result);
    }

    /// <summary>
    ///     Tests the <see cref="ClaimsPrincipalExtensions.GetNotBefore(ClaimsPrincipal?)" /> method. Ensures that it
    ///     returns the not before time when it is present.
    /// </summary>
    [Fact(DisplayName = "GetNotBefore_ShouldReturnNotBefore_WhenPresent")]
    public void GetNotBefore_ShouldReturnNotBefore_WhenPresent()
    {
        // Arrange
        long notBeforeUnixTime = 1735516800; // 2024-12-30 00:00:00 UTC
        List<Claim> claims =
        [
            new(
                GachnangClaimTypes.NotBefore,
                notBeforeUnixTime.ToString(CultureInfo.InvariantCulture)),
        ];
        ClaimsPrincipal claimsPrincipal = new(new ClaimsIdentity(claims));

        // Act
        DateTimeOffset? result = claimsPrincipal.GetNotBefore();

        // Assert
        Assert.NotNull(result);
        Assert.Equal(DateTimeOffset.FromUnixTimeSeconds(notBeforeUnixTime), result.Value);
    }

    /// <summary>
    ///     Tests the <see cref="ClaimsPrincipalExtensions.GetNotBefore(ClaimsPrincipal?)" /> method. Ensures that it
    ///     returns null when the not before time is not present.
    /// </summary>
    [Fact(DisplayName = "GetNotBefore_ShouldReturnNull_WhenNotPresent")]
    public void GetNotBefore_ShouldReturnNull_WhenNotPresent()
    {
        // Arrange
        ClaimsPrincipal claimsPrincipal = new(new ClaimsIdentity());

        // Act
        DateTimeOffset? result = claimsPrincipal.GetNotBefore();

        // Assert
        Assert.Null(result);
    }

    /// <summary>
    ///     Tests the <see cref="ClaimsPrincipalExtensions.GetNotBefore(ClaimsPrincipal?)" /> method. Ensures that it
    ///     returns null when the ClaimsPrincipal is null.
    /// </summary>
    [Fact(DisplayName = "GetNotBefore_ShouldReturnNull_WhenClaimsPrincipalIsNull")]
    public void GetNotBefore_ShouldReturnNull_WhenClaimsPrincipalIsNull()
    {
        // Act
        DateTimeOffset? result = ClaimsPrincipalExtensions.GetNotBefore(null);

        // Assert
        Assert.Null(result);
    }

    /// <summary>
    ///     Tests the <see cref="ClaimsPrincipalExtensions.GetNotBefore(ClaimsPrincipal?)" /> method. Ensures that it
    ///     returns null when the claim value is not a numeric date.
    /// </summary>
    [Fact(DisplayName = "GetNotBefore_ShouldReturnNull_WhenValueIsInvalid")]
    public void GetNotBefore_ShouldReturnNull_WhenValueIsInvalid()
    {
        // Arrange
        List<Claim> claims =
        [
            new(GachnangClaimTypes.NotBefore, "not-a-numeric-date"),
        ];
        ClaimsPrincipal claimsPrincipal = new(new ClaimsIdentity(claims));

        // Act
        DateTimeOffset? result = claimsPrincipal.GetNotBefore();

        // Assert
        Assert.Null(result);
    }

    /// <summary>
    ///     Tests the <see cref="ClaimsPrincipalExtensions.GetJwtId(ClaimsPrincipal?)" /> method. Ensures that it
    ///     returns the JWT ID when it is present.
    /// </summary>
    [Fact(DisplayName = "GetJwtId_ShouldReturnJwtId_WhenPresent")]
    public void GetJwtId_ShouldReturnJwtId_WhenPresent()
    {
        // Arrange
        const string jwtId = "abc123def456";
        List<Claim> claims =
        [
            new(GachnangClaimTypes.JwtId, jwtId),
        ];
        ClaimsPrincipal claimsPrincipal = new(new ClaimsIdentity(claims));

        // Act
        string? result = claimsPrincipal.GetJwtId();

        // Assert
        Assert.NotNull(result);
        Assert.Equal(jwtId, result);
    }

    /// <summary>
    ///     Tests the <see cref="ClaimsPrincipalExtensions.GetJwtId(ClaimsPrincipal?)" /> method. Ensures that it
    ///     returns null when the JWT ID is not present.
    /// </summary>
    [Fact(DisplayName = "GetJwtId_ShouldReturnNull_WhenNotPresent")]
    public void GetJwtId_ShouldReturnNull_WhenNotPresent()
    {
        // Arrange
        ClaimsPrincipal claimsPrincipal = new(new ClaimsIdentity());

        // Act
        string? result = claimsPrincipal.GetJwtId();

        // Assert
        Assert.Null(result);
    }

    /// <summary>
    ///     Tests the <see cref="ClaimsPrincipalExtensions.GetJwtId(ClaimsPrincipal?)" /> method. Ensures that it
    ///     returns null when the ClaimsPrincipal is null.
    /// </summary>
    [Fact(DisplayName = "GetJwtId_ShouldReturnNull_WhenClaimsPrincipalIsNull")]
    public void GetJwtId_ShouldReturnNull_WhenClaimsPrincipalIsNull()
    {
        // Act
        string? result = ClaimsPrincipalExtensions.GetJwtId(null);

        // Assert
        Assert.Null(result);
    }
}
