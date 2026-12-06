using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DomCoreERP.Repository.Migrations
{
    /// <inheritdoc />
    public partial class editing_accountant_module : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_AccountantModules_companyId",
                table: "AccountantModules");

            migrationBuilder.RenameColumn(
                name: "sales",
                table: "AccountantModules",
                newName: "YearTax");

            migrationBuilder.AddColumn<decimal>(
                name: "MonthFixedCosts",
                table: "AccountantModules",
                type: "decimal(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.CreateIndex(
                name: "IX_AccountantModules_companyId",
                table: "AccountantModules",
                column: "companyId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_AccountantModules_companyId",
                table: "AccountantModules");

            migrationBuilder.DropColumn(
                name: "MonthFixedCosts",
                table: "AccountantModules");

            migrationBuilder.RenameColumn(
                name: "YearTax",
                table: "AccountantModules",
                newName: "sales");

            migrationBuilder.CreateIndex(
                name: "IX_AccountantModules_companyId",
                table: "AccountantModules",
                column: "companyId");
        }
    }
}
