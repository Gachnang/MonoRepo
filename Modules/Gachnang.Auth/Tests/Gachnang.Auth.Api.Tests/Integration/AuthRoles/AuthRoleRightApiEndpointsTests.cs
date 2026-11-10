using System.Net;
using System.Text;
using Microsoft.Extensions.DependencyInjection;
using Gachnang.Auth.AuthRights;
using Gachnang.Auth.AuthRoles;
using Gachnang.Core;
using Gachnang.Core.Problems;
using Gachnang.Core.Types;

namespace Gachnang.Auth.Integration.AuthRoles;

/// <summary>Tests that assigning a right to a role is only reachable through the state-changing verbs.</summary>
public sealed class AuthRoleRightApiEndpointsTests : IDisposable
{
    private readonly FakeAuthRoleRightService _service = new();
    private readonly TestServerHost _host;

    /// <summary>Initializes a new instance of the <see cref="AuthRoleRightApiEndpointsTests" /> class.</summary>
    public AuthRoleRightApiEndpointsTests()
    {
        _host = new TestServerHost(
            services =>
            {
                services.AddSingleton<IAuthRoleRightServicePrivate>(_service);
                services.AddScoped<IAuthRoleRightServiceApiEndpoints, AuthRoleRightApiEndpoints>();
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
    public void Dispose() => _host.Dispose();

    /// <summary>Assigning a right changes state, so the shared route answers only on POST and never on GET.</summary>
    [Fact]
    public async Task AddAuthRightToAuthRole_Is_posted_and_not_reachable_by_get()
    {
        AuthRoleId roleId = AuthRoleId.New();
        AuthRightId rightId = AuthRightId.New();

        HttpResponseMessage notAllowed =
            await _host.HttpClient.GetAsync($"/api/private/v1/role-rights/{roleId}/{rightId}");
        Assert.Equal(HttpStatusCode.MethodNotAllowed, notAllowed.StatusCode);

        HttpResponseMessage response = await _host.HttpClient.PostAsync(
            $"/api/private/v1/role-rights/{roleId}/{rightId}",
            new StringContent("{}", Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        string body = await response.Content.ReadAsStringAsync();
        Assert.Contains($"{roleId.Value:D}", body, StringComparison.Ordinal);
        Assert.Contains($"{rightId.Value:D}", body, StringComparison.Ordinal);
        Assert.Equal((roleId, rightId), _service.LastAdd);
    }

    /// <summary>Removing a right changes state, so the shared route answers on DELETE.</summary>
    [Fact]
    public async Task RemoveAuthRightFromAuthRole_Is_deleted()
    {
        AuthRoleId roleId = AuthRoleId.New();
        AuthRightId rightId = AuthRightId.New();

        HttpResponseMessage response =
            await _host.HttpClient.DeleteAsync($"/api/private/v1/role-rights/{roleId}/{rightId}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        string body = await response.Content.ReadAsStringAsync();
        Assert.Contains($"{roleId.Value:D}", body, StringComparison.Ordinal);
        Assert.Contains($"{rightId.Value:D}", body, StringComparison.Ordinal);
        Assert.Equal((roleId, rightId), _service.LastRemove);
    }

    private sealed class FakeAuthRoleRightService : IAuthRoleRightServicePrivate
    {
        public (AuthRoleId RoleId, AuthRightId RightId)? LastAdd;
        public (AuthRoleId RoleId, AuthRightId RightId)? LastRemove;

        public Task<Result<AuthRoleRightDto, Problem>> AddAuthRightToAuthRoleAsync(AuthRoleId authRoleId,
            AuthRightId authRightId, CancellationToken cancellationToken = default)
        {
            LastAdd = (authRoleId, authRightId);
            return Task.FromResult(
                new Result<AuthRoleRightDto, Problem>(
                    new AuthRoleRightDto { AuthRoleId = authRoleId, AuthRightId = authRightId }));
        }

        public Task<Result<AuthRoleRightDto, Problem>> RemoveAuthRightFromAuthRoleAsync(AuthRoleId authRoleId,
            AuthRightId authRightId, CancellationToken cancellationToken = default)
        {
            LastRemove = (authRoleId, authRightId);
            return Task.FromResult(
                new Result<AuthRoleRightDto, Problem>(
                    new AuthRoleRightDto { AuthRoleId = authRoleId, AuthRightId = authRightId }));
        }

        public Task<Result<IReadOnlyList<AuthRoleRightDto>, Problem>> GetAuthRightsByRoleIdAsync(AuthRoleId authRoleId,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<Result<IReadOnlyDictionary<string, IReadOnlyList<AuthRightDto>>, Problem>>
            GetAuthRightsByRoleNamesAsync(IReadOnlyList<string> authRoleNames,
                CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<Result<IReadOnlyList<AuthRightDto>, Problem>> GetAuthRightMappingsByRoleNameAsync(
            string authRoleName, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<Result<AuthRoleRightComposition, Problem>> GetAuthRightCompositionsByRoleIdAsync(
            AuthRoleId authRoleId, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<Result<long?, Problem>> GetMaxConcurrencyTokenRoleRightMappingAsync(
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<Result<long?, Problem>> GetMaxConcurrencyTokenRoleRightsAsync(
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }
}