using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WillianSuporte.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class SyncModelPendingChanges : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "TechnicalDiagnosis",
                table: "ServiceRequests",
                type: "text",
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "text",
                oldNullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsPaid",
                table: "ServiceRequests",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "PaymentDate",
                table: "ServiceRequests",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "PaymentMethod",
                table: "ServiceRequests",
                type: "integer",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsPaid",
                table: "ServiceRequests");

            migrationBuilder.DropColumn(
                name: "PaymentDate",
                table: "ServiceRequests");

            migrationBuilder.DropColumn(
                name: "PaymentMethod",
                table: "ServiceRequests");

            migrationBuilder.AlterColumn<string>(
                name: "TechnicalDiagnosis",
                table: "ServiceRequests",
                type: "text",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "text");
        }
    }
}
