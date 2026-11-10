using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Gachnang.Core.Migrations
{
    /// <inheritdoc />
    public partial class Initial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "TestEntities",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWSEQUENTIALID()"),
                    ConcurrencyToken = table.Column<long>(type: "bigint", rowVersion: true, nullable: false, defaultValueSql: "DATEDIFF_BIG(MICROSECOND, '2002-06-13', SYSUTCDATETIME())"),
                    CreationTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatorId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletionTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    DeleterId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    LastModificationTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    LastModifierId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Value = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TestEntities", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "TestEntitiesOwnedByTenant",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWSEQUENTIALID()"),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Value = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TestEntitiesOwnedByTenant", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "TestEntitiesOwnedByUser",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWSEQUENTIALID()"),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Value = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TestEntitiesOwnedByUser", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "TestEntityGuid",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWSEQUENTIALID()"),
                    Value = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletionTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TestEntityGuid", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "TestEntitiesHistoryEntries",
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
                    table.PrimaryKey("PK_TestEntitiesHistoryEntries", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TestEntitiesHistoryEntries_TestEntities_EntityId",
                        column: x => x.EntityId,
                        principalTable: "TestEntities",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "TestEntitiesOwnedByTenantHistoryEntries",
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
                    table.PrimaryKey("PK_TestEntitiesOwnedByTenantHistoryEntries", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TestEntitiesOwnedByTenantHistoryEntries_TestEntitiesOwnedByTenant_EntityId",
                        column: x => x.EntityId,
                        principalTable: "TestEntitiesOwnedByTenant",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "TestEntitiesOwnedByUserHistoryEntries",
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
                    table.PrimaryKey("PK_TestEntitiesOwnedByUserHistoryEntries", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TestEntitiesOwnedByUserHistoryEntries_TestEntitiesOwnedByUser_EntityId",
                        column: x => x.EntityId,
                        principalTable: "TestEntitiesOwnedByUser",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_TestEntities_ConcurrencyToken",
                table: "TestEntities",
                column: "ConcurrencyToken");

            migrationBuilder.CreateIndex(
                name: "IX_TestEntities_IsDeleted",
                table: "TestEntities",
                column: "IsDeleted");

            migrationBuilder.CreateIndex(
                name: "IX_TestEntitiesHistoryEntries_EntityId",
                table: "TestEntitiesHistoryEntries",
                column: "EntityId");

            migrationBuilder.CreateIndex(
                name: "IX_TestEntitiesOwnedByTenant_TenantId",
                table: "TestEntitiesOwnedByTenant",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_TestEntitiesOwnedByTenantHistoryEntries_EntityId",
                table: "TestEntitiesOwnedByTenantHistoryEntries",
                column: "EntityId");

            migrationBuilder.CreateIndex(
                name: "IX_TestEntitiesOwnedByUser_UserId",
                table: "TestEntitiesOwnedByUser",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_TestEntitiesOwnedByUserHistoryEntries_EntityId",
                table: "TestEntitiesOwnedByUserHistoryEntries",
                column: "EntityId");

            migrationBuilder.CreateIndex(
                name: "IX_TestEntityGuid_IsDeleted",
                table: "TestEntityGuid",
                column: "IsDeleted");

            migrationBuilder.CreateIndex(
                name: "IX_TestEntityGuid_TenantId",
                table: "TestEntityGuid",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_TestEntityGuid_UserId",
                table: "TestEntityGuid",
                column: "UserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "TestEntitiesHistoryEntries");

            migrationBuilder.DropTable(
                name: "TestEntitiesOwnedByTenantHistoryEntries");

            migrationBuilder.DropTable(
                name: "TestEntitiesOwnedByUserHistoryEntries");

            migrationBuilder.DropTable(
                name: "TestEntityGuid");

            migrationBuilder.DropTable(
                name: "TestEntities");

            migrationBuilder.DropTable(
                name: "TestEntitiesOwnedByTenant");

            migrationBuilder.DropTable(
                name: "TestEntitiesOwnedByUser");
        }
    }
}
