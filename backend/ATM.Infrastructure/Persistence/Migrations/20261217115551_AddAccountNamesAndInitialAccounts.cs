using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ATM.Infrastructure.Persistence.Migrations;

public partial class AddAccountNamesAndInitialAccounts : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "Name",
            table: "Accounts",
            type: "TEXT",
            nullable: false,
            defaultValue: "Cuenta existente");

        migrationBuilder.InsertData(
            table: "Accounts",
            columns: new[] { "Id", "Name", "Balance" },
            values: new object[,]
            {
                {
                    new Guid("11111111-1111-1111-1111-111111111111"),
                    "Cuenta 1",
                    0L
                },
                {
                    new Guid("22222222-2222-2222-2222-222222222222"),
                    "Cuenta 2",
                    0L
                }
            });
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DeleteData(
            table: "Accounts",
            keyColumn: "Id",
            keyValues: new object[]
            {
                new Guid("11111111-1111-1111-1111-111111111111"),
                new Guid("22222222-2222-2222-2222-222222222222")
            });

        migrationBuilder.DropColumn(
            name: "Name",
            table: "Accounts");
    }
}
