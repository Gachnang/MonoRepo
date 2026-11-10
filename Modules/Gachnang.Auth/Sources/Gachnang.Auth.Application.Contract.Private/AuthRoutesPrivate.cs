using Gachnang.Auth.AuthRights;
using Gachnang.Auth.AuthRoles;

namespace Gachnang.Auth;

/// <summary>Defines the private routes for <see cref="Auth" />-Module.</summary>
public static class AuthRoutesPrivate
{
    /// <summary>Defines the routes for <see cref="IAuthRightServicePrivate" /> for the entities right.</summary>
    public static class Rights
    {
        /// <summary>The sub path to rights by <see cref="AuthRightId" />.</summary>
        public const string ById = "{authRightId:Guid}";

        /// <summary>The sub path for retrieving history of rights by <see cref="AuthRightId" />.</summary>
        public const string History = "{authRightId:Guid}/history";

        /// <summary>The sub path for retrieving rights by its <see cref="IAuthRight.RightName" />.</summary>
        public const string ByRightName = "by-name/{rightName}";

        /// <summary>The sub path for retrieving rights associated with a single role by its <see cref="AuthRoleId" />.</summary>
        public const string ByRoleId = "by-role-id/{authRoleId:Guid}";

        /// <summary>The sub path for retrieving rights associated with a single role by its <see cref="IAuthRole.Name" />.</summary>
        public const string ByRoleName = "by-role-name/{authRoleName}";

        /// <summary>The sub path for checking the existence of a right by its name.</summary>
        public const string ExistsRightWithName = "exists-right-with-name";

        /// <summary>The sub path to retrieve the maximum concurrency token for role right mapping.</summary>
        public const string MaxConcurrencyTokenRoleRightMapping = "max-concurrency-token-mapping";

        /// <summary>The sub path to retrieve the maximum concurrency token for right.</summary>
        public const string MaxConcurrencyTokenRight = "max-concurrency-token-right";

        /// <summary>The sub path to retrieve the maximum concurrency token for all rights (collection-level).</summary>
        public const string MaxConcurrencyToken = "max-concurrency-token";
    }

    /// <summary>Defines the routes for <see cref="IAuthRoleServicePrivate" />.</summary>
    public static class Roles
    {
        /// <summary>The sub path to retrieve all roles including private roles.</summary>
        public const string RolesPrivate = "private";

        /// <summary>The sub path to roles by <see cref="Gachnang.Auth.AuthRoles.AuthRoleId" />.</summary>
        public const string ById = "{authRoleId:Guid}";

        /// <summary>The sub path to retrieve history of a role by <see cref="Gachnang.Auth.AuthRoles.AuthRoleId" />.</summary>
        public const string HistoryById = "{authRoleId:Guid}/history";

        /// <summary>The sub path to retrieve translations of a role by <see cref="Gachnang.Auth.AuthRoles.AuthRoleId" />.</summary>
        public const string Translations = "{authRoleId:Guid}/translations";

        /// <summary>
        ///     The sub path to translation of role by <see cref="Gachnang.Auth.AuthRoles.AuthRoleId" /> and
        ///     <see cref="Gachnang.Auth.AuthRoles.AuthRoleTranslationId" />.
        /// </summary>
        public const string TranslationsById = "{authRoleId:Guid}/translations/{authRoleTranslationId:Guid}";

        /// <summary>The sub path for retrieving roles with its translations.</summary>
        public const string WithTranslation = "with-translation";

        /// <summary>The sub path for verifying if a role with the provided name exists already.</summary>
        public const string ExistsRoleWithName = "exists-role-with-name";

        /// <summary>The sub path to set, remove or retrieve claims of a role by <see cref="Gachnang.Auth.AuthRoles.AuthRoleId" />.</summary>
        public const string Claims = "{authRoleId:Guid}/claims";
    }

    /// <summary>Defines the private routes for <see cref="AuthUsers.IAuthUserServicePrivate" />.</summary>
    public static class Users
    {
        /// <summary>The sub path to users by <see cref="Gachnang.Core.StronglyTypedIds.UserId" />.</summary>
        public const string ById = "{userId:Guid}";

        /// <summary>The sub path to retrieve a user with its roles by <see cref="Gachnang.Core.StronglyTypedIds.UserId" />.</summary>
        public const string WithRolesById = "{userId:Guid}/with-roles";

        /// <summary>The sub path to retrieve users with their roles.</summary>
        public const string WithRoles = "with-roles";

        /// <summary>The sub path to add or remove a role of a user by <see cref="Gachnang.Core.StronglyTypedIds.UserId" /> and <see cref="AuthRoles.AuthRoleId" />.</summary>
        public const string RolesById = "{userId:Guid}/roles/{authRoleId:Guid}";

        /// <summary>The sub path to send the password reset token to the user by <see cref="Gachnang.Core.StronglyTypedIds.UserId" />.</summary>
        public const string PasswordResetToken = "{userId:Guid}/password-reset-token";

        /// <summary>The sub path to reset a password with a token.</summary>
        public const string PasswordReset = "password-reset";

        /// <summary>The sub path to confirm the email of a user by <see cref="Gachnang.Core.StronglyTypedIds.UserId" />.</summary>
        public const string EmailConfirmation = "{userId:Guid}/email-confirmation";

