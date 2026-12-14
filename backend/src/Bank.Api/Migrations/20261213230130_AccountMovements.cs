using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Bank.Api.Migrations
{
    /// <inheritdoc />
    public partial class AccountMovements : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "amount_rsd",
                table: "payment_requests",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "card_last4",
                table: "payment_requests",
                type: "character(4)",
                fixedLength: true,
                maxLength: 4,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "card_scheme",
                table: "payment_requests",
                type: "character varying(16)",
                maxLength: 16,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "decline_reason",
                table: "payment_requests",
                type: "character varying(40)",
                maxLength: 40,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "exchange_rate",
                table: "payment_requests",
                type: "numeric(18,8)",
                precision: 18,
                scale: 8,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "notification_attempts",
                table: "payment_requests",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "notification_due_at",
                table: "payment_requests",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "account_movements",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    account_id = table.Column<Guid>(type: "uuid", nullable: false),
                    amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    type = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    global_transaction_id = table.Column<string>(type: "text", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_account_movements", x => x.id);
                    table.CheckConstraint("ck_account_movements_amount", "(type = 'RESERVATION' AND amount < 0) OR (type = 'CREDIT' AND amount > 0)");
                    table.ForeignKey(
                        name: "fk_account_movements_accounts_account_id",
                        column: x => x.account_id,
                        principalTable: "accounts",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_payment_requests_notification_due_at",
                table: "payment_requests",
                column: "notification_due_at",
                filter: "notification_due_at IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ix_account_movements_account_id",
                table: "account_movements",
                column: "account_id");

            migrationBuilder.CreateIndex(
                name: "ix_account_movements_global_transaction_id_account_id_type",
                table: "account_movements",
                columns: new[] { "global_transaction_id", "account_id", "type" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "account_movements");

            migrationBuilder.DropIndex(
                name: "ix_payment_requests_notification_due_at",
                table: "payment_requests");

            migrationBuilder.DropColumn(
                name: "amount_rsd",
                table: "payment_requests");

            migrationBuilder.DropColumn(
                name: "card_last4",
                table: "payment_requests");

            migrationBuilder.DropColumn(
                name: "card_scheme",
                table: "payment_requests");

            migrationBuilder.DropColumn(
                name: "decline_reason",
                table: "payment_requests");

            migrationBuilder.DropColumn(
                name: "exchange_rate",
                table: "payment_requests");

            migrationBuilder.DropColumn(
                name: "notification_attempts",
                table: "payment_requests");

            migrationBuilder.DropColumn(
                name: "notification_due_at",
                table: "payment_requests");
        }
    }
}
