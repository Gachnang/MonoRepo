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

## TODOs

- [ ] Add TenantType
  - Should be dynamic configurable
  - e.g. B2B (Can see all policies of tenant), B2C (Can only see own) => Scope/Right? Customer based access)
- [ ] Add "Increase" rights for current user based on another user on "IAuthorisation".
  Some rights are not given to a user directly, but indirectly it should give access to resources when another right got validated. For example user is not allowed to read calculation-data, but needs access to it for a calculation, so while "CanCalculate" is verified, the user should get access to the calculation-data for this calculation.
- [ ] Add Personal access tokens
  support ([PAT in Azure as example](https://learn.microsoft.com/en-us/azure/devops/organizations/accounts/use-personal-access-tokens-to-authenticate))
- [ ] Add Passkeys support ([FIDO standard](https://fidoalliance.org/))
- [ ] Add Logging-Table for user login, wrong pw, password change, password reset link, etc
