using Gachnang.Auth.AuthRights;
using Gachnang.Auth.AuthRoles;
using Gachnang.Auth.AuthTenants;
using Gachnang.Auth.AuthUsers;
using Gachnang.Core.Identity;
using Gachnang.Core.Problems;
using Gachnang.Core.Types;
using Microsoft.Extensions.DependencyInjection;

namespace Gachnang.Auth.Unit;

/// <summary>Tests the registration and forwarding provider of the public Auth API client.</summary>
public class ServiceRegistrationAuthApiClientPublicTests
{
    /// <summary>Tests that the public Auth client registration adds all public contracts and the rights provider.</summary>
    [Fact(DisplayName = "AddGachnangAuthApiClientPublic_ShouldRegisterAllPublicContractsAndRightsProvider")]
    public void AddGachnangAuthApiClientPublic_ShouldRegisterAllPublicContractsAndRightsProvider()
    {
        // Arrange
        ServiceCollection services = new();

        // Act
        services.AddGachnangAuthApiClientPublic();

        // Assert
        Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(IAuthRightServicePublic));
        Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(IAuthRoleServicePublic));
        Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(IAuthUserServicePublic));
        Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(IAuthTenantService));
        Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(ICurrentUserRightsProvider));
    }

    /// <summary>Tests that the shared rights provider forwards the current user's rights call to the Auth service.</summary>
    [Fact(DisplayName = "CurrentUserRightsProvider_ShouldForwardCurrentUserRightsRequest")]
    public async Task CurrentUserRightsProvider_ShouldForwardCurrentUserRightsRequest_Async()
    {
        // Arrange
        StubAuthRightServicePublic authRightService = new();
        CurrentUserRightsProvider provider = new(authRightService);

        // Act
        Result<IReadOnlySet<string>, Problem> result = await provider.GetCurrentUserRightsAsync();

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Contains("Gachnang.Test.Read", result.Value);
        Assert.Equal(1, authRightService.CurrentUserRightsCalls);
    }

    private sealed class StubAuthRightServicePublic : IAuthRightServicePublic
    {
        public int CurrentUserRightsCalls { get; private set; }

        public Task<Result<IReadOnlySet<string>, Problem>> GetCurrentUserRightsAsync(
            CancellationToken cancellationToken = default)
        {
            CurrentUserRightsCalls++;
            return Task.FromResult<Result<IReadOnlySet<string>, Problem>>(
                new Result<IReadOnlySet<string>, Problem>(
                    new HashSet<string>(["Gachnang.Test.Read"], StringComparer.OrdinalIgnoreCase)));
        }

        public Task<Result<long?, Problem>> GetMaxConcurrencyTokenCurrentUserRightsAsync(
            CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }
    }
}
