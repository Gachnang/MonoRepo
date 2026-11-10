using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Gachnang.UrlShortener.Migrations
{
    /// <inheritdoc />
    public partial class Initial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "UrlShortener");

            migrationBuilder.CreateTable(
                name: "ShortUrls",
                schema: "UrlShortener",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ConcurrencyToken = table.Column<long>(type: "bigint", rowVersion: true, nullable: false, defaultValueSql: "DATEDIFF_BIG(MICROSECOND, '2002-06-13', SYSUTCDATETIME())"),
                    CreationTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatorId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletionTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    DeleterId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    LastModificationTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    LastModifierId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Name = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    ShortenedUrl = table.Column<string>(type: "nvarchar(12)", maxLength: 12, nullable: false),
                    LongUrl = table.Column<string>(type: "nvarchar(2048)", maxLength: 2048, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ShortUrls", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ShortUrlsHistoryEntries",
                schema: "UrlShortener",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWSEQUENTIALID()"),
                    EntityId = table.Column<long>(type: "bigint", nullable: false),
                    TraceId = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    SpanId = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    ParentId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    PreviousValues = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreationTime = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatorId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ShortUrlsHistoryEntries", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ShortUrlsHistoryEntries_ShortUrls_EntityId",
                        column: x => x.EntityId,
                        principalSchema: "UrlShortener",
                        principalTable: "ShortUrls",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ShortUrls_ConcurrencyToken",
                schema: "UrlShortener",
                table: "ShortUrls",
                column: "ConcurrencyToken");

            migrationBuilder.CreateIndex(
                name: "IX_ShortUrls_IsDeleted",
                schema: "UrlShortener",
                table: "ShortUrls",
                column: "IsDeleted");

            migrationBuilder.CreateIndex(
                name: "IX_ShortUrls_ShortenedUrl",
                schema: "UrlShortener",
                table: "ShortUrls",
                column: "ShortenedUrl",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ShortUrlsHistoryEntries_EntityId",
                schema: "UrlShortener",
                table: "ShortUrlsHistoryEntries",
                column: "EntityId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ShortUrlsHistoryEntries",
                schema: "UrlShortener");

            migrationBuilder.DropTable(
                name: "ShortUrls",
                schema: "UrlShortener");
        }
    }
}
