using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DomCoreERP.Repository.Migrations
{
    /// <inheritdoc />
    public partial class modifying_company_task : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "taskDate",
                table: "TaskReviews",
                newName: "ReviewDate");

            migrationBuilder.RenameColumn(
                name: "DueDate",
                table: "CompanyTasks",
                newName: "CompletedAt");

            migrationBuilder.AddColumn<DateOnly>(
                name: "TaskDate",
                table: "CompanyTasks",
                type: "date",
                nullable: false,
                defaultValue: new DateOnly(1, 1, 1));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "TaskDate",
                table: "CompanyTasks");

            migrationBuilder.RenameColumn(
                name: "ReviewDate",
                table: "TaskReviews",
                newName: "taskDate");

            migrationBuilder.RenameColumn(
                name: "CompletedAt",
                table: "CompanyTasks",
                newName: "DueDate");
        }
    }
}
