using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Psp.Api.Migrations
{
    /// <inheritdoc />
    public partial class PaymentAttempts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "acquirer_timestamp",
                table: "psp_transactions",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "global_transaction_id",
                table: "psp_transactions",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "bank_merchant_id",
                table: "merchants",
                type: "character varying(32)",
                maxLength: 32,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "payment_attempts",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    psp_transaction_id = table.Column<Guid>(type: "uuid", nullable: false),
                    stan = table.Column<string>(type: "character(6)", fixedLength: true, maxLength: 6, nullable: false),
                    psp_timestamp = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    bank_payment_id = table.Column<Guid>(type: "uuid", nullable: true),
                    payment_url = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    status = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    anomaly = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    attempted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    completed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_payment_attempts", x => x.id);
                    table.ForeignKey(
                        name: "fk_payment_attempts_transactions_psp_transaction_id",
                        column: x => x.psp_transaction_id,
                        principalTable: "psp_transactions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_payment_attempts_psp_transaction_id",
                table: "payment_attempts",
                column: "psp_transaction_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_payment_attempts_stan_psp_timestamp",
                table: "payment_attempts",
                columns: new[] { "stan", "psp_timestamp" });

            // STAN must be unique per (UTC) day; EF cannot express an index on an expression.
            migrationBuilder.Sql(
                "CREATE UNIQUE INDEX ix_payment_attempts_stan_day " +
                "ON payment_attempts (stan, ((psp_timestamp AT TIME ZONE 'UTC')::date));");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "payment_attempts");

            migrationBuilder.DropColumn(
                name: "acquirer_timestamp",
                table: "psp_transactions");

            migrationBuilder.DropColumn(
                name: "global_transaction_id",
                table: "psp_transactions");

            migrationBuilder.DropColumn(
                name: "bank_merchant_id",
                table: "merchants");
        }
    }
}
