using System.Net;
using System.Text;
using Gachnang.Auth.AuthRights;
using Gachnang.Auth.AuthRoles;
using Gachnang.Core;
using Gachnang.Core.Problems;
using Gachnang.Core.Types;
using Microsoft.Extensions.DependencyInjection;

namespace Gachnang.Auth.Integration.AuthRoles;

/// <summary>
///     Tests that assigning a right to a role is only reachable through the state-changing verbs and that the batch
///     mapping read binds its role names from the query string and caches under the mapping concurrency token.
/// </summary>
public sealed class AuthRoleRightEndpointsTests : IDisposable
{
    private static readonly string[] BatchRoleNames = ["admin", "editor"];

    private readonly TestServerHost _host;
    private readonly FakeAuthRoleRightService _service = new();

    /// <summary>Initializes a new instance of the <see cref="AuthRoleRightEndpointsTests" /> class.</summary>
    public AuthRoleRightEndpointsTests()
    {
        _host = new(
            services =>
            {
                services.AddSingleton<IAuthRoleRightServicePrivate>(_service);
                services.AddScoped<IAuthRoleRightServicePrivateEndpoints, AuthRoleRightEndpoints>();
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

    /// <summary>Assigning a right changes state, so the shared route answers only on POST and never on GET.</summary>
    [Fact]
    public async Task AddAuthRightToAuthRole_Is_posted_and_not_reachable_by_get()
    {
        AuthRoleId roleId = AuthRoleId.New();
        AuthRightId rightId = AuthRightId.New();

        HttpResponseMessage notAllowed
            = await _host.HttpClient.GetAsync($"/api/private/auth/role-rights/{roleId}/{rightId}");
        Assert.Equal(HttpStatusCode.MethodNotAllowed, notAllowed.StatusCode);

        HttpResponseMessage response = await _host.HttpClient.PostAsync(
            $"/api/private/auth/role-rights/{roleId}/{rightId}",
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

        HttpResponseMessage response
            = await _host.HttpClient.DeleteAsync($"/api/private/auth/role-rights/{roleId}/{rightId}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        string body = await response.Content.ReadAsStringAsync();
        Assert.Contains($"{roleId.Value:D}", body, StringComparison.Ordinal);
        Assert.Contains($"{rightId.Value:D}", body, StringComparison.Ordinal);
        Assert.Equal((roleId, rightId), _service.LastRemove);
    }

    /// <summary>The batch read takes several role names, so it gets them as repeated query keys.</summary>
    [Fact]
    public async Task GetAuthRightMappingsByRoleNames_Binds_the_role_names_from_the_query_string()
    {
        HttpResponseMessage response = await _host.HttpClient.GetAsync(
            "/api/private/auth/rights/by-role-names?authRoleNames=admin&authRoleNames=editor");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(BatchRoleNames, _service.LastMappingsByRoleNames);

        string body = await response.Content.ReadAsStringAsync();
        Assert.Contains("\"admin\"", body, StringComparison.Ordinal);
        Assert.Contains("\"editor\"", body, StringComparison.Ordinal);
    }

    /// <summary>The read is cacheable, so it answers with an ETag and with nothing on a matching one.</summary>
    [Fact]
    public async Task GetAuthRightMappingsByRoleNames_Answers_not_modified_for_a_matching_etag()
    {
        const string request = "/api/private/auth/rights/by-role-names?authRoleNames=admin&authRoleNames=editor";

        HttpResponseMessage response = await _host.HttpClient.GetAsync(request);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        string etag = Assert.Single(response.Headers.NonValidated["ETag"]);

        using HttpRequestMessage conditional = new(HttpMethod.Get, request);
        conditional.Headers.TryAddWithoutValidation("If-None-Match", etag);
        HttpResponseMessage notModified = await _host.HttpClient.SendAsync(conditional);

        Assert.Equal(HttpStatusCode.NotModified, notModified.StatusCode);
        Assert.Equal(string.Empty, await notModified.Content.ReadAsStringAsync());

        _service.MappingToken = 8;
        using HttpRequestMessage changed = new(HttpMethod.Get, request);
        changed.Headers.TryAddWithoutValidation("If-None-Match", etag);
        Assert.Equal(HttpStatusCode.OK, (await _host.HttpClient.SendAsync(changed)).StatusCode);
    }

    private sealed class FakeAuthRoleRightService : IAuthRoleRightServicePrivate
    {
        public (AuthRoleId RoleId, AuthRightId RightId)? LastAdd;
        public string[]? LastMappingsByRoleNames;
        public (AuthRoleId RoleId, AuthRightId RightId)? LastRemove;
        public long? MappingToken;

        public Task<Result<AuthRoleRightDto, Problem>> AddAuthRightToAuthRoleAsync(
            AuthRoleId authRoleId,
            AuthRightId authRightId,
            CancellationToken cancellationToken = default)
        {
            LastAdd = (authRoleId, authRightId);
            return Task.FromResult(
                new Result<AuthRoleRightDto, Problem>(
                    new AuthRoleRightDto { AuthRoleId = authRoleId, AuthRightId = authRightId }));
        }

        public Task<Result<AuthRoleRightDto, Problem>> RemoveAuthRightFromAuthRoleAsync(
            AuthRoleId authRoleId,
            AuthRightId authRightId,
            CancellationToken cancellationToken = default)
        {
            LastRemove = (authRoleId, authRightId);
            return Task.FromResult(
                new Result<AuthRoleRightDto, Problem>(
                    new AuthRoleRightDto { AuthRoleId = authRoleId, AuthRightId = authRightId }));
        }

        public Task<Result<IReadOnlyList<AuthRoleRightDto>, Problem>> GetAuthRightsByRoleIdAsync(
            AuthRoleId authRoleId,
            CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        public Task<Result<IReadOnlyDictionary<string, IReadOnlyList<AuthRightDto>>, Problem>>
            GetAuthRightMappingsByRoleNamesAsync(string[] authRoleNames, CancellationToken cancellationToken = default)
        {
            LastMappingsByRoleNames = authRoleNames;
            IReadOnlyDictionary<string, IReadOnlyList<AuthRightDto>> mappings = authRoleNames.ToDictionary(
                static name => name,
                static _ => (IReadOnlyList<AuthRightDto>)[],
                StringComparer.Ordinal);
            return Task.FromResult(
                new Result<IReadOnlyDictionary<string, IReadOnlyList<AuthRightDto>>, Problem>(mappings));
        }

        public Task<Result<IReadOnlyList<AuthRightDto>, Problem>> GetAuthRightMappingsByRoleNameAsync(
            string authRoleName,
            CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        public Task<Result<AuthRoleRightComposition, Problem>> GetAuthRightCompositionsByRoleIdAsync(
            AuthRoleId authRoleId,
            CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        public Task<Result<long?, Problem>> GetMaxConcurrencyTokenRoleRightMappingAsync(
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult<Result<long?, Problem>>(MappingToken);
        }

        public Task<Result<long?, Problem>> GetMaxConcurrencyTokenRoleRightsAsync(
            CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }
    }
}
