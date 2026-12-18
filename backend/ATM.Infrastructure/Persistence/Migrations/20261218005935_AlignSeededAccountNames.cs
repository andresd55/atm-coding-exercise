using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ATM.Infrastructure.Persistence.Migrations;

public partial class AlignSeededAccountNames : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("UPDATE Accounts SET Name = 'Checking' WHERE Id = '11111111-1111-1111-1111-111111111111';");
        migrationBuilder.Sql("UPDATE Accounts SET Name = 'Savings' WHERE Id = '22222222-2222-2222-2222-222222222222';");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("UPDATE Accounts SET Name = 'Cuenta 1' WHERE Id = '11111111-1111-1111-1111-111111111111';");
        migrationBuilder.Sql("UPDATE Accounts SET Name = 'Cuenta 2' WHERE Id = '22222222-2222-2222-2222-222222222222';");
    }
}
