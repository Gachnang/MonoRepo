using System.Net;
using System.Text;
using Microsoft.Extensions.DependencyInjection;
using Gachnang.Auth.AuthRoles;
using Gachnang.Auth.AuthTenants;
using Gachnang.Auth.AuthUsers;
using Gachnang.Core;
using Gachnang.Core.Pagination;
using Gachnang.Core.Problems;
using Gachnang.Core.StronglyTypedIds;
using Gachnang.Core.Types;

namespace Gachnang.Auth.Integration.AuthUsers;

/// <summary>Tests that the AuthUsers feature is reachable over http through the generated endpoints.</summary>
public sealed class AuthUserApiEndpointsTests : IDisposable
{
    private readonly TestServerHost _host;
    private readonly FakeAuthUserService _service = new();

    /// <summary>Initializes a new instance of the <see cref="AuthUserApiEndpointsTests" /> class.</summary>
    public AuthUserApiEndpointsTests()
    {
        _host = new(
            services =>
            {
                services.AddSingleton<IAuthUserServicePrivate>(_service);
                services.AddScoped<IAuthUserServiceApiEndpoints, AuthUserApiEndpoints>();
                services.AddGachnangCoreApi();
                services.AddGachnangAuthApplicationContractPrivate();
            },
            app =>
            {
                app.UseGachnangCoreApi();
                app.MapGachnangAuthApi();
            });
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _host.Dispose();
    }

    /// <summary>Gets the current user over http and answers a matching ETag with 304.</summary>
    [Fact]
    public async Task GetCurrentUser_Returns200_And_Responds304_On_MatchingEtag()
    {
        _service.User = new AuthUserDto { UserName = "john" };

        HttpResponseMessage response = await _host.HttpClient.GetAsync("/api/private/v1/users/current");
        string body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("\"userName\":\"john\"", body, StringComparison.Ordinal);
        Assert.Contains("john", body, StringComparison.Ordinal);

        string etag = Assert.Single(response.Headers.GetValues("ETag"));
        _host.HttpClient.DefaultRequestHeaders.TryAddWithoutValidation("If-None-Match", etag);

        HttpResponseMessage notModified = await _host.HttpClient.GetAsync("/api/private/v1/users/current");
        Assert.Equal(HttpStatusCode.NotModified, notModified.StatusCode);
    }

