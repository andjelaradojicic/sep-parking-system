using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Parking.Api.Migrations
{
    /// <inheritdoc />
    public partial class ExtendGarageBillingHours : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "parking_zones",
                keyColumn: "id",
                keyValue: new Guid("e859e3ca-0e77-44f8-9204-ad8b60fe3d7c"),
                column: "billing_end_time",
                value: new TimeOnly(1, 0, 0));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "parking_zones",
                keyColumn: "id",
                keyValue: new Guid("e859e3ca-0e77-44f8-9204-ad8b60fe3d7c"),
                column: "billing_end_time",
                value: new TimeOnly(23, 0, 0));
        }
    }
}
