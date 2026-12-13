using Gachnang.Auth.AuthApplications;
using Gachnang.Auth.AuthAuthorizations;
using Gachnang.Core.Entities;
using OpenIddict.EntityFrameworkCore.Models;

namespace Gachnang.Auth.AuthTokens;

/// <summary>Defines an authentication token within the authentication and authorization system.</summary>
/// <remarks>Represents a token such as access, refresh, or identity token. Extends OpenIddict's token entity.</remarks>
public sealed class AuthToken : OpenIddictEntityFrameworkCoreToken<Guid, AuthApplication, AuthAuthorization>,
    IEntity<Guid>;
