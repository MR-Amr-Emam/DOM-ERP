using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DomCoreERP.Repository.Migrations
{
    /// <inheritdoc />
    public partial class adjusting_relation_configurations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_CompanyTasks_TaskManagementModules_TaskManagementModuleId",
                table: "CompanyTasks");

            migrationBuilder.DropForeignKey(
                name: "FK_TaskReviews_TaskManagementModules_TaskManagementModuleId",
                table: "TaskReviews");

            migrationBuilder.DropIndex(
                name: "IX_TaskReviews_TaskManagementModuleId",
                table: "TaskReviews");

            migrationBuilder.DropIndex(
                name: "IX_CompanyTasks_TaskManagementModuleId",
                table: "CompanyTasks");

            migrationBuilder.DropColumn(
                name: "TaskManagementModuleId",
                table: "TaskReviews");

            migrationBuilder.DropColumn(
                name: "TaskManagementModuleId",
                table: "CompanyTasks");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "TaskManagementModuleId",
                table: "TaskReviews",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "TaskManagementModuleId",
                table: "CompanyTasks",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_TaskReviews_TaskManagementModuleId",
                table: "TaskReviews",
                column: "TaskManagementModuleId");

            migrationBuilder.CreateIndex(
                name: "IX_CompanyTasks_TaskManagementModuleId",
                table: "CompanyTasks",
                column: "TaskManagementModuleId");

            migrationBuilder.AddForeignKey(
                name: "FK_CompanyTasks_TaskManagementModules_TaskManagementModuleId",
                table: "CompanyTasks",
                column: "TaskManagementModuleId",
                principalTable: "TaskManagementModules",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_TaskReviews_TaskManagementModules_TaskManagementModuleId",
                table: "TaskReviews",
                column: "TaskManagementModuleId",
                principalTable: "TaskManagementModules",
                principalColumn: "Id");
        }
    }
}
