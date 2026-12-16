# Gachnang.Auth

_Comprehensive identity and access management_

## Introduction

The **Gachnang.Auth** module uses a rich, multi-tenant, right-based access control (RBAC) schema.

The terminology "RBAC" normally stands for "role-based", but in our case we define "right" as a permission or capability and "role" as a collection of rights.
This allows for more flexibility and granularity in defining access control policies. It also allows us to change rights "on the fly" without changing the code or role assignment.

The NuGet Package [OpenIddict](https://github.com/openiddict/openiddict-core) is utilized for implementing OAuth/OpenId protocols.

### Notes

- Role assignments can be global (`AuthUserRole`) or tenant-specific (`AuthUserTenantRole`).
- Right assignments are only possible via roles.
- Role-Right assignments are calculated and stored in the `AuthRoleRightMapping` table for fast access.
  Calculation is based on `AuthRoleRight` which directly associates a role with a right, and `AuthRoleRoleRight` which defines inheritance between roles (a child role inherits rights from a parent role).
- Multi-tenancy is supported via `AuthUserTenant` and related tables.
  On login, the user is associated with a tenant, either by default or by user selection.

## Tables and relationships

We decided to add the prefix `Auth` to all entities and tables in the database to avoid conflicts with names in other modules or context.

The list below names 20 of the 21 entities; the tables are the plural (`AuthUser` -> `AuthUsers`). 14 of them are
history-tracked and get a second `<Entity>HistoryEntries` table through the history trigger, which makes 35 tables in the
model snapshot. `AuthUserToken` (table `AuthUserTokens`) derives from `IdentityUserToken<Guid>` - it holds the two-factor
authenticator key and recovery codes - and is not listed below; the OpenIddict token table is `AuthToken`.
`AuthTenant` is the one entity without the prefix on its table: entity `AuthTenant`, table `Tenants`.

- `AuthUser`: Represents a user in the system. Users can belong to multiple tenants and have roles, claims, and logins.
- `AuthTenant` (table `Tenants`): Represents a tenant (customer or organization).
- `AuthUserTenant`: Maps users to tenants, supporting multi-tenancy. Each entry links a user to a tenant.
- `AuthRole`: Represents a role (collection of rights). Roles can be assigned to users or user-tenant associations.
- `AuthRoleTranslation`: Stores localized names for roles.
- `AuthUserRole`: Associates users with roles (global, not tenant-specific).
- `AuthUserTenantRole`: Associates users with roles (tenant-specific, not global).
- `AuthRight`: Represents a permission or capability.
- `AuthRoleRight`: Directly associates a role with a right.
- `AuthRoleRoleRight`: Defines inheritance between roles (a child role inherits rights from a parent role).
- `AuthRoleRightMapping`: Stores resolved mappings between roles and rights for fast access (rights recursive resolved from parent-child role inheritance).
- `AuthUserClaim`: Stores additional claims for users.
- `AuthRoleClaim`: Stores additional claims for roles.
- `AuthUserLogin`: Stores external or local login providers for users (e.g., Google, Microsoft).
- `AuthApplication`: Represents an OAuth/OpenId application (client). Used for authentication flows.
- `AuthAuthorization`: Represents an authorization (consent) for an application and user.
- `AuthScope`: Represents an OAuth/OpenId scope.
- `AuthToken`: Represents issued tokens (access, refresh, identity) for users and applications.
- `AuthMigration`: Tracks migrations for the module like seeding data for rights, roles, user, tenants or other entities.
- `AuthPersonalAccessToken` (table `AuthPersonalAccessTokens`): Serves as an alternative password for authenticating the user.

### Entity relationships diagram (textual)

- `AuthUser` ⬄ `AuthUserTenant` ⬄ `AuthTenant`
- `AuthUser` ⬄ `AuthUserRole` ⬄ `AuthRole`
- `AuthUserTenant` ⬄ `AuthUserTenantRole` ⬄ `AuthRole`
- `AuthRole` ⬄ `AuthRoleTranslation`
- `AuthRole` ⬄ `AuthRoleRight` ⬄ `AuthRight`
- `AuthRole` ⬄ `AuthRoleRoleRight` (parent-child role inheritance)
- `AuthRole` ⬄ `AuthRoleRightMapping` ⬄ `AuthRight`
- `AuthUser` ⬄ `AuthUserClaim`
- `AuthRole` ⬄ `AuthRoleClaim`
- `AuthUser` ⬄ `AuthUserLogin`
- `AuthUser` ⬄ `AuthPersonalAccessToken`
- `AuthApplication` ⬄ `AuthAuthorization` ⬄ `AuthToken`
- `AuthScope` (referenced by tokens/authorizations)

### Direct and effective rights

The two words are used strictly apart, in the entities and in the api, and mixing them up reads as a bug:

- **RoleRight** is the direct assignment: the row in `AuthRoleRight` that ties one role to one right, nothing inherited.
- **RoleRightMapping** is the effective set: every right a role has, including the ones it inherits from its parent roles through `AuthRoleRoleRight`, precomputed into `AuthRoleRightMapping`.

A method name or a route that says `role-right` answers about the assignment, one that says `mapping` answers about the effective rights. `GET /api/{apiAudience:apiAudience}/auth/rights/by-role-id/{authRoleId}` lists what a role was given, `GET /api/{apiAudience:apiAudience}/auth/rights/by-role-name/{authRoleName}` what a role ends up with, and `GET /api/{apiAudience:apiAudience}/auth/rights/by-role-names?authRoleNames=admin&authRoleNames=editor` the same for several roles at once, keyed by the requested name. The concurrency tokens the cached reads validate against follow the same split: `GET /api/{apiAudience:apiAudience}/auth/role-rights/max-concurrency-token` for the assignments, `GET /api/{apiAudience:apiAudience}/auth/role-rights/max-concurrency-token-mapping` for the effective rights. Every one of those reads answers with an ETag built from its token, the composition is the exception, see [Core.Api - When to use it](../../Core/Sources/Gachnang.Core.Api/README.md#when-to-use-it).

Right checks (`IAuthenticationState.HasRightAsync`, `GetRightsAsync`, `ValidateRightAsync`) fetch the current user's rights through `ICurrentUserRightsProvider`, whose shared `CurrentUserRightsProvider` forwards to `IAuthRightServicePublic.GetCurrentUserRightsAsync`. `AuthenticationState` caches successful results per user, tenant and impersonator identity until the JWT expires (default cache TTL when `exp` is absent), tagged `Gachnang_Auth_Rights`. `AuthRightManager` uses the same tag for its own entries, so right or role-mapping invalidations clear both caches. This works in-process on the Auth server; the public Refit clients registered for remote modules have no caller-token auth yet, so remote rights calls arrive anonymous until the client-auth TODO below is done.

## TODOs

- [ ] Add TenantType
  - Should be dynamic configurable
  - e.g. B2B (Can see all policies of tenant), B2C (Can only see own) => Scope/Right? Customer based access)
- [ ] Add "Increase" rights for current user based on another user on `IAuthenticationState`.
  Some rights are not given to a user directly, but indirectly it should give access to resources when another right got validated. For example user is not allowed to read calculation-data, but needs access to it for a calculation, so while "CanCalculate" is verified, the user should get access to the calculation-data for this calculation.
- [ ] Add Personal access tokens
  support ([PAT in Azure as example](https://learn.microsoft.com/en-us/azure/devops/organizations/accounts/use-personal-access-tokens-to-authenticate))
  - The data layer is there - entity, table, repository, one persistence test - and everything above it is missing: DTOs and validators in `Application.Contract.Private`, `IAuthPersonalAccessTokenService` and its implementation, the endpoints, and a token type the token endpoint accepts.
  - Why: without the layers above persistence the feature cannot be used, and the entity stores `Token` in clear text, only protected at rest; a personal access token has to be hashed, carry its own scopes and expiry, and be revocable, because a leaked database would otherwise leak every working credential.
- [ ] Add Passkeys support ([FIDO standard](https://fidoalliance.org/))
- [ ] Add Logging-Table for user login, wrong pw, password change, password reset link, etc
- [ ] Authenticate the Auth API client. `Gachnang.Auth.ApiClient.Public` registers Refit clients for the public Auth contracts, but no part of the client handles token acquisition or propagation: no DelegatingHandler adds the caller's bearer token and no client token service exists. Remote calls such as `GetCurrentUserRightsAsync` arrive anonymous and `AuthRightService` returns `UnauthorizedProblem`. Add caller-token acquisition and forwarding to the client.
  - Why: registering the Refit contracts is not enough for service-to-service right checks; without caller identity the Auth module cannot tell who is asking, and UrlShortener's right checks cannot succeed over HTTP. No part of auth currently exists in the client, so there is neither a token to forward nor a method to obtain one yet.
- [ ] Invalidate the per-user rights cache when role assignments change. `AuthUserService.AddAuthUserToRoleAsync`, `AuthUserService.RemoveAuthUserFromRoleAsync`, `AuthUserStore.AddToRoleAsync` and `AuthUserStore.RemoveFromRoleAsync` do not clear `Gachnang_Auth_Rights`, so a new token with changed roles can still receive rights cached for the same user/tenant/impersonator key until the old entry expires. Add tag invalidation (or refresh via `GetMaxConcurrencyTokenCurrentUserRightsAsync`) to those paths.
  - Why: role-mapping caches already invalidate by tag, but the per-user rights cache added by `AuthenticationState` extends role-change staleness to the cached entry lifetime.
- [ ] Give the private auth client project a client. `Gachnang.Auth.ApiClient.Private` registers no Refit interface.
  - Why: the public client now registers its public contracts (caller-token authentication is still the TODO above), but the private auth contracts still have no sanctioned client path; covering the round trip is what makes the module-to-module story in [Gachnang.Core.ApiClient](../../Core/Sources/Gachnang.Core.ApiClient/README.md) complete.
- [ ] Expose the history of every tracked entity. Fourteen entities implement `IHasHistory` and every repository can read it, while the module offers exactly one history endpoint, for auth rights.
  - Why: `IHasHistory` exists so that who changed what and when stays answerable, and an audit trail nobody can query is not one; either add the history endpoints for users, roles and tenants, with their access rights and tests, or say which entities are tracked on purpose and stop tracking the rest.
- [ ] Finish two-factor end to end. `AuthUserManager` can generate, redeem and count recovery codes, and the store persists them, but no service method or endpoint reaches any of it.
  - Why: an authenticator app can be enabled and then leave a user locked out with no way to recover, because the codes that were designed for exactly that case cannot be issued or used through the API; the flow also needs the client pages that consume it, see [the auth client](../../Clients/Auth/Sources/Gachnang.Auth.Server/README.md).
- [ ] Support external login providers. The `AuthUserLogin` table stores an external provider and key, and nothing links, lists or unlinks one.
  - Why: a table with no API is a schema promise nobody can keep - either an external provider can be attached to a user, which needs endpoints, rights and the OpenIddict exchange, or the column should not exist and the README should not describe providers that cannot be used.
- [ ] Implement the default tenant. `AuthUserTenant` has no `IsDefault` or last-used marker, while this README says a user is associated with a tenant by default.
  - Why: the tenant picker runs on every login for a user with several tenants, which is the point the product claims to remove; it needs the marker on the entity, a set-default endpoint, and a login path that skips the picker when one tenant is preferred.
- [ ] Resolve the public `IAuthTenantService`. `Sources/Gachnang.Auth.Application.Contract.Public/AuthTenants/IAuthTenantService.cs` declares `GetCurrentTenantAsync` and is neither implemented nor registered; everything runs on the private interface.
  - Why: a contract in the public assembly that nothing implements is a trap for the next consumer - it compiles, it resolves nowhere - and the answer is either to implement it against the current user or to delete it and keep one tenant contract.
- [ ] Decide on impersonation. The core reads and logs impersonator claims, and the module never issues one: no right, no endpoint, no claim written at sign-in.
  - Why: support and debugging flows are the reason the vocabulary exists, and half a mechanism is unsafe - an operator cannot act as a user, while everything downstream is already written as if they could; implement the flow with its own right and audit trail, or strip the claims from the core contract.
- [ ] Emit metrics. The module has no meter at all, while `Gachnang.UrlShortener` exposes `ShortUrlMeter` for its write paths.
  - Why: a security service without counters cannot be operated - failed logins, lockouts, token issuance and the cleanup job are the signals an operator needs, and today the only way to see them is to read logs by hand.
- [ ] Close the test gaps. No test covers the right check on an endpoint, the authorisation service, the cleanup job, or the repositories for role rights, scopes, tokens, applications, authorizations, user tokens and the two user-role join tables.
  - Why: rights are the product of this module, so the behaviour a caller depends on - 403 with the missing right for each privileged endpoint - is exactly the part nothing verifies; a check removed from a service today is a silent permission hole, and no repository test would notice.
- [ ] Narrow the private contract reference. `Gachnang.Auth.Application.Contract.Private` references `Gachnang.Core.Api` although its code only needs `Gachnang.Core.Api.Shared`.
  - Why: it pulls ASP.NET into a contract assembly against the layer rule, so the contract that ships to a client carries a server dependency; the deviation is documented in [Gachnang.Core.Api](../../Core/Sources/Gachnang.Core.Api/README.md) as the one exception, and this is the project where it has to be undone.
