using Gachnang.Auth.AuthApplications;
using Gachnang.Auth.AuthTokens;
using Gachnang.Core.Entities;
using OpenIddict.EntityFrameworkCore.Models;

namespace Gachnang.Auth.AuthAuthorizations;

/// <summary>Defines an authorization entity within the authentication and authorization system.</summary>
/// <remarks>Extends OpenIddict's authorization entity and supports entity identification.</remarks>
public sealed class AuthAuthorization : OpenIddictEntityFrameworkCoreAuthorization<Guid, AuthApplication, AuthToken>,
    IEntity<Guid>;
