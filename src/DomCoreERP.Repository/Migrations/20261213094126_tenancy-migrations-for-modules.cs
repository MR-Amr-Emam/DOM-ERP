using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DomCoreERP.Repository.Migrations
{
    /// <inheritdoc />
    public partial class tenancymigrationsformodules : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AccountantModules_Companies_companyId",
                table: "AccountantModules");

            migrationBuilder.DropForeignKey(
                name: "FK_TaskManagementModules_Companies_companyId",
                table: "TaskManagementModules");

            migrationBuilder.RenameColumn(
                name: "companyId",
                table: "TaskManagementModules",
                newName: "CompanyId");

            migrationBuilder.RenameIndex(
                name: "IX_TaskManagementModules_companyId",
                table: "TaskManagementModules",
                newName: "IX_TaskManagementModules_CompanyId");

            migrationBuilder.RenameColumn(
                name: "companyId",
                table: "AccountantModules",
                newName: "CompanyId");

            migrationBuilder.RenameIndex(
                name: "IX_AccountantModules_companyId",
                table: "AccountantModules",
                newName: "IX_AccountantModules_CompanyId");

            migrationBuilder.AddColumn<Guid>(
                name: "CompanyId",
                table: "TaskReviews",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"));

            migrationBuilder.AddColumn<Guid>(
                name: "CompanyId",
                table: "MonthSalaries",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"));

            migrationBuilder.AddColumn<Guid>(
                name: "CompanyId",
                table: "Employees",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"));

            migrationBuilder.AddColumn<Guid>(
                name: "CompanyId",
                table: "CompanyTasks",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"));

            migrationBuilder.CreateIndex(
                name: "IX_TaskReviews_CompanyId",
                table: "TaskReviews",
                column: "CompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_MonthSalaries_CompanyId",
                table: "MonthSalaries",
                column: "CompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_Employees_CompanyId",
                table: "Employees",
                column: "CompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_CompanyTasks_CompanyId",
                table: "CompanyTasks",
                column: "CompanyId");

            migrationBuilder.AddForeignKey(
                name: "FK_AccountantModules_Companies_CompanyId",
                table: "AccountantModules",
                column: "CompanyId",
                principalTable: "Companies",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_CompanyTasks_Companies_CompanyId",
                table: "CompanyTasks",
                column: "CompanyId",
                principalTable: "Companies",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Employees_Companies_CompanyId",
                table: "Employees",
                column: "CompanyId",
                principalTable: "Companies",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_MonthSalaries_Companies_CompanyId",
                table: "MonthSalaries",
                column: "CompanyId",
                principalTable: "Companies",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_TaskManagementModules_Companies_CompanyId",
                table: "TaskManagementModules",
                column: "CompanyId",
                principalTable: "Companies",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_TaskReviews_Companies_CompanyId",
                table: "TaskReviews",
                column: "CompanyId",
                principalTable: "Companies",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AccountantModules_Companies_CompanyId",
                table: "AccountantModules");

            migrationBuilder.DropForeignKey(
                name: "FK_CompanyTasks_Companies_CompanyId",
                table: "CompanyTasks");

            migrationBuilder.DropForeignKey(
                name: "FK_Employees_Companies_CompanyId",
                table: "Employees");

            migrationBuilder.DropForeignKey(
                name: "FK_MonthSalaries_Companies_CompanyId",
                table: "MonthSalaries");

            migrationBuilder.DropForeignKey(
                name: "FK_TaskManagementModules_Companies_CompanyId",
                table: "TaskManagementModules");

            migrationBuilder.DropForeignKey(
                name: "FK_TaskReviews_Companies_CompanyId",
                table: "TaskReviews");

            migrationBuilder.DropIndex(
                name: "IX_TaskReviews_CompanyId",
                table: "TaskReviews");

            migrationBuilder.DropIndex(
                name: "IX_MonthSalaries_CompanyId",
                table: "MonthSalaries");

            migrationBuilder.DropIndex(
                name: "IX_Employees_CompanyId",
                table: "Employees");

            migrationBuilder.DropIndex(
                name: "IX_CompanyTasks_CompanyId",
                table: "CompanyTasks");

            migrationBuilder.DropColumn(
                name: "CompanyId",
                table: "TaskReviews");

            migrationBuilder.DropColumn(
                name: "CompanyId",
                table: "MonthSalaries");

            migrationBuilder.DropColumn(
                name: "CompanyId",
                table: "Employees");

            migrationBuilder.DropColumn(
                name: "CompanyId",
                table: "CompanyTasks");

            migrationBuilder.RenameColumn(
                name: "CompanyId",
                table: "TaskManagementModules",
                newName: "companyId");

            migrationBuilder.RenameIndex(
                name: "IX_TaskManagementModules_CompanyId",
                table: "TaskManagementModules",
                newName: "IX_TaskManagementModules_companyId");

            migrationBuilder.RenameColumn(
                name: "CompanyId",
                table: "AccountantModules",
                newName: "companyId");

            migrationBuilder.RenameIndex(
                name: "IX_AccountantModules_CompanyId",
                table: "AccountantModules",
                newName: "IX_AccountantModules_companyId");

            migrationBuilder.AddForeignKey(
                name: "FK_AccountantModules_Companies_companyId",
                table: "AccountantModules",
                column: "companyId",
                principalTable: "Companies",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_TaskManagementModules_Companies_companyId",
                table: "TaskManagementModules",
                column: "companyId",
                principalTable: "Companies",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
