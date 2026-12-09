using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Parking.Api.Migrations
{
    /// <inheritdoc />
    public partial class ParkingOrders : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "parking_orders",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    request_key = table.Column<Guid>(type: "uuid", nullable: false),
                    merchant_order_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    vehicle_id = table.Column<Guid>(type: "uuid", nullable: false),
                    parking_zone_id = table.Column<Guid>(type: "uuid", nullable: false),
                    duration_minutes = table.Column<int>(type: "integer", nullable: false),
                    amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    currency = table.Column<string>(type: "character(3)", fixedLength: true, maxLength: 3, nullable: false),
                    status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_parking_orders", x => x.id);
                    table.ForeignKey(
                        name: "fk_parking_orders_parking_zones_parking_zone_id",
                        column: x => x.parking_zone_id,
                        principalTable: "parking_zones",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_parking_orders_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_parking_orders_vehicles_vehicle_id",
                        column: x => x.vehicle_id,
                        principalTable: "vehicles",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "payment_records",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    parking_order_id = table.Column<Guid>(type: "uuid", nullable: false),
                    psp_transaction_id = table.Column<Guid>(type: "uuid", nullable: false),
                    checkout_url = table.Column<string>(type: "text", nullable: false),
                    global_transaction_id = table.Column<string>(type: "text", nullable: true),
                    payment_method = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    currency = table.Column<string>(type: "character(3)", fixedLength: true, maxLength: 3, nullable: false),
                    status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_payment_records", x => x.id);
                    table.ForeignKey(
                        name: "fk_payment_records_parking_orders_parking_order_id",
                        column: x => x.parking_order_id,
                        principalTable: "parking_orders",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_parking_orders_merchant_order_id",
                table: "parking_orders",
                column: "merchant_order_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_parking_orders_parking_zone_id",
                table: "parking_orders",
                column: "parking_zone_id");

            migrationBuilder.CreateIndex(
                name: "ix_parking_orders_user_id_request_key",
                table: "parking_orders",
                columns: new[] { "user_id", "request_key" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_parking_orders_vehicle_id",
                table: "parking_orders",
                column: "vehicle_id");

            migrationBuilder.CreateIndex(
                name: "ix_payment_records_parking_order_id",
                table: "payment_records",
                column: "parking_order_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_payment_records_psp_transaction_id",
                table: "payment_records",
                column: "psp_transaction_id",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "payment_records");

            migrationBuilder.DropTable(
                name: "parking_orders");
        }
    }
}
