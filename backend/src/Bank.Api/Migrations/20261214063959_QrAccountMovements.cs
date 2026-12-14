using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Bank.Api.Migrations
{
    /// <inheritdoc />
    public partial class QrAccountMovements : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_account_movements_amount",
                table: "account_movements");

            migrationBuilder.AddCheckConstraint(
                name: "ck_account_movements_amount",
                table: "account_movements",
                sql: "(type IN ('RESERVATION', 'DEBIT') AND amount < 0) OR (type = 'CREDIT' AND amount > 0)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_account_movements_amount",
                table: "account_movements");

            migrationBuilder.AddCheckConstraint(
                name: "ck_account_movements_amount",
                table: "account_movements",
                sql: "(type = 'RESERVATION' AND amount < 0) OR (type = 'CREDIT' AND amount > 0)");
        }
    }
}
