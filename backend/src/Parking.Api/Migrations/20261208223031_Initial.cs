using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Parking.Api.Migrations
{
    /// <inheritdoc />
    public partial class Initial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "parking_zones",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    description = table.Column<string>(type: "text", nullable: false),
                    price_per_hour = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    currency = table.Column<string>(type: "character(3)", fixedLength: true, maxLength: 3, nullable: false),
                    min_duration_minutes = table.Column<int>(type: "integer", nullable: false),
                    max_duration_minutes = table.Column<int>(type: "integer", nullable: false),
                    duration_step_minutes = table.Column<int>(type: "integer", nullable: false),
                    billing_start_time = table.Column<TimeOnly>(type: "time without time zone", nullable: false),
                    billing_end_time = table.Column<TimeOnly>(type: "time without time zone", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_parking_zones", x => x.id);
                    table.CheckConstraint("ck_parking_zones_currency", "currency IN ('RSD', 'EUR')");
                    table.CheckConstraint("ck_parking_zones_duration", "min_duration_minutes > 0 AND min_duration_minutes <= max_duration_minutes\nAND duration_step_minutes > 0\nAND min_duration_minutes % NULLIF(duration_step_minutes, 0) = 0\nAND max_duration_minutes % NULLIF(duration_step_minutes, 0) = 0");
                    table.CheckConstraint("ck_parking_zones_price", "price_per_hour > 0");
                });

            migrationBuilder.InsertData(
                table: "parking_zones",
                columns: new[] { "id", "billing_end_time", "billing_start_time", "currency", "description", "duration_step_minutes", "is_active", "max_duration_minutes", "min_duration_minutes", "name", "price_per_hour" },
                values: new object[,]
                {
                    { new Guid("3c792a11-1816-44e8-955d-f4f69ef4d9d0"), new TimeOnly(20, 0, 0), new TimeOnly(8, 0, 0), "RSD", "Parkiranje u širem centru.", 60, true, 240, 60, "Zona 2 — Širi centar", 80m },
                    { new Guid("befbad77-f110-4d3a-8059-d1ba3381e9f5"), new TimeOnly(21, 0, 0), new TimeOnly(7, 0, 0), "RSD", "Kratkotrajno parkiranje u centru.", 30, true, 120, 30, "Zona 1 — Centar", 120m },
                    { new Guid("e859e3ca-0e77-44f8-9204-ad8b60fe3d7c"), new TimeOnly(23, 0, 0), new TimeOnly(6, 0, 0), "EUR", "Demo garaža sa cenom u evrima.", 15, true, 360, 15, "Zona 3 — Garaža", 2.50m }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "parking_zones");
        }
    }
}
