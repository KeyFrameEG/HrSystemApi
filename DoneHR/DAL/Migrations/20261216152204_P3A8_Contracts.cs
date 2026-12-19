using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DAL.Migrations
{
    /// <inheritdoc />
    public partial class P3A8_Contracts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Change",
                table: "EmployeeContracts",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Original");

            migrationBuilder.AddColumn<DateOnly>(
                name: "ExpiryAlertedFor",
                table: "EmployeeContracts",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "FirstVersionId",
                table: "EmployeeContracts",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PayTerms",
                table: "EmployeeContracts",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "PreviousVersionId",
                table: "EmployeeContracts",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ProbationDays",
                table: "EmployeeContracts",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Status",
                table: "EmployeeContracts",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Active");

            migrationBuilder.AddColumn<int>(
                name: "Version",
                table: "EmployeeContracts",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.Sql(
                "UPDATE c SET ProbationDays = DATEDIFF(day, c.StartDate, e.ProbationEndDate) " +
                "FROM EmployeeContracts c JOIN Employees e ON e.Id = c.EmployeeId " +
                "WHERE e.ProbationEndDate IS NOT NULL AND e.ProbationEndDate > c.StartDate");

            migrationBuilder.CreateIndex(
                name: "IX_EmployeeContracts_FirstVersionId",
                table: "EmployeeContracts",
                column: "FirstVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_EmployeeContracts_PreviousVersionId",
                table: "EmployeeContracts",
                column: "PreviousVersionId",
                unique: true,
                filter: "[PreviousVersionId] IS NOT NULL");

            migrationBuilder.AddForeignKey(
                name: "FK_EmployeeContracts_EmployeeContracts_FirstVersionId",
                table: "EmployeeContracts",
                column: "FirstVersionId",
                principalTable: "EmployeeContracts",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_EmployeeContracts_EmployeeContracts_PreviousVersionId",
                table: "EmployeeContracts",
                column: "PreviousVersionId",
                principalTable: "EmployeeContracts",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_EmployeeContracts_EmployeeContracts_FirstVersionId",
                table: "EmployeeContracts");

            migrationBuilder.DropForeignKey(
                name: "FK_EmployeeContracts_EmployeeContracts_PreviousVersionId",
                table: "EmployeeContracts");

            migrationBuilder.DropIndex(
                name: "IX_EmployeeContracts_FirstVersionId",
                table: "EmployeeContracts");

            migrationBuilder.DropIndex(
                name: "IX_EmployeeContracts_PreviousVersionId",
                table: "EmployeeContracts");

            migrationBuilder.DropColumn(
                name: "Change",
                table: "EmployeeContracts");

            migrationBuilder.DropColumn(
                name: "ExpiryAlertedFor",
                table: "EmployeeContracts");

            migrationBuilder.DropColumn(
                name: "FirstVersionId",
                table: "EmployeeContracts");

            migrationBuilder.DropColumn(
                name: "PayTerms",
                table: "EmployeeContracts");

            migrationBuilder.DropColumn(
                name: "PreviousVersionId",
                table: "EmployeeContracts");

            migrationBuilder.DropColumn(
                name: "ProbationDays",
                table: "EmployeeContracts");

            migrationBuilder.DropColumn(
                name: "Status",
                table: "EmployeeContracts");

            migrationBuilder.DropColumn(
                name: "Version",
                table: "EmployeeContracts");
        }
    }
}
