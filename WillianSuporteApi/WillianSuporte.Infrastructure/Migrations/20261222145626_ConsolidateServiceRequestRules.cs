using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WillianSuporte.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class ConsolidateServiceRequestRules : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "PickupBairro",
                table: "ServiceRequests",
                type: "character varying(80)",
                maxLength: 80,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PickupCep",
                table: "ServiceRequests",
                type: "character varying(8)",
                maxLength: 8,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PickupCidade",
                table: "ServiceRequests",
                type: "character varying(80)",
                maxLength: 80,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PickupEstado",
                table: "ServiceRequests",
                type: "character varying(2)",
                maxLength: 2,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PickupLogradouro",
                table: "ServiceRequests",
                type: "character varying(120)",
                maxLength: 120,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PickupNumero",
                table: "ServiceRequests",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "RequiresPickup",
                table: "ServiceRequests",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "ServiceCategory",
                table: "ServiceRequestItems",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "ServiceName",
                table: "ServiceRequestItems",
                type: "character varying(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "");

            migrationBuilder.Sql(
                "UPDATE \"ServiceRequestItems\" AS item "
                + "SET \"ServiceName\" = service.\"Name\", \"ServiceCategory\" = service.\"Category\" "
                + "FROM \"MaintenanceServices\" AS service "
                + "WHERE service.\"Id\" = item.\"MaintenanceServiceId\";");

            migrationBuilder.Sql(
                "UPDATE \"ServiceRequests\" SET \"Status\" = 5 "
                + "WHERE \"Status\" = 1 AND \"AcceptedAt\" IS NULL;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                "UPDATE \"ServiceRequests\" SET \"Status\" = 1 WHERE \"Status\" = 5;");

            migrationBuilder.DropColumn(
                name: "PickupBairro",
                table: "ServiceRequests");

            migrationBuilder.DropColumn(
                name: "PickupCep",
                table: "ServiceRequests");

            migrationBuilder.DropColumn(
                name: "PickupCidade",
                table: "ServiceRequests");

            migrationBuilder.DropColumn(
                name: "PickupEstado",
                table: "ServiceRequests");

            migrationBuilder.DropColumn(
                name: "PickupLogradouro",
                table: "ServiceRequests");

            migrationBuilder.DropColumn(
                name: "PickupNumero",
                table: "ServiceRequests");

            migrationBuilder.DropColumn(
                name: "RequiresPickup",
                table: "ServiceRequests");

            migrationBuilder.DropColumn(
                name: "ServiceCategory",
                table: "ServiceRequestItems");

            migrationBuilder.DropColumn(
                name: "ServiceName",
                table: "ServiceRequestItems");
        }
    }
}
