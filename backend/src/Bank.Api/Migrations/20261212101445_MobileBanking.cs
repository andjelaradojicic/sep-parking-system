using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Bank.Api.Migrations
{
    /// <inheritdoc />
    public partial class MobileBanking : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "owner_customer_id",
                table: "accounts",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "bank_customers",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    username = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    password_hash = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    full_name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_bank_customers", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "qr_payments",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    reference = table.Column<string>(type: "character varying(24)", maxLength: 24, nullable: false),
                    payer_account_id = table.Column<Guid>(type: "uuid", nullable: false),
                    recipient_account_number = table.Column<string>(type: "character(18)", fixedLength: true, maxLength: 18, nullable: false),
                    amount_rsd = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    status = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    global_transaction_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    acquirer_timestamp = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_qr_payments", x => x.id);
                    table.CheckConstraint("ck_qr_payments_amount", "amount_rsd > 0");
                    table.ForeignKey(
                        name: "fk_qr_payments_accounts_payer_account_id",
                        column: x => x.payer_account_id,
                        principalTable: "accounts",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_accounts_owner_customer_id",
                table: "accounts",
                column: "owner_customer_id");

            migrationBuilder.CreateIndex(
                name: "ix_bank_customers_username",
                table: "bank_customers",
                column: "username",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_qr_payments_global_transaction_id",
                table: "qr_payments",
                column: "global_transaction_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_qr_payments_payer_account_id",
                table: "qr_payments",
                column: "payer_account_id");

            migrationBuilder.CreateIndex(
                name: "ix_qr_payments_reference",
                table: "qr_payments",
                column: "reference",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "fk_accounts_bank_customers_owner_customer_id",
                table: "accounts",
                column: "owner_customer_id",
                principalTable: "bank_customers",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_accounts_bank_customers_owner_customer_id",
                table: "accounts");

            migrationBuilder.DropTable(
                name: "bank_customers");

            migrationBuilder.DropTable(
                name: "qr_payments");

            migrationBuilder.DropIndex(
                name: "ix_accounts_owner_customer_id",
                table: "accounts");

            migrationBuilder.DropColumn(
                name: "owner_customer_id",
                table: "accounts");
        }
    }
}
