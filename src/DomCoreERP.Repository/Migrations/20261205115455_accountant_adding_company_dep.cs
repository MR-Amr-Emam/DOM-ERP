using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DomCoreERP.Repository.Migrations
{
    /// <inheritdoc />
    public partial class accountant_adding_company_dep : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "companyId",
                table: "AccountantModules",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.CreateIndex(
                name: "IX_AccountantModules_companyId",
                table: "AccountantModules",
                column: "companyId");

            migrationBuilder.AddForeignKey(
                name: "FK_AccountantModules_Companies_companyId",
                table: "AccountantModules",
                column: "companyId",
                principalTable: "Companies",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AccountantModules_Companies_companyId",
                table: "AccountantModules");

            migrationBuilder.DropIndex(
                name: "IX_AccountantModules_companyId",
                table: "AccountantModules");

            migrationBuilder.DropColumn(
                name: "companyId",
                table: "AccountantModules");
        }
    }
}
