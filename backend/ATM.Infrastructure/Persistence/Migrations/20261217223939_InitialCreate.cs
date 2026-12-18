using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace ATM.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Accounts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    Name = table.Column<string>(type: "TEXT", nullable: false),
                    Balance = table.Column<long>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Accounts", x => x.Id);
                    table.CheckConstraint("CK_Accounts_Balance_NonNegative", "\"Balance\" >= 0");
                });

            migrationBuilder.CreateTable(
                name: "Transactions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    Type = table.Column<int>(type: "INTEGER", nullable: false),
                    Amount = table.Column<long>(type: "INTEGER", nullable: false),
                    SourceAccountId = table.Column<Guid>(type: "TEXT", nullable: true),
                    DestinationAccountId = table.Column<Guid>(type: "TEXT", nullable: true),
                    CreatedAtUtc = table.Column<long>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Transactions", x => x.Id);
                    table.CheckConstraint("CK_Transactions_ValidData", "(\"Amount\" > 0)\r\nAND\r\n(\r\n    (\"Type\" = 1\r\n        AND \"SourceAccountId\" IS NULL\r\n        AND \"DestinationAccountId\" IS NOT NULL)\r\n    OR\r\n    (\"Type\" = 2\r\n        AND \"SourceAccountId\" IS NOT NULL\r\n        AND \"DestinationAccountId\" IS NULL)\r\n    OR\r\n    (\"Type\" = 3\r\n        AND \"SourceAccountId\" IS NOT NULL\r\n        AND \"DestinationAccountId\" IS NOT NULL\r\n        AND \"SourceAccountId\" <> \"DestinationAccountId\")\r\n)");
                    table.ForeignKey(
                        name: "FK_Transactions_Accounts_DestinationAccountId",
                        column: x => x.DestinationAccountId,
                        principalTable: "Accounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Transactions_Accounts_SourceAccountId",
                        column: x => x.SourceAccountId,
                        principalTable: "Accounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "Accounts",
                columns: new[] { "Id", "Balance", "Name" },
                values: new object[,]
                {
                    { new Guid("11111111-1111-1111-1111-111111111111"), 0L, "Checking" },
                    { new Guid("22222222-2222-2222-2222-222222222222"), 0L, "Savings" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Transactions_DestinationAccountId_CreatedAtUtc_Id",
                table: "Transactions",
                columns: new[] { "DestinationAccountId", "CreatedAtUtc", "Id" },
                descending: new[] { false, true, true });

            migrationBuilder.CreateIndex(
                name: "IX_Transactions_SourceAccountId_CreatedAtUtc_Id",
                table: "Transactions",
                columns: new[] { "SourceAccountId", "CreatedAtUtc", "Id" },
                descending: new[] { false, true, true });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Transactions");

            migrationBuilder.DropTable(
                name: "Accounts");
        }
    }
}
