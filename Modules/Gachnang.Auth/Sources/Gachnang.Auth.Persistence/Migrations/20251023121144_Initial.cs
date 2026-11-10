using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Gachnang.Auth.Migrations
{
    /// <inheritdoc />
    public partial class Initial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "Auth");

            migrationBuilder.CreateTable(
                name: "AuthApplications",
                schema: "Auth",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWSEQUENTIALID()"),
                    CreationTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatorId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletionTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    DeleterId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    LastModificationTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    LastModifierId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ApplicationType = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    ClientId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ClientSecret = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ClientType = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    ConcurrencyToken = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    ConsentType = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    DisplayName = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    DisplayNames = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    JsonWebKeySet = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Permissions = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    PostLogoutRedirectUris = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Properties = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    RedirectUris = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Requirements = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Settings = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuthApplications", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AuthMigrations",
                schema: "Auth",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWSEQUENTIALID()"),
                    MigrationName = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    ConcurrencyToken = table.Column<long>(type: "bigint", rowVersion: true, nullable: false, defaultValueSql: "DATEDIFF_BIG(MICROSECOND, '2002-06-13', SYSUTCDATETIME())"),
                    CreationTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatorId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuthMigrations", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AuthPersonalAccessTokens",
                schema: "Auth",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWSEQUENTIALID()"),
                    Token = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    AuthUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TokenName = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    Expiration = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ConcurrencyToken = table.Column<long>(type: "bigint", rowVersion: true, nullable: false, defaultValueSql: "DATEDIFF_BIG(MICROSECOND, '2002-06-13', SYSUTCDATETIME())"),
                    CreationTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatorId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletionTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    DeleterId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    LastModificationTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    LastModifierId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuthPersonalAccessTokens", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AuthRights",
                schema: "Auth",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWSEQUENTIALID()"),
                    NormalizedRightName = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    RightName = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    ConcurrencyToken = table.Column<long>(type: "bigint", rowVersion: true, nullable: false, defaultValueSql: "DATEDIFF_BIG(MICROSECOND, '2002-06-13', SYSUTCDATETIME())"),
                    CreationTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatorId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletionTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    DeleterId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    LastModificationTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    LastModifierId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuthRights", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AuthRoles",
                schema: "Auth",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWSEQUENTIALID()"),
                    IsPublic = table.Column<bool>(type: "bit", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    ConcurrencyToken = table.Column<long>(type: "bigint", rowVersion: true, nullable: false, defaultValueSql: "DATEDIFF_BIG(MICROSECOND, '2002-06-13', SYSUTCDATETIME())"),
                    CreationTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatorId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletionTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    DeleterId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    LastModificationTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    LastModifierId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    NormalizedName = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuthRoles", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AuthScopes",
                schema: "Auth",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWSEQUENTIALID()"),
                    CreationTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatorId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletionTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    DeleterId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    LastModificationTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    LastModifierId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ConcurrencyToken = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Description = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Descriptions = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    DisplayName = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    DisplayNames = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Properties = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Resources = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuthScopes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AuthUsers",
                schema: "Auth",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWSEQUENTIALID()"),
                    PreferredUsername = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    ConcurrencyToken = table.Column<long>(type: "bigint", rowVersion: true, nullable: false, defaultValueSql: "DATEDIFF_BIG(MICROSECOND, '2002-06-13', SYSUTCDATETIME())"),
                    CreationTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatorId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletionTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    DeleterId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    LastModificationTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    LastModifierId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    UserName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    NormalizedUserName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    Email = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    NormalizedEmail = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    EmailConfirmed = table.Column<bool>(type: "bit", nullable: false),
                    PasswordHash = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    SecurityStamp = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    PhoneNumber = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    PhoneNumberConfirmed = table.Column<bool>(type: "bit", nullable: false),
                    TwoFactorEnabled = table.Column<bool>(type: "bit", nullable: false),
                    LockoutEnd = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    LockoutEnabled = table.Column<bool>(type: "bit", nullable: false),
                    AccessFailedCount = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuthUsers", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Tenants",
                schema: "Auth",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWSEQUENTIALID()"),
                    NormalizedTenantName = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    TenantName = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    ConcurrencyToken = table.Column<long>(type: "bigint", rowVersion: true, nullable: false, defaultValueSql: "DATEDIFF_BIG(MICROSECOND, '2002-06-13', SYSUTCDATETIME())"),
                    CreationTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatorId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletionTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    DeleterId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    LastModificationTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    LastModifierId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Tenants", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AuthApplicationsHistoryEntries",
                schema: "Auth",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWSEQUENTIALID()"),
                    EntityId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TraceId = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    SpanId = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    ParentId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    PreviousValues = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreationTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatorId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuthApplicationsHistoryEntries", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AuthApplicationsHistoryEntries_AuthApplications_EntityId",
                        column: x => x.EntityId,
                        principalSchema: "Auth",
                        principalTable: "AuthApplications",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AuthAuthorizations",
                schema: "Auth",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWSEQUENTIALID()"),
                    ApplicationId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ConcurrencyToken = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    CreationDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Properties = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Scopes = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Status = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Subject = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: true),
                    Type = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuthAuthorizations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AuthAuthorizations_AuthApplications_ApplicationId",
                        column: x => x.ApplicationId,
                        principalSchema: "Auth",
                        principalTable: "AuthApplications",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "AuthRightsHistoryEntries",
                schema: "Auth",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWSEQUENTIALID()"),
                    EntityId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TraceId = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    SpanId = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    ParentId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    PreviousValues = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreationTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatorId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuthRightsHistoryEntries", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AuthRightsHistoryEntries_AuthRights_EntityId",
                        column: x => x.EntityId,
                        principalSchema: "Auth",
                        principalTable: "AuthRights",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AuthRoleClaims",
                schema: "Auth",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ConcurrencyToken = table.Column<long>(type: "bigint", rowVersion: true, nullable: false, defaultValueSql: "DATEDIFF_BIG(MICROSECOND, '2002-06-13', SYSUTCDATETIME())"),
                    CreationTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatorId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletionTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    DeleterId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    LastModificationTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    LastModifierId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    RoleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ClaimType = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    ClaimValue = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuthRoleClaims", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AuthRoleClaims_AuthRoles_RoleId",
                        column: x => x.RoleId,
                        principalSchema: "Auth",
                        principalTable: "AuthRoles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AuthRoleRightMappings",
                schema: "Auth",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWSEQUENTIALID()"),
                    AuthRoleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AuthRightId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ConcurrencyToken = table.Column<long>(type: "bigint", rowVersion: true, nullable: false, defaultValueSql: "DATEDIFF_BIG(MICROSECOND, '2002-06-13', SYSUTCDATETIME())")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuthRoleRightMappings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AuthRoleRightMappings_AuthRights_AuthRightId",
                        column: x => x.AuthRightId,
                        principalSchema: "Auth",
                        principalTable: "AuthRights",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_AuthRoleRightMappings_AuthRoles_AuthRoleId",
                        column: x => x.AuthRoleId,
                        principalSchema: "Auth",
                        principalTable: "AuthRoles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AuthRoleRights",
                schema: "Auth",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWSEQUENTIALID()"),
                    AuthRoleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AuthRightId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ConcurrencyToken = table.Column<long>(type: "bigint", rowVersion: true, nullable: false, defaultValueSql: "DATEDIFF_BIG(MICROSECOND, '2002-06-13', SYSUTCDATETIME())"),
                    CreationTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatorId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletionTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    DeleterId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    LastModificationTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    LastModifierId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuthRoleRights", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AuthRoleRights_AuthRights_AuthRightId",
                        column: x => x.AuthRightId,
                        principalSchema: "Auth",
                        principalTable: "AuthRights",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_AuthRoleRights_AuthRoles_AuthRoleId",
                        column: x => x.AuthRoleId,
                        principalSchema: "Auth",
                        principalTable: "AuthRoles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AuthRoleRoleRights",
                schema: "Auth",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWSEQUENTIALID()"),
                    ParentRoleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ChildRoleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ConcurrencyToken = table.Column<long>(type: "bigint", rowVersion: true, nullable: false, defaultValueSql: "DATEDIFF_BIG(MICROSECOND, '2002-06-13', SYSUTCDATETIME())"),
                    CreationTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatorId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletionTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    DeleterId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    LastModificationTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    LastModifierId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuthRoleRoleRights", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AuthRoleRoleRights_AuthRoles_ChildRoleId",
                        column: x => x.ChildRoleId,
                        principalSchema: "Auth",
                        principalTable: "AuthRoles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AuthRoleRoleRights_AuthRoles_ParentRoleId",
                        column: x => x.ParentRoleId,
                        principalSchema: "Auth",
                        principalTable: "AuthRoles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AuthRolesHistoryEntries",
                schema: "Auth",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWSEQUENTIALID()"),
                    EntityId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TraceId = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    SpanId = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    ParentId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    PreviousValues = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreationTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatorId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuthRolesHistoryEntries", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AuthRolesHistoryEntries_AuthRoles_EntityId",
                        column: x => x.EntityId,
                        principalSchema: "Auth",
                        principalTable: "AuthRoles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AuthRoleTranslations",
                schema: "Auth",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWSEQUENTIALID()"),
                    AuthRoleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TranslatedName = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    ConcurrencyToken = table.Column<long>(type: "bigint", rowVersion: true, nullable: false, defaultValueSql: "DATEDIFF_BIG(MICROSECOND, '2002-06-13', SYSUTCDATETIME())"),
                    CreationTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatorId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletionTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    DeleterId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    LastModificationTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    LastModifierId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CultureCode = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuthRoleTranslations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AuthRoleTranslations_AuthRoles_AuthRoleId",
                        column: x => x.AuthRoleId,
                        principalSchema: "Auth",
                        principalTable: "AuthRoles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AuthScopesHistoryEntries",
                schema: "Auth",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWSEQUENTIALID()"),
                    EntityId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TraceId = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    SpanId = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    ParentId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    PreviousValues = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreationTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatorId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuthScopesHistoryEntries", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AuthScopesHistoryEntries_AuthScopes_EntityId",
                        column: x => x.EntityId,
                        principalSchema: "Auth",
                        principalTable: "AuthScopes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AuthUserClaims",
                schema: "Auth",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ConcurrencyToken = table.Column<long>(type: "bigint", rowVersion: true, nullable: false, defaultValueSql: "DATEDIFF_BIG(MICROSECOND, '2002-06-13', SYSUTCDATETIME())"),
                    CreationTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatorId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletionTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    DeleterId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    LastModificationTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    LastModifierId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ClaimType = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    ClaimValue = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuthUserClaims", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AuthUserClaims_AuthUsers_UserId",
                        column: x => x.UserId,
                        principalSchema: "Auth",
                        principalTable: "AuthUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AuthUserLogins",
                schema: "Auth",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWSEQUENTIALID()"),
                    LoginProvider = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    ProviderKey = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    ProviderDisplayName = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuthUserLogins", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AuthUserLogins_AuthUsers_UserId",
                        column: x => x.UserId,
                        principalSchema: "Auth",
                        principalTable: "AuthUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AuthUserRoles",
                schema: "Auth",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWSEQUENTIALID()"),
                    ConcurrencyToken = table.Column<long>(type: "bigint", rowVersion: true, nullable: false, defaultValueSql: "DATEDIFF_BIG(MICROSECOND, '2002-06-13', SYSUTCDATETIME())"),
                    CreationTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatorId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletionTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    DeleterId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RoleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuthUserRoles", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AuthUserRoles_AuthRoles_RoleId",
                        column: x => x.RoleId,
                        principalSchema: "Auth",
                        principalTable: "AuthRoles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_AuthUserRoles_AuthUsers_UserId",
                        column: x => x.UserId,
                        principalSchema: "Auth",
                        principalTable: "AuthUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AuthUsersHistoryEntries",
                schema: "Auth",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWSEQUENTIALID()"),
                    EntityId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TraceId = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    SpanId = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    ParentId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    PreviousValues = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreationTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatorId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuthUsersHistoryEntries", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AuthUsersHistoryEntries_AuthUsers_EntityId",
                        column: x => x.EntityId,
                        principalSchema: "Auth",
                        principalTable: "AuthUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AuthUserTokens",
                schema: "Auth",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWSEQUENTIALID()"),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LoginProvider = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    Value = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuthUserTokens", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AuthUserTokens_AuthUsers_UserId",
                        column: x => x.UserId,
                        principalSchema: "Auth",
                        principalTable: "AuthUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AuthUserTenants",
                schema: "Auth",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWSEQUENTIALID()"),
                    AuthUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ConcurrencyToken = table.Column<long>(type: "bigint", rowVersion: true, nullable: false, defaultValueSql: "DATEDIFF_BIG(MICROSECOND, '2002-06-13', SYSUTCDATETIME())"),
                    CreationTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatorId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletionTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    DeleterId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    LastModificationTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    LastModifierId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuthUserTenants", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AuthUserTenants_AuthUsers_AuthUserId",
                        column: x => x.AuthUserId,
                        principalSchema: "Auth",
                        principalTable: "AuthUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_AuthUserTenants_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "Auth",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "TenantsHistoryEntries",
                schema: "Auth",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWSEQUENTIALID()"),
                    EntityId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TraceId = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    SpanId = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    ParentId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    PreviousValues = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreationTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatorId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TenantsHistoryEntries", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TenantsHistoryEntries_Tenants_EntityId",
                        column: x => x.EntityId,
                        principalSchema: "Auth",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AuthTokens",
                schema: "Auth",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWSEQUENTIALID()"),
                    ApplicationId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    AuthorizationId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ConcurrencyToken = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    CreationDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ExpirationDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Payload = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Properties = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    RedemptionDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ReferenceId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Status = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Subject = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: true),
                    Type = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuthTokens", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AuthTokens_AuthApplications_ApplicationId",
                        column: x => x.ApplicationId,
                        principalSchema: "Auth",
                        principalTable: "AuthApplications",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_AuthTokens_AuthAuthorizations_AuthorizationId",
                        column: x => x.AuthorizationId,
                        principalSchema: "Auth",
                        principalTable: "AuthAuthorizations",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "AuthRoleClaimsHistoryEntries",
                schema: "Auth",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWSEQUENTIALID()"),
                    EntityId = table.Column<int>(type: "int", nullable: false),
                    TraceId = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    SpanId = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    ParentId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    PreviousValues = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreationTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatorId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuthRoleClaimsHistoryEntries", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AuthRoleClaimsHistoryEntries_AuthRoleClaims_EntityId",
                        column: x => x.EntityId,
                        principalSchema: "Auth",
                        principalTable: "AuthRoleClaims",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AuthRoleRightsHistoryEntries",
                schema: "Auth",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWSEQUENTIALID()"),
                    EntityId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TraceId = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    SpanId = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    ParentId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    PreviousValues = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreationTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatorId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuthRoleRightsHistoryEntries", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AuthRoleRightsHistoryEntries_AuthRoleRights_EntityId",
                        column: x => x.EntityId,
                        principalSchema: "Auth",
                        principalTable: "AuthRoleRights",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AuthRoleRoleRightsHistoryEntries",
                schema: "Auth",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWSEQUENTIALID()"),
                    EntityId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TraceId = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    SpanId = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    ParentId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    PreviousValues = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreationTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatorId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuthRoleRoleRightsHistoryEntries", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AuthRoleRoleRightsHistoryEntries_AuthRoleRoleRights_EntityId",
                        column: x => x.EntityId,
                        principalSchema: "Auth",
                        principalTable: "AuthRoleRoleRights",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AuthRoleTranslationsHistoryEntries",
                schema: "Auth",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWSEQUENTIALID()"),
                    EntityId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TraceId = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    SpanId = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    ParentId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    PreviousValues = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreationTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatorId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuthRoleTranslationsHistoryEntries", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AuthRoleTranslationsHistoryEntries_AuthRoleTranslations_EntityId",
                        column: x => x.EntityId,
                        principalSchema: "Auth",
                        principalTable: "AuthRoleTranslations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AuthUserClaimsHistoryEntries",
                schema: "Auth",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWSEQUENTIALID()"),
                    EntityId = table.Column<int>(type: "int", nullable: false),
                    TraceId = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    SpanId = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    ParentId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    PreviousValues = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreationTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatorId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuthUserClaimsHistoryEntries", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AuthUserClaimsHistoryEntries_AuthUserClaims_EntityId",
                        column: x => x.EntityId,
                        principalSchema: "Auth",
                        principalTable: "AuthUserClaims",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AuthUserRolesHistoryEntries",
                schema: "Auth",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWSEQUENTIALID()"),
                    EntityId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TraceId = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    SpanId = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    ParentId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    PreviousValues = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreationTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatorId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuthUserRolesHistoryEntries", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AuthUserRolesHistoryEntries_AuthUserRoles_EntityId",
                        column: x => x.EntityId,
                        principalSchema: "Auth",
                        principalTable: "AuthUserRoles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AuthUserTenantRoles",
                schema: "Auth",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWSEQUENTIALID()"),
                    AuthRoleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AuthUserTenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ConcurrencyToken = table.Column<long>(type: "bigint", rowVersion: true, nullable: false, defaultValueSql: "DATEDIFF_BIG(MICROSECOND, '2002-06-13', SYSUTCDATETIME())"),
                    CreationTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatorId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletionTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    DeleterId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuthUserTenantRoles", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AuthUserTenantRoles_AuthRoles_AuthRoleId",
                        column: x => x.AuthRoleId,
                        principalSchema: "Auth",
                        principalTable: "AuthRoles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_AuthUserTenantRoles_AuthUserTenants_AuthUserTenantId",
                        column: x => x.AuthUserTenantId,
                        principalSchema: "Auth",
                        principalTable: "AuthUserTenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AuthUserTenantsHistoryEntries",
                schema: "Auth",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWSEQUENTIALID()"),
                    EntityId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TraceId = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    SpanId = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    ParentId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    PreviousValues = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreationTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatorId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuthUserTenantsHistoryEntries", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AuthUserTenantsHistoryEntries_AuthUserTenants_EntityId",
                        column: x => x.EntityId,
                        principalSchema: "Auth",
                        principalTable: "AuthUserTenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AuthUserTenantRolesHistoryEntries",
                schema: "Auth",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWSEQUENTIALID()"),
                    EntityId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TraceId = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    SpanId = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    ParentId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    PreviousValues = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreationTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatorId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuthUserTenantRolesHistoryEntries", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AuthUserTenantRolesHistoryEntries_AuthUserTenantRoles_EntityId",
                        column: x => x.EntityId,
                        principalSchema: "Auth",
                        principalTable: "AuthUserTenantRoles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AuthApplications_ClientId",
                schema: "Auth",
                table: "AuthApplications",
                column: "ClientId",
                unique: true,
                filter: "[ClientId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_AuthApplications_IsDeleted",
                schema: "Auth",
                table: "AuthApplications",
                column: "IsDeleted");

            migrationBuilder.CreateIndex(
                name: "IX_AuthApplicationsHistoryEntries_EntityId",
                schema: "Auth",
                table: "AuthApplicationsHistoryEntries",
                column: "EntityId");

            migrationBuilder.CreateIndex(
                name: "IX_AuthAuthorizations_ApplicationId_Status_Subject_Type",
                schema: "Auth",
                table: "AuthAuthorizations",
                columns: new[] { "ApplicationId", "Status", "Subject", "Type" });

            migrationBuilder.CreateIndex(
                name: "IX_AuthMigrations_ConcurrencyToken",
                schema: "Auth",
                table: "AuthMigrations",
                column: "ConcurrencyToken");

            migrationBuilder.CreateIndex(
                name: "IX_AuthMigrations_NameIndex",
                schema: "Auth",
                table: "AuthMigrations",
                column: "MigrationName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AuthPersonalAccessTokens_ConcurrencyToken",
                schema: "Auth",
                table: "AuthPersonalAccessTokens",
                column: "ConcurrencyToken");

            migrationBuilder.CreateIndex(
                name: "IX_AuthPersonalAccessTokens_IsDeleted",
                schema: "Auth",
                table: "AuthPersonalAccessTokens",
                column: "IsDeleted");

            migrationBuilder.CreateIndex(
                name: "IX_AuthRights_ConcurrencyToken",
                schema: "Auth",
                table: "AuthRights",
                column: "ConcurrencyToken");

            migrationBuilder.CreateIndex(
                name: "IX_AuthRights_IsDeleted",
                schema: "Auth",
                table: "AuthRights",
                column: "IsDeleted");

            migrationBuilder.CreateIndex(
                name: "IX_Rights_RightNameIndex",
                schema: "Auth",
                table: "AuthRights",
                column: "NormalizedRightName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AuthRightsHistoryEntries_EntityId",
                schema: "Auth",
                table: "AuthRightsHistoryEntries",
                column: "EntityId");

            migrationBuilder.CreateIndex(
                name: "IX_AuthRoleClaims_ConcurrencyToken",
                schema: "Auth",
                table: "AuthRoleClaims",
                column: "ConcurrencyToken");

            migrationBuilder.CreateIndex(
                name: "IX_AuthRoleClaims_IsDeleted",
                schema: "Auth",
                table: "AuthRoleClaims",
                column: "IsDeleted");

            migrationBuilder.CreateIndex(
                name: "IX_AuthRoleClaims_RoleId",
                schema: "Auth",
                table: "AuthRoleClaims",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "IX_AuthRoleClaimsHistoryEntries_EntityId",
                schema: "Auth",
                table: "AuthRoleClaimsHistoryEntries",
                column: "EntityId");

            migrationBuilder.CreateIndex(
                name: "IX_AuthRoleRightMapping_AuthRoleId_AuthRightId",
                schema: "Auth",
                table: "AuthRoleRightMappings",
                columns: new[] { "AuthRoleId", "AuthRightId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AuthRoleRightMappings_AuthRightId",
                schema: "Auth",
                table: "AuthRoleRightMappings",
                column: "AuthRightId");

            migrationBuilder.CreateIndex(
                name: "IX_AuthRoleRightMappings_ConcurrencyToken",
                schema: "Auth",
                table: "AuthRoleRightMappings",
                column: "ConcurrencyToken");

            migrationBuilder.CreateIndex(
                name: "IX_AuthRoleRights_AuthRightId",
                schema: "Auth",
                table: "AuthRoleRights",
                column: "AuthRightId");

            migrationBuilder.CreateIndex(
                name: "IX_AuthRoleRights_ConcurrencyToken",
                schema: "Auth",
                table: "AuthRoleRights",
                column: "ConcurrencyToken");

            migrationBuilder.CreateIndex(
                name: "IX_AuthRoleRights_IsDeleted",
                schema: "Auth",
                table: "AuthRoleRights",
                column: "IsDeleted");

            migrationBuilder.CreateIndex(
                name: "IX_AuthRoleRights_RoleId_RightId",
                schema: "Auth",
                table: "AuthRoleRights",
                columns: new[] { "AuthRoleId", "AuthRightId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AuthRoleRightsHistoryEntries_EntityId",
                schema: "Auth",
                table: "AuthRoleRightsHistoryEntries",
                column: "EntityId");

            migrationBuilder.CreateIndex(
                name: "IX_AuthRoleRoleRight_ParentRoleId_ChildRoleId",
                schema: "Auth",
                table: "AuthRoleRoleRights",
                columns: new[] { "ParentRoleId", "ChildRoleId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AuthRoleRoleRights_ChildRoleId",
                schema: "Auth",
                table: "AuthRoleRoleRights",
                column: "ChildRoleId");

            migrationBuilder.CreateIndex(
                name: "IX_AuthRoleRoleRights_ConcurrencyToken",
                schema: "Auth",
                table: "AuthRoleRoleRights",
                column: "ConcurrencyToken");

            migrationBuilder.CreateIndex(
                name: "IX_AuthRoleRoleRights_IsDeleted",
                schema: "Auth",
                table: "AuthRoleRoleRights",
                column: "IsDeleted");

            migrationBuilder.CreateIndex(
                name: "IX_AuthRoleRoleRightsHistoryEntries_EntityId",
                schema: "Auth",
                table: "AuthRoleRoleRightsHistoryEntries",
                column: "EntityId");

            migrationBuilder.CreateIndex(
                name: "IX_AuthRoles_ConcurrencyToken",
                schema: "Auth",
                table: "AuthRoles",
                column: "ConcurrencyToken");

            migrationBuilder.CreateIndex(
                name: "IX_AuthRoles_IsDeleted",
                schema: "Auth",
                table: "AuthRoles",
                column: "IsDeleted");

            migrationBuilder.CreateIndex(
                name: "IX_AuthRoles_RoleNameIndex",
                schema: "Auth",
                table: "AuthRoles",
                column: "NormalizedName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AuthRolesHistoryEntries_EntityId",
                schema: "Auth",
                table: "AuthRolesHistoryEntries",
                column: "EntityId");

            migrationBuilder.CreateIndex(
                name: "IX_AuthRoleTranslations_ConcurrencyToken",
                schema: "Auth",
                table: "AuthRoleTranslations",
                column: "ConcurrencyToken");

            migrationBuilder.CreateIndex(
                name: "IX_AuthRoleTranslations_CultureCode",
                schema: "Auth",
                table: "AuthRoleTranslations",
                column: "CultureCode");

            migrationBuilder.CreateIndex(
                name: "IX_AuthRoleTranslations_IsDeleted",
                schema: "Auth",
                table: "AuthRoleTranslations",
                column: "IsDeleted");

            migrationBuilder.CreateIndex(
                name: "IX_AuthRoleTranslations_RoleId_LanguageIndex",
                schema: "Auth",
                table: "AuthRoleTranslations",
                columns: new[] { "AuthRoleId", "CultureCode" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AuthRoleTranslationsHistoryEntries_EntityId",
                schema: "Auth",
                table: "AuthRoleTranslationsHistoryEntries",
                column: "EntityId");

            migrationBuilder.CreateIndex(
                name: "IX_AuthScopes_IsDeleted",
                schema: "Auth",
                table: "AuthScopes",
                column: "IsDeleted");

            migrationBuilder.CreateIndex(
                name: "IX_AuthScopes_Name",
                schema: "Auth",
                table: "AuthScopes",
                column: "Name",
                unique: true,
                filter: "[Name] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_AuthScopesHistoryEntries_EntityId",
                schema: "Auth",
                table: "AuthScopesHistoryEntries",
                column: "EntityId");

            migrationBuilder.CreateIndex(
                name: "IX_AuthTokens_ApplicationId_Status_Subject_Type",
                schema: "Auth",
                table: "AuthTokens",
                columns: new[] { "ApplicationId", "Status", "Subject", "Type" });

            migrationBuilder.CreateIndex(
                name: "IX_AuthTokens_AuthorizationId",
                schema: "Auth",
                table: "AuthTokens",
                column: "AuthorizationId");

            migrationBuilder.CreateIndex(
                name: "IX_AuthTokens_ReferenceId",
                schema: "Auth",
                table: "AuthTokens",
                column: "ReferenceId",
                unique: true,
                filter: "[ReferenceId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_AuthUserClaims_ConcurrencyToken",
                schema: "Auth",
                table: "AuthUserClaims",
                column: "ConcurrencyToken");

            migrationBuilder.CreateIndex(
                name: "IX_AuthUserClaims_IsDeleted",
                schema: "Auth",
                table: "AuthUserClaims",
                column: "IsDeleted");

            migrationBuilder.CreateIndex(
                name: "IX_AuthUserClaims_UserId",
                schema: "Auth",
                table: "AuthUserClaims",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_AuthUserClaimsHistoryEntries_EntityId",
                schema: "Auth",
                table: "AuthUserClaimsHistoryEntries",
                column: "EntityId");

            migrationBuilder.CreateIndex(
                name: "IX_AuthUserLogins_UserId",
                schema: "Auth",
                table: "AuthUserLogins",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_AuthUserRoles_ConcurrencyToken",
                schema: "Auth",
                table: "AuthUserRoles",
                column: "ConcurrencyToken");

            migrationBuilder.CreateIndex(
                name: "IX_AuthUserRoles_IsDeleted",
                schema: "Auth",
                table: "AuthUserRoles",
                column: "IsDeleted");

            migrationBuilder.CreateIndex(
                name: "IX_AuthUserRoles_RoleId",
                schema: "Auth",
                table: "AuthUserRoles",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "IX_AuthUserRoles_UserId",
                schema: "Auth",
                table: "AuthUserRoles",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_AuthUserRolesHistoryEntries_EntityId",
                schema: "Auth",
                table: "AuthUserRolesHistoryEntries",
                column: "EntityId");

            migrationBuilder.CreateIndex(
                name: "IX_AuthUsers_ConcurrencyToken",
                schema: "Auth",
                table: "AuthUsers",
                column: "ConcurrencyToken");

            migrationBuilder.CreateIndex(
                name: "IX_AuthUsers_EmailIndex",
                schema: "Auth",
                table: "AuthUsers",
                column: "NormalizedEmail",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AuthUsers_IsDeleted",
                schema: "Auth",
                table: "AuthUsers",
                column: "IsDeleted");

            migrationBuilder.CreateIndex(
                name: "IX_AuthUsers_UserNameIndex",
                schema: "Auth",
                table: "AuthUsers",
                column: "NormalizedUserName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AuthUsersHistoryEntries_EntityId",
                schema: "Auth",
                table: "AuthUsersHistoryEntries",
                column: "EntityId");

            migrationBuilder.CreateIndex(
                name: "IX_AuthUserTenantRoles_AuthRoleId",
                schema: "Auth",
                table: "AuthUserTenantRoles",
                column: "AuthRoleId");

            migrationBuilder.CreateIndex(
                name: "IX_AuthUserTenantRoles_AuthUserTenantId_AuthRoleId",
                schema: "Auth",
                table: "AuthUserTenantRoles",
                columns: new[] { "AuthUserTenantId", "AuthRoleId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AuthUserTenantRoles_ConcurrencyToken",
                schema: "Auth",
                table: "AuthUserTenantRoles",
                column: "ConcurrencyToken");

            migrationBuilder.CreateIndex(
                name: "IX_AuthUserTenantRoles_IsDeleted",
                schema: "Auth",
                table: "AuthUserTenantRoles",
                column: "IsDeleted");

            migrationBuilder.CreateIndex(
                name: "IX_AuthUserTenantRolesHistoryEntries_EntityId",
                schema: "Auth",
                table: "AuthUserTenantRolesHistoryEntries",
                column: "EntityId");

            migrationBuilder.CreateIndex(
                name: "IX_AuthUserTenants_AuthUserId_TenantId",
                schema: "Auth",
                table: "AuthUserTenants",
                columns: new[] { "AuthUserId", "TenantId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AuthUserTenants_ConcurrencyToken",
                schema: "Auth",
                table: "AuthUserTenants",
                column: "ConcurrencyToken");

            migrationBuilder.CreateIndex(
                name: "IX_AuthUserTenants_IsDeleted",
                schema: "Auth",
                table: "AuthUserTenants",
                column: "IsDeleted");

            migrationBuilder.CreateIndex(
                name: "IX_AuthUserTenants_TenantId",
                schema: "Auth",
                table: "AuthUserTenants",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_AuthUserTenantsHistoryEntries_EntityId",
                schema: "Auth",
                table: "AuthUserTenantsHistoryEntries",
                column: "EntityId");

            migrationBuilder.CreateIndex(
                name: "IX_AuthUserTokens_UserId",
                schema: "Auth",
                table: "AuthUserTokens",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_Tenants_ConcurrencyToken",
                schema: "Auth",
                table: "Tenants",
                column: "ConcurrencyToken");

            migrationBuilder.CreateIndex(
                name: "IX_Tenants_IsDeleted",
                schema: "Auth",
                table: "Tenants",
                column: "IsDeleted");

            migrationBuilder.CreateIndex(
                name: "IX_Tenants_TenantNameIndex",
                schema: "Auth",
                table: "Tenants",
                column: "NormalizedTenantName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TenantsHistoryEntries_EntityId",
                schema: "Auth",
                table: "TenantsHistoryEntries",
                column: "EntityId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AuthApplicationsHistoryEntries",
                schema: "Auth");

            migrationBuilder.DropTable(
                name: "AuthMigrations",
                schema: "Auth");

            migrationBuilder.DropTable(
                name: "AuthPersonalAccessTokens",
                schema: "Auth");

            migrationBuilder.DropTable(
                name: "AuthRightsHistoryEntries",
                schema: "Auth");

            migrationBuilder.DropTable(
                name: "AuthRoleClaimsHistoryEntries",
                schema: "Auth");

            migrationBuilder.DropTable(
                name: "AuthRoleRightMappings",
                schema: "Auth");

            migrationBuilder.DropTable(
                name: "AuthRoleRightsHistoryEntries",
                schema: "Auth");

            migrationBuilder.DropTable(
                name: "AuthRoleRoleRightsHistoryEntries",
                schema: "Auth");

            migrationBuilder.DropTable(
                name: "AuthRolesHistoryEntries",
                schema: "Auth");

            migrationBuilder.DropTable(
                name: "AuthRoleTranslationsHistoryEntries",
                schema: "Auth");

            migrationBuilder.DropTable(
                name: "AuthScopesHistoryEntries",
                schema: "Auth");

            migrationBuilder.DropTable(
                name: "AuthTokens",
                schema: "Auth");

            migrationBuilder.DropTable(
                name: "AuthUserClaimsHistoryEntries",
                schema: "Auth");

            migrationBuilder.DropTable(
                name: "AuthUserLogins",
                schema: "Auth");

            migrationBuilder.DropTable(
                name: "AuthUserRolesHistoryEntries",
                schema: "Auth");

            migrationBuilder.DropTable(
                name: "AuthUsersHistoryEntries",
                schema: "Auth");

            migrationBuilder.DropTable(
                name: "AuthUserTenantRolesHistoryEntries",
                schema: "Auth");

            migrationBuilder.DropTable(
                name: "AuthUserTenantsHistoryEntries",
                schema: "Auth");

            migrationBuilder.DropTable(
                name: "AuthUserTokens",
                schema: "Auth");

            migrationBuilder.DropTable(
                name: "TenantsHistoryEntries",
                schema: "Auth");

            migrationBuilder.DropTable(
                name: "AuthRoleClaims",
                schema: "Auth");

            migrationBuilder.DropTable(
                name: "AuthRoleRights",
                schema: "Auth");

            migrationBuilder.DropTable(
                name: "AuthRoleRoleRights",
                schema: "Auth");

            migrationBuilder.DropTable(
                name: "AuthRoleTranslations",
                schema: "Auth");

            migrationBuilder.DropTable(
                name: "AuthScopes",
                schema: "Auth");

            migrationBuilder.DropTable(
                name: "AuthAuthorizations",
                schema: "Auth");

            migrationBuilder.DropTable(
                name: "AuthUserClaims",
                schema: "Auth");

            migrationBuilder.DropTable(
                name: "AuthUserRoles",
                schema: "Auth");

            migrationBuilder.DropTable(
                name: "AuthUserTenantRoles",
                schema: "Auth");

            migrationBuilder.DropTable(
                name: "AuthRights",
                schema: "Auth");

            migrationBuilder.DropTable(
                name: "AuthApplications",
                schema: "Auth");

            migrationBuilder.DropTable(
                name: "AuthRoles",
                schema: "Auth");

            migrationBuilder.DropTable(
                name: "AuthUserTenants",
                schema: "Auth");

            migrationBuilder.DropTable(
                name: "AuthUsers",
                schema: "Auth");

            migrationBuilder.DropTable(
                name: "Tenants",
                schema: "Auth");
        }
    }
}
