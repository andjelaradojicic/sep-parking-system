using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Parking.Api.Migrations
{
    /// <inheritdoc />
    public partial class UpdateParkingZoneDisplayNames : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "parking_zones",
                keyColumn: "id",
                keyValue: new Guid("3c792a11-1816-44e8-955d-f4f69ef4d9d0"),
                column: "name",
                value: "Crvena zona");

            migrationBuilder.UpdateData(
                table: "parking_zones",
                keyColumn: "id",
                keyValue: new Guid("befbad77-f110-4d3a-8059-d1ba3381e9f5"),
                column: "name",
                value: "Extra zona — Centar");

            migrationBuilder.UpdateData(
                table: "parking_zones",
                keyColumn: "id",
                keyValue: new Guid("e859e3ca-0e77-44f8-9204-ad8b60fe3d7c"),
                column: "name",
                value: "Extra+ zona — Garaža");

            migrationBuilder.InsertData(
                table: "parking_zones",
                columns: new[] { "id", "billing_end_time", "billing_start_time", "currency", "description", "duration_step_minutes", "is_active", "max_duration_minutes", "min_duration_minutes", "name", "price_per_hour" },
                values: new object[] { new Guid("a3c7122e-4260-4f23-b0be-42665bc4aa17"), new TimeOnly(20, 0, 0), new TimeOnly(8, 0, 0), "RSD", "Parkiranje van užeg centra.", 30, true, 360, 30, "Plava zona", 60m });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "parking_zones",
                keyColumn: "id",
                keyValue: new Guid("a3c7122e-4260-4f23-b0be-42665bc4aa17"));

            migrationBuilder.UpdateData(
                table: "parking_zones",
                keyColumn: "id",
                keyValue: new Guid("3c792a11-1816-44e8-955d-f4f69ef4d9d0"),
                column: "name",
                value: "Zona 2 — Širi centar");

            migrationBuilder.UpdateData(
                table: "parking_zones",
                keyColumn: "id",
                keyValue: new Guid("befbad77-f110-4d3a-8059-d1ba3381e9f5"),
                column: "name",
                value: "Zona 1 — Centar");

            migrationBuilder.UpdateData(
                table: "parking_zones",
                keyColumn: "id",
                keyValue: new Guid("e859e3ca-0e77-44f8-9204-ad8b60fe3d7c"),
                column: "name",
                value: "Zona 3 — Garaža");
        }
    }
}
