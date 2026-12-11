using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Bank.Api.Migrations
{
    /// <inheritdoc />
    public partial class PaymentRequests : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_bank_merchants_bank_merchant_id",
                table: "bank_merchants");

            migrationBuilder.AddUniqueConstraint(
                name: "ak_bank_merchants_bank_merchant_id",
                table: "bank_merchants",
                column: "bank_merchant_id");

            migrationBuilder.CreateTable(
                name: "payment_requests",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    payment_id = table.Column<Guid>(type: "uuid", nullable: false),
                    bank_merchant_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    stan = table.Column<string>(type: "character(6)", fixedLength: true, maxLength: 6, nullable: false),
                    psp_timestamp = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    currency = table.Column<string>(type: "character(3)", fixedLength: true, maxLength: 3, nullable: false),
                    return_url = table.Column<string>(type: "text", nullable: false),
                    expires_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    status = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    attempt_used = table.Column<bool>(type: "boolean", nullable: false),
                    global_transaction_id = table.Column<string>(type: "text", nullable: true),
                    acquirer_timestamp = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_payment_requests", x => x.id);
                    table.ForeignKey(
                        name: "fk_payment_requests_bank_merchants_bank_merchant_id",
                        column: x => x.bank_merchant_id,
                        principalTable: "bank_merchants",
                        principalColumn: "bank_merchant_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_payment_requests_global_transaction_id",
                table: "payment_requests",
                column: "global_transaction_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_payment_requests_merchant_stan_timestamp",
                table: "payment_requests",
                columns: new[] { "bank_merchant_id", "stan", "psp_timestamp" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_payment_requests_payment_id",
                table: "payment_requests",
                column: "payment_id",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "payment_requests");

            migrationBuilder.DropUniqueConstraint(
                name: "ak_bank_merchants_bank_merchant_id",
                table: "bank_merchants");

            migrationBuilder.CreateIndex(
                name: "ix_bank_merchants_bank_merchant_id",
                table: "bank_merchants",
                column: "bank_merchant_id",
                unique: true);
        }
    }
}
