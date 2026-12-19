using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DAL.Migrations
{
    /// <inheritdoc />
    public partial class P3A7_Documents : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateOnly>(
                name: "ExpiryAlertedFor",
                table: "EmployeeDocuments",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "FileId",
                table: "EmployeeDocuments",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Notes",
                table: "EmployeeDocuments",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ReplacedById",
                table: "EmployeeDocuments",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_EmployeeDocuments_FileId",
                table: "EmployeeDocuments",
                column: "FileId");

            migrationBuilder.CreateIndex(
                name: "IX_EmployeeDocuments_ReplacedById_ExpiryDate",
                table: "EmployeeDocuments",
                columns: new[] { "ReplacedById", "ExpiryDate" });

            migrationBuilder.AddForeignKey(
                name: "FK_EmployeeDocuments_EmployeeDocuments_ReplacedById",
                table: "EmployeeDocuments",
                column: "ReplacedById",
                principalTable: "EmployeeDocuments",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_EmployeeDocuments_StoredFiles_FileId",
                table: "EmployeeDocuments",
                column: "FileId",
                principalTable: "StoredFiles",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_EmployeeDocuments_EmployeeDocuments_ReplacedById",
                table: "EmployeeDocuments");

            migrationBuilder.DropForeignKey(
                name: "FK_EmployeeDocuments_StoredFiles_FileId",
                table: "EmployeeDocuments");

            migrationBuilder.DropIndex(
                name: "IX_EmployeeDocuments_FileId",
                table: "EmployeeDocuments");

            migrationBuilder.DropIndex(
                name: "IX_EmployeeDocuments_ReplacedById_ExpiryDate",
                table: "EmployeeDocuments");

            migrationBuilder.DropColumn(
                name: "ExpiryAlertedFor",
                table: "EmployeeDocuments");

            migrationBuilder.DropColumn(
                name: "FileId",
                table: "EmployeeDocuments");

            migrationBuilder.DropColumn(
                name: "Notes",
                table: "EmployeeDocuments");

            migrationBuilder.DropColumn(
                name: "ReplacedById",
                table: "EmployeeDocuments");
        }
    }
}
