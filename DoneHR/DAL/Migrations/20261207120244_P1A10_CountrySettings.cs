using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DAL.Migrations
{
    /// <inheritdoc />
    public partial class P1A10_CountrySettings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_HrSettings_Key_EffectiveFrom",
                table: "HrSettings");

            migrationBuilder.AddColumn<string>(
                name: "CountryCode",
                table: "Lookups",
                type: "nvarchar(2)",
                maxLength: 2,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Country",
                table: "HrSettings",
                type: "nvarchar(2)",
                maxLength: 2,
                nullable: true);

            // A database set up for one country (General.Country) keeps its country settings and its
            // banks as that country's; the seeder then adds the other country.
            migrationBuilder.Sql("""
                DECLARE @country nvarchar(2) = (SELECT TOP (1) [Value] FROM [HrSettings] WHERE [Key] = N'General.Country' AND [IsDeleted] = 0);
                IF @country IS NOT NULL
                BEGIN
                    UPDATE [HrSettings] SET [Country] = @country WHERE [Key] = N'General.WeeklyOffDays';
                    UPDATE l SET [CountryCode] = @country
                    FROM [Lookups] l JOIN [LookupCategories] c ON c.[Id] = l.[CategoryId]
                    WHERE c.[SystemKey] = N'Bank';
                END
                UPDATE [HrSettings] SET [IsDeleted] = 1 WHERE [Key] = N'General.Country';
                """);

            migrationBuilder.CreateIndex(
                name: "IX_HrSettings_Key_Country_EffectiveFrom",
                table: "HrSettings",
                columns: new[] { "Key", "Country", "EffectiveFrom" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                UPDATE [HrSettings] SET [IsDeleted] = 0 WHERE [Key] = N'General.Country';
                DECLARE @country nvarchar(2) = ISNULL((SELECT TOP (1) [Value] FROM [HrSettings] WHERE [Key] = N'General.Country'), N'EG');
                DELETE FROM [HrSettings] WHERE [Country] IS NOT NULL AND [Country] <> @country;
                """);

            migrationBuilder.DropIndex(
                name: "IX_HrSettings_Key_Country_EffectiveFrom",
                table: "HrSettings");

            migrationBuilder.DropColumn(
                name: "CountryCode",
                table: "Lookups");

            migrationBuilder.DropColumn(
                name: "Country",
                table: "HrSettings");

            migrationBuilder.CreateIndex(
                name: "IX_HrSettings_Key_EffectiveFrom",
                table: "HrSettings",
                columns: new[] { "Key", "EffectiveFrom" });
        }
    }
}
