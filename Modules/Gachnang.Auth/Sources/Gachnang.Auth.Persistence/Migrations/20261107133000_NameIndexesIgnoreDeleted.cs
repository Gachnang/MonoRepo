using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Gachnang.Auth.Migrations;

/// <inheritdoc />
public partial class NameIndexesIgnoreDeleted : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        // the name of a soft-deleted right or role must stay reusable, so uniqueness only spans living rows
        migrationBuilder.DropIndex(
            name: "IX_Rights_RightNameIndex",
            schema: "Auth",
            table: "AuthRights");

        migrationBuilder.DropIndex(
            name: "IX_AuthRoles_RoleNameIndex",
            schema: "Auth",
            table: "AuthRoles");

        migrationBuilder.CreateIndex(
            name: "IX_Rights_RightNameIndex",
            schema: "Auth",
            table: "AuthRights",
            column: "NormalizedRightName",
            unique: true,
            filter: "[IsDeleted] = 0");

        migrationBuilder.CreateIndex(
            name: "IX_AuthRoles_RoleNameIndex",
            schema: "Auth",
            table: "AuthRoles",
            column: "NormalizedName",
            unique: true,
            filter: "[IsDeleted] = 0");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        // not reversible once the reuse behaviour is in use: a live and a deleted row may share a name, so recreating
        // the unfiltered unique index fails on duplicate keys
        migrationBuilder.DropIndex(
            name: "IX_Rights_RightNameIndex",
            schema: "Auth",
            table: "AuthRights");

        migrationBuilder.DropIndex(
            name: "IX_AuthRoles_RoleNameIndex",
            schema: "Auth",
            table: "AuthRoles");

        migrationBuilder.CreateIndex(
            name: "IX_Rights_RightNameIndex",
            schema: "Auth",
            table: "AuthRights",
            column: "NormalizedRightName",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_AuthRoles_RoleNameIndex",
            schema: "Auth",
            table: "AuthRoles",
            column: "NormalizedName",
            unique: true);
    }
}