        /// <summary>The sub path to send a new email confirmation token to the user by <see cref="Gachnang.Core.StronglyTypedIds.UserId" />.</summary>
        public const string EmailConfirmationToken = "{userId:Guid}/email-confirmation-token";

        /// <summary>The sub path to enable or reset the lockout of a user by <see cref="Gachnang.Core.StronglyTypedIds.UserId" />.</summary>
        public const string Lockout = "{userId:Guid}/lockout";

        /// <summary>The sub path to retrieve the valid two factor providers of a user by <see cref="Gachnang.Core.StronglyTypedIds.UserId" />.</summary>
        public const string TwoFactorProviders = "{userId:Guid}/two-factor/providers";

        /// <summary>The sub path to enable or disable two factor authentication for a user by <see cref="Gachnang.Core.StronglyTypedIds.UserId" />.</summary>
        public const string TwoFactor = "{userId:Guid}/two-factor";

        /// <summary>The sub path to retrieve the tenants of a user by <see cref="Gachnang.Core.StronglyTypedIds.UserId" />.</summary>
        public const string TenantsById = "{userId:Guid}/tenants";

        /// <summary>The sub path to add or remove a tenant membership of a user by <see cref="Gachnang.Core.StronglyTypedIds.UserId" /> and <see cref="Gachnang.Core.StronglyTypedIds.TenantId" />.</summary>
        public const string TenantMembership = "{userId:Guid}/tenants/{tenantId:Guid}";

        /// <summary>The sub path to add or remove a role of a user within a tenant.</summary>
        public const string TenantRole = "{userId:Guid}/tenants/{tenantId:Guid}/roles/{authRoleId:Guid}";

        /// <summary>The sub path to set or remove a claim of a user by <see cref="Gachnang.Core.StronglyTypedIds.UserId" />.</summary>
        public const string Claims = "{userId:Guid}/claims";

        /// <summary>The sub path for checking the existence of a user by its name.</summary>
        public const string ExistsWithName = "exists-user-with-name";

        /// <summary>The sub path for checking the existence of a user by its email.</summary>
        public const string ExistsWithEmail = "exists-user-with-email";

        /// <summary>The sub path to retrieve the maximum concurrency token for all users.</summary>
        public const string MaxConcurrencyTokenUsers = "max-concurrency-token-users";
    }

    /// <summary>Defines the private routes for <see cref="AuthTenants.IAuthTenantServicePrivate" />.</summary>
    public static class Tenants
    {
        /// <summary>The sub path to tenants by <see cref="Gachnang.Core.StronglyTypedIds.TenantId" />.</summary>
        public const string ById = "{tenantId:Guid}";

        /// <summary>The sub path for checking the existence of a tenant by its name.</summary>
        public const string ExistsWithName = "exists-tenant-with-name";
    }

    /// <summary>Defines the routes for <see cref="IAuthRightServicePublic" /> for the entities roleRight.</summary>
    public static class RoleRights
    {
        /// <summary>The group related to RoleRights.</summary>
        public const string Group = "role-rights";

        /// <summary>The sub path by <see cref="Gachnang.Auth.AuthRoles.AuthRoleId" /> and <see cref="Gachnang.Auth.AuthRights.AuthRightId" />.</summary>
        public const string ByRoleIdAndRightId = "{authRoleId:Guid}/{authRightId:Guid}";

        /// <summary>The sub path by <see cref="Gachnang.Auth.AuthRoles.AuthRoleId" />.</summary>
        public const string ByRoleId = "{authRoleId:Guid}";

        /// <summary>The sub path for retrieving rights by multiple role names.</summary>
        public const string ByRoleNames = "by-role-names/{authRoleNames}";

        /// <summary>
        ///     The sub path for retrieving the composition of rights directly and indirectly associated with a role by
        ///     <see cref="Gachnang.Auth.AuthRoles.AuthRoleId" />.
        /// </summary>
        public const string ByRoleIdComposition = "{authRoleId:Guid}/composition";

        /// <summary>The sub path to retrieve the maximum concurrency token for RoleRight.</summary>
        public const string MaxConcurrencyToken = "max-concurrency-token";
    }

    /// <summary>Defines the routes for <see cref="IAuthRightServicePublic" /> for the entities roleRoleRight.</summary>
    public static class RoleRoleRights
    {
        /// <summary>The base path for RoleRights.</summary>
        public const string Group = "role-role-rights";

        /// <summary>
        ///     The sub path for the association between a parent and child role by its
        ///     <see cref="Gachnang.Auth.AuthRoles.AuthRoleId" />.
        /// </summary>
        public const string ByRoleIds = "{parentAuthRoleId:Guid}/{childAuthRoleId:Guid}";

        /// <summary>
        ///     The sub path for the association between a parent and child role by the parent
        ///     <see cref="Gachnang.Auth.AuthRoles.AuthRoleId" />.
        /// </summary>
        public const string ByParentRoleId = "by-parent/{parentAuthRoleId:Guid}";

        /// <summary>
        ///     The sub path for the association between a parent and child role by the child
        ///     <see cref="Gachnang.Auth.AuthRoles.AuthRoleId" />.
        /// </summary>
        public const string ByChildRoleId = "by-child/{childAuthRoleId:Guid}";

        /// <summary>The path to retrieve the maximum concurrency token for roleRoleRight.</summary>
        public const string MaxConcurrencyToken = "max-concurrency-token";
    }
}