    /// <summary>Resolves the route id parameter and maps a faulted result to problem details.</summary>
    [Fact]
    public async Task GetAuthUserById_BindsRouteId_And_ReturnsProblemDetails()
    {
        HttpResponseMessage response = await _host.HttpClient.GetAsync($"/api/private/v1/users/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    /// <summary>Creates a user over http and binds the json body.</summary>
    [Fact]
    public async Task CreateAuthUser_BindsBody_And_Returns201()
    {
        _service.User = new AuthUserDto { UserName = "jane" };

        HttpResponseMessage response = await _host.HttpClient.PostAsync(
            "/api/private/v1/users",
            new StringContent("{\"UserName\":\"jane\"}", Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Contains("jane", await response.Content.ReadAsStringAsync(), StringComparison.Ordinal);
        Assert.Equal("jane", _service.LastCreate?.UserName);
    }

    /// <summary>Binds the simple query parameter and the optional nullable route-less id.</summary>
    [Fact]
    public async Task ExistsAuthUserWithName_BindsQuery()
    {
        _service.Flag = true;

        HttpResponseMessage response =
            await _host.HttpClient.GetAsync("/api/private/v1/users/exists-user-with-name?userName=alice");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("true", await response.Content.ReadAsStringAsync());
        Assert.Equal("alice", _service.LastExistsName?.UserName);
    }

    /// <summary>Maps the public audience route segment and binds the multipart-free json body.</summary>
    [Fact]
    public async Task ChangeOwnPassword_IsMappedOnPublicAudienceRoute_And_BindsBody()
    {
        _service.Flag = true;

        HttpResponseMessage response = await _host.HttpClient.PutAsync(
            "/api/public/v1/users/current/password",
            new StringContent(
                "{\"CurrentPassword\":\"old\",\"NewPassword\":\"new\"}",
                Encoding.UTF8,
                "application/json"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("true", await response.Content.ReadAsStringAsync());
        Assert.Equal(("old", "new"), _service.LastChange);
    }

    /// <summary>The two factor provider and token bind from the json body, never from the query string.</summary>
    [Fact]
    public async Task VerifyOwnTwoFactorToken_BindsBody()
    {
        _service.Flag = true;

        HttpResponseMessage response = await _host.HttpClient.PostAsync(
            "/api/public/v1/users/current/two-factor/verification",
            new StringContent("{\"Provider\":\"Email\",\"Token\":\"123456\"}", Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(("Email", "123456"), _service.LastVerify);
    }

    /// <summary>The toggle state and the step up password bind from the json body.</summary>
    [Fact]
    public async Task SetOwnTwoFactorEnabled_BindsBody()
    {
        _service.User = new AuthUserDto { UserName = "john" };

        HttpResponseMessage response = await _host.HttpClient.PutAsync(
            "/api/public/v1/users/current/two-factor",
            new StringContent(
                "{\"Enabled\":false,\"CurrentPassword\":\"secret\"}",
                Encoding.UTF8,
                "application/json"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(_service.LastToggle);
        Assert.False(_service.LastToggle!.Enabled);
        Assert.Equal("secret", _service.LastToggle.CurrentPassword);
    }

    /// <summary>Sending a password reset token is an anonymous end user flow and has to answer on public.</summary>
    [Fact]
    public async Task SendPasswordResetToken_IsReachableOnPublicAudience()
    {
        _service.Flag = true;

        HttpResponseMessage response = await _host.HttpClient.PostAsync(
            $"/api/public/v1/users/{Guid.NewGuid()}/password-reset-token",
            null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("true", await response.Content.ReadAsStringAsync());
    }

    /// <summary>User management is a private administration flow and stays invisible on public.</summary>
    [Fact]
    public async Task GetAuthUsers_IsNotFoundOnPublicAudience()
    {
        _service.Users = new(new PagedResult<AuthUserDto>(0, []));

        HttpResponseMessage privateResponse = await _host.HttpClient.GetAsync("/api/private/v1/users");
        HttpResponseMessage publicResponse = await _host.HttpClient.GetAsync("/api/public/v1/users");

        Assert.Equal(HttpStatusCode.OK, privateResponse.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, publicResponse.StatusCode);
    }

    private sealed class FakeAuthUserService : IAuthUserServicePrivate
    {
        public readonly Result<long?, Problem> Token = new(42L);
        public Result<bool, Problem> Flag = new(NotFoundProblem.Instance);
        public (string CurrentPassword, string NewPassword)? LastChange;
        public AuthUserCreateDto? LastCreate;
        public (string UserName, UserId? Excluded)? LastExistsName;
        public (string Provider, string Token)? LastVerify;
        public AuthUserTwoFactorToggleDto? LastToggle;
        public Result<PagedResult<AuthUserDto>, Problem> Users = new(NotFoundProblem.Instance);
        public Result<AuthUserDto, Problem> User = new(NotFoundProblem.Instance);

        public Task<Result<AuthUserDto, Problem>> GetCurrentUserAsync(CancellationToken cancellationToken = default)
        {
            return Task.FromResult(User);
        }

        public Task<Result<IReadOnlyList<AuthRoleDto>, Problem>> GetCurrentUserRolesAsync(
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(new Result<IReadOnlyList<AuthRoleDto>, Problem>(NotFoundProblem.Instance));
        }

        public Task<Result<bool, Problem>> ChangeOwnPasswordAsync(
            string currentPassword,
            string newPassword,
            CancellationToken cancellationToken = default)
        {
            LastChange = (currentPassword, newPassword);
            return Task.FromResult(Flag);
        }

        public Task<Result<AuthUserDto, Problem>> SetOwnTwoFactorEnabledAsync(
            AuthUserTwoFactorToggleDto dto,
            CancellationToken cancellationToken = default)
        {
            LastToggle = dto;
            return Task.FromResult(User);
        }

        public Task<Result<bool, Problem>> VerifyOwnTwoFactorTokenAsync(
            string provider,
            string token,
            CancellationToken cancellationToken = default)
        {
            LastVerify = (provider, token);
            return Task.FromResult(Flag);
        }

        public Task<Result<AuthUserDto, Problem>> UpdateAuthUserAsync(
            UserId userId,
            AuthUserUpdateDto authUserUpdateDto,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(User);
        }

        public Task<Result<AuthUserDto, Problem>> CreateAuthUserAsync(
            AuthUserCreateDto authUserCreateDto,
            CancellationToken cancellationToken = default)
        {
            LastCreate = authUserCreateDto;
            return Task.FromResult(User);
        }

        public Task<Result<AuthUserDto, Problem>> DeleteAuthUserAsync(
            UserId userId,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(User);
        }

        public Task<Result<AuthUserDto, Problem>> GetAuthUserByIdAsync(
            UserId userId,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(User);
        }

        public Task<Result<PagedResult<AuthUserDto>, Problem>> GetAuthUsersAsync(
            AuthUserRequest request,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(Users);
        }

        public Task<Result<bool, Problem>> ExistsAuthUserWithNameAsync(
            string userName,
            UserId? excludedUserId = null,
            CancellationToken cancellationToken = default)
        {
            LastExistsName = (userName, excludedUserId);
            return Task.FromResult(Flag);
        }

        public Task<Result<bool, Problem>> ExistsAuthUserWithEmailAsync(
            string email,
            UserId? excludedUserId = null,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(Flag);
        }

        public Task<Result<bool, Problem>> SendPasswordResetTokenAsync(
            UserId userId,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(Flag);
        }

        public Task<Result<AuthUserWithRolesDto, Problem>> AddAuthUserToRoleAsync(
            UserId userId,
            AuthRoleId authRoleId,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(new Result<AuthUserWithRolesDto, Problem>(NotFoundProblem.Instance));
        }

        public Task<Result<AuthUserWithRolesDto, Problem>> RemoveAuthUserFromRoleAsync(
            UserId userId,
            AuthRoleId authRoleId,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(new Result<AuthUserWithRolesDto, Problem>(NotFoundProblem.Instance));
        }

        public Task<Result<AuthUserWithRolesDto, Problem>> GetAuthUserWithRolesByIdAsync(
            UserId userId,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(new Result<AuthUserWithRolesDto, Problem>(NotFoundProblem.Instance));
        }

        public Task<Result<PagedResult<AuthUserWithRolesDto>, Problem>> GetAuthUserWithRolesAsync(
            AuthUserRequest request,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(new Result<PagedResult<AuthUserWithRolesDto>, Problem>(NotFoundProblem.Instance));
        }

        public Task<Result<long?, Problem>> GetMaxConcurrencyTokenUsersAsync(
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(Token);
        }

        public Task<Result<bool, Problem>> ResetPasswordAsync(
            string email,
            string token,
            string newPassword,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(Flag);
        }

        public Task<Result<AuthUserDto, Problem>> ConfirmEmailAsync(
            UserId userId,
            string token,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(User);
        }

        public Task<Result<bool, Problem>> SendEmailConfirmationTokenAsync(
            UserId userId,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(Flag);
        }

        public Task<Result<AuthUserDto, Problem>> SetLockoutEnabledAsync(
            UserId userId,
            bool enabled,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(User);
        }

        public Task<Result<AuthUserDto, Problem>> ResetLockoutAsync(
            UserId userId,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(User);
        }

        public Task<Result<IReadOnlyList<string>, Problem>> GetValidTwoFactorProvidersAsync(
            UserId userId,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(new Result<IReadOnlyList<string>, Problem>(NotFoundProblem.Instance));
        }

        public Task<Result<AuthUserDto, Problem>> SetTwoFactorEnabledAsync(
            UserId userId,
            bool enabled,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(User);
        }

        public Task<Result<AuthUserDto, Problem>> AddAuthUserToTenantAsync(
            UserId userId,
            TenantId tenantId,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(User);
        }

        public Task<Result<AuthUserDto, Problem>> RemoveAuthUserFromTenantAsync(
            UserId userId,
            TenantId tenantId,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(User);
        }

        public Task<Result<IReadOnlyList<AuthTenantDto>, Problem>> GetAuthUserTenantsAsync(
            UserId userId,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(new Result<IReadOnlyList<AuthTenantDto>, Problem>(NotFoundProblem.Instance));
        }

        public Task<Result<AuthUserDto, Problem>> AddAuthRoleToAuthUserInTenantAsync(
            UserId userId,
            TenantId tenantId,
            AuthRoleId authRoleId,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(User);
        }

        public Task<Result<AuthUserDto, Problem>> RemoveAuthRoleFromAuthUserInTenantAsync(
            UserId userId,
            TenantId tenantId,
            AuthRoleId authRoleId,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(User);
        }

        public Task<Result<AuthUserDto, Problem>> SetUserClaimAsync(
            UserId userId,
            ClaimDto claim,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(User);
        }

        public Task<Result<AuthUserDto, Problem>> RemoveUserClaimAsync(
            UserId userId,
            ClaimDto claim,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(User);
        }
    }
}
