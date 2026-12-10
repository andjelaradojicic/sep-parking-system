using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Psp.Api.Migrations
{
    /// <inheritdoc />
    public partial class QrPaymentData : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "bank_account_number",
                table: "merchants",
                type: "character(18)",
                fixedLength: true,
                maxLength: 18,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "recipient_name",
                table: "merchants",
                type: "character varying(70)",
                maxLength: 70,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "qr_payment_data",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    psp_transaction_id = table.Column<Guid>(type: "uuid", nullable: false),
                    qr_payload = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    reference = table.Column<string>(type: "character varying(24)", maxLength: 24, nullable: false),
                    original_amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    original_currency = table.Column<string>(type: "character(3)", fixedLength: true, maxLength: 3, nullable: false),
                    exchange_rate = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: false),
                    exchange_rate_source = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    amount_rsd = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    expires_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_qr_payment_data", x => x.id);
                    table.ForeignKey(
                        name: "fk_qr_payment_data_psp_transactions_psp_transaction_id",
                        column: x => x.psp_transaction_id,
                        principalTable: "psp_transactions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_qr_payment_data_psp_transaction_id",
                table: "qr_payment_data",
                column: "psp_transaction_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_qr_payment_data_reference",
                table: "qr_payment_data",
                column: "reference",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "qr_payment_data");

            migrationBuilder.DropColumn(
                name: "bank_account_number",
                table: "merchants");

            migrationBuilder.DropColumn(
                name: "recipient_name",
                table: "merchants");
        }
    }
}
