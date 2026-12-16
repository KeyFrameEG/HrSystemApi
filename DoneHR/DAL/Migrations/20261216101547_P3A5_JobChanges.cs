using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DAL.Migrations
{
    /// <inheritdoc />
    public partial class P3A5_JobChanges : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "NoManagerReason",
                table: "EmployeeJobRecords",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.Sql(
                "UPDATE EmployeeJobRecords SET NoManagerReason = Reason, Reason = NULL WHERE ManagerEmployeeId IS NULL AND Reason IS NOT NULL;");

            migrationBuilder.CreateTable(
                name: "JobChanges",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EmployeeId = table.Column<int>(type: "int", nullable: false),
                    Type = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    EffectiveDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    CompanyId = table.Column<int>(type: "int", nullable: true),
                    LocationId = table.Column<int>(type: "int", nullable: true),
                    DepartmentId = table.Column<int>(type: "int", nullable: true),
                    PositionId = table.Column<int>(type: "int", nullable: true),
                    GradeId = table.Column<int>(type: "int", nullable: true),
                    CostCenterId = table.Column<int>(type: "int", nullable: true),
                    EmploymentTypeId = table.Column<int>(type: "int", nullable: true),
                    ManagerEmployeeId = table.Column<int>(type: "int", nullable: true),
                    NoManagerReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    PreviousStatus = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    NewStatus = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    ProbationEndDate = table.Column<DateOnly>(type: "date", nullable: true),
                    OverrideReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    JobRecordId = table.Column<int>(type: "int", nullable: true),
                    FailureKey = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedBy = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    IsSystem = table.Column<bool>(type: "bit", nullable: false),
                    SystemKey = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_JobChanges", x => x.Id);
                    table.ForeignKey(
                        name: "FK_JobChanges_Companies_CompanyId",
                        column: x => x.CompanyId,
                        principalTable: "Companies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_JobChanges_CostCenters_CostCenterId",
                        column: x => x.CostCenterId,
                        principalTable: "CostCenters",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_JobChanges_Departments_DepartmentId",
                        column: x => x.DepartmentId,
                        principalTable: "Departments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_JobChanges_EmployeeJobRecords_JobRecordId",
                        column: x => x.JobRecordId,
                        principalTable: "EmployeeJobRecords",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_JobChanges_Employees_EmployeeId",
                        column: x => x.EmployeeId,
                        principalTable: "Employees",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_JobChanges_Employees_ManagerEmployeeId",
                        column: x => x.ManagerEmployeeId,
                        principalTable: "Employees",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_JobChanges_Grades_GradeId",
                        column: x => x.GradeId,
                        principalTable: "Grades",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_JobChanges_Locations_LocationId",
                        column: x => x.LocationId,
                        principalTable: "Locations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_JobChanges_Lookups_EmploymentTypeId",
                        column: x => x.EmploymentTypeId,
                        principalTable: "Lookups",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_JobChanges_Positions_PositionId",
                        column: x => x.PositionId,
                        principalTable: "Positions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_JobChanges_CompanyId",
                table: "JobChanges",
                column: "CompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_JobChanges_CostCenterId",
                table: "JobChanges",
                column: "CostCenterId");

            migrationBuilder.CreateIndex(
                name: "IX_JobChanges_DepartmentId",
                table: "JobChanges",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_JobChanges_EmployeeId_EffectiveDate",
                table: "JobChanges",
                columns: new[] { "EmployeeId", "EffectiveDate" });

            migrationBuilder.CreateIndex(
                name: "IX_JobChanges_EmploymentTypeId",
                table: "JobChanges",
                column: "EmploymentTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_JobChanges_GradeId",
                table: "JobChanges",
                column: "GradeId");

            migrationBuilder.CreateIndex(
                name: "IX_JobChanges_JobRecordId",
                table: "JobChanges",
                column: "JobRecordId");

            migrationBuilder.CreateIndex(
                name: "IX_JobChanges_LocationId",
                table: "JobChanges",
                column: "LocationId");

            migrationBuilder.CreateIndex(
                name: "IX_JobChanges_ManagerEmployeeId",
                table: "JobChanges",
                column: "ManagerEmployeeId");

            migrationBuilder.CreateIndex(
                name: "IX_JobChanges_PositionId",
                table: "JobChanges",
                column: "PositionId");

            migrationBuilder.CreateIndex(
                name: "IX_JobChanges_Status_EffectiveDate",
                table: "JobChanges",
                columns: new[] { "Status", "EffectiveDate" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "JobChanges");

            migrationBuilder.Sql(
                "UPDATE EmployeeJobRecords SET Reason = NoManagerReason WHERE NoManagerReason IS NOT NULL;");

            migrationBuilder.DropColumn(
                name: "NoManagerReason",
                table: "EmployeeJobRecords");
        }
    }
}
