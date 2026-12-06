using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DomCoreERP.Repository.Migrations
{
    /// <inheritdoc />
    public partial class adding_TaskManage_module : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "TaskManagementModuleId",
                table: "ActivityLogs",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "InActiveCause",
                table: "AccountantModules",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<bool>(
                name: "IsActive",
                table: "AccountantModules",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "points",
                table: "AccountantModules",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "TaskManagementModules",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    points = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    InActiveCause = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    companyId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TaskManagementModules", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TaskManagementModules_Companies_companyId",
                        column: x => x.companyId,
                        principalTable: "Companies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CompanyTasks",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CompanyTmId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DueDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IsCompleted = table.Column<bool>(type: "bit", nullable: false),
                    TaskManagementModuleId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CompanyTasks", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CompanyTasks_TaskManagementModules_CompanyTmId",
                        column: x => x.CompanyTmId,
                        principalTable: "TaskManagementModules",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_CompanyTasks_TaskManagementModules_TaskManagementModuleId",
                        column: x => x.TaskManagementModuleId,
                        principalTable: "TaskManagementModules",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_CompanyTasks_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "TaskReviews",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Score = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    taskDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Comment = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CompanyTmId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TaskManagementModuleId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TaskReviews", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TaskReviews_TaskManagementModules_CompanyTmId",
                        column: x => x.CompanyTmId,
                        principalTable: "TaskManagementModules",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_TaskReviews_TaskManagementModules_TaskManagementModuleId",
                        column: x => x.TaskManagementModuleId,
                        principalTable: "TaskManagementModules",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_ActivityLogs_TaskManagementModuleId",
                table: "ActivityLogs",
                column: "TaskManagementModuleId");

            migrationBuilder.CreateIndex(
                name: "IX_CompanyTasks_CompanyTmId",
                table: "CompanyTasks",
                column: "CompanyTmId");

            migrationBuilder.CreateIndex(
                name: "IX_CompanyTasks_TaskManagementModuleId",
                table: "CompanyTasks",
                column: "TaskManagementModuleId");

            migrationBuilder.CreateIndex(
                name: "IX_CompanyTasks_UserId",
                table: "CompanyTasks",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_TaskManagementModules_companyId",
                table: "TaskManagementModules",
                column: "companyId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TaskReviews_CompanyTmId",
                table: "TaskReviews",
                column: "CompanyTmId");

            migrationBuilder.CreateIndex(
                name: "IX_TaskReviews_TaskManagementModuleId",
                table: "TaskReviews",
                column: "TaskManagementModuleId");

            migrationBuilder.AddForeignKey(
                name: "FK_ActivityLogs_TaskManagementModules_TaskManagementModuleId",
                table: "ActivityLogs",
                column: "TaskManagementModuleId",
                principalTable: "TaskManagementModules",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ActivityLogs_TaskManagementModules_TaskManagementModuleId",
                table: "ActivityLogs");

            migrationBuilder.DropTable(
                name: "CompanyTasks");

            migrationBuilder.DropTable(
                name: "TaskReviews");

            migrationBuilder.DropTable(
                name: "TaskManagementModules");

            migrationBuilder.DropIndex(
                name: "IX_ActivityLogs_TaskManagementModuleId",
                table: "ActivityLogs");

            migrationBuilder.DropColumn(
                name: "TaskManagementModuleId",
                table: "ActivityLogs");

            migrationBuilder.DropColumn(
                name: "InActiveCause",
                table: "AccountantModules");

            migrationBuilder.DropColumn(
                name: "IsActive",
                table: "AccountantModules");

            migrationBuilder.DropColumn(
                name: "points",
                table: "AccountantModules");
        }
    }
}
