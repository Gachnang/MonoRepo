using Aspire.Hosting.Dotnet;
using Gachnang.Core.Api;

namespace Gachnang.Aspire.Extensions;

/// <summary>Represents the resources the deployed Docker Compose stack is shaped from.</summary>
/// <param name="GatewayPublic">The gateway that serves <see cref="ApiAudience.Public" />.</param>
/// <param name="GatewayPrivate">The gateway that serves <see cref="ApiAudience.Private" />.</param>
/// <param name="AuthService">The identity host that writes the Auth schema on its own startup.</param>
/// <param name="UrlShortenerService">The UrlShortener module.</param>
/// <param name="AuthMigratorRunner">The one-shot that writes the Auth schema and data.</param>
/// <param name="Redis">The cache container.</param>
/// <param name="SqlServer">The persistence container.</param>
/// <param name="SqlServerPassword">The password of the <c>sa</c> login, needed by the database one-shot.</param>
internal sealed record DockerComposeDeploymentTargets
(
    IResourceBuilder<DotnetProjectResource> GatewayPublic,
    IResourceBuilder<DotnetProjectResource> GatewayPrivate,
    IResourceBuilder<DotnetProjectResource> AuthService,
    IResourceBuilder<DotnetProjectResource> UrlShortenerService,
    IResourceBuilder<DotnetProjectResource> AuthMigratorRunner,
    IResourceBuilder<RedisResource> Redis,
    IResourceBuilder<SqlServerServerResource> SqlServer,
    IResourceBuilder<ParameterResource> SqlServerPassword
);
