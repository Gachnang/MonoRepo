using System.Net;
using Gachnang.Auth.AuthTenants;
using Gachnang.Core;
using Gachnang.Core.Pagination;
using Gachnang.Core.Problems;
using Gachnang.Core.StronglyTypedIds;
using Gachnang.Core.Types;
using Microsoft.Extensions.DependencyInjection;

namespace Gachnang.Auth.Integration.AuthTenants;

/// <summary>Tests that the AuthTenants feature is reachable over http through the generated endpoints.</summary>
public sealed class AuthTenantEndpointsTests : IDisposable
{
    private readonly TestServerHost _host;
    private readonly FakeAuthTenantService _service = new();

    /// <summary>Initializes a new instance of the <see cref="AuthTenantEndpointsTests" /> class.</summary>
    public AuthTenantEndpointsTests()
    {
        _host = new(
            services =>
            {
                services.AddSingleton<IAuthTenantServicePrivate>(_service);
                services.AddScoped<IAuthTenantServicePrivateEndpoints, AuthTenantEndpoints>();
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

    /// <summary>Gets the current tenant over http and serializes the dto with camelCase names.</summary>
    [Fact]
    public async Task GetCurrentTenant_Returns200_And_Body()
    {
        _service.Tenant = new AuthTenantDto { TenantName = "acme" };

        HttpResponseMessage response = await _host.HttpClient.GetAsync("/api/private/auth/tenants/current");
        string body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("\"tenantName\":\"acme\"", body, StringComparison.Ordinal);
    }

    /// <summary>Binds the simple query parameter of the exists check.</summary>
    [Fact]
    public async Task ExistsTenantWithName_BindsQuery()
    {
        _service.Flag = true;

        HttpResponseMessage response
            = await _host.HttpClient.GetAsync("/api/private/auth/tenants/exists-tenant-with-name?tenantName=acme");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("true", await response.Content.ReadAsStringAsync());
        Assert.Equal("acme", _service.LastExistsWithName);
    }

    private sealed class FakeAuthTenantService : IAuthTenantServicePrivate
    {
        public Result<bool, Problem> Flag = new(NotFoundProblem.Instance);
        public string? LastExistsWithName;
        public Result<AuthTenantDto, Problem> Tenant = new(NotFoundProblem.Instance);

        public Task<Result<AuthTenantDto, Problem>> GetCurrentTenantAsync(CancellationToken cancellationToken = default)
        {
            return Task.FromResult(Tenant);
        }

        public Task<Result<PagedResult<AuthTenantDto>, Problem>> GetTenantsAsync(
            AuthTenantRequest request,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(new Result<PagedResult<AuthTenantDto>, Problem>(NotFoundProblem.Instance));
        }

        public Task<Result<AuthTenantDto, Problem>> CreateTenantAsync(
            AuthTenantCreateDto authTenantUpdateDto,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(Tenant);
        }

        public Task<Result<AuthTenantDto, Problem>> UpdateTenantAsync(
            TenantId tenantId,
            AuthTenantUpdateDto authTenantUpdateDto,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(Tenant);
        }

        public Task<Result<AuthTenantDto, Problem>> DeleteTenantAsync(
            TenantId tenantId,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(Tenant);
        }

        public Task<Result<AuthTenantDto, Problem>> GetTenantByIdAsync(
            TenantId tenantId,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(Tenant);
        }

        public Task<Result<bool, Problem>> ExistsTenantWithNameAsync(
            string tenantName,
            TenantId? excludedTenantId = null,
            CancellationToken cancellationToken = default)
        {
            LastExistsWithName = tenantName;
            return Task.FromResult(Flag);
        }
    }
}
