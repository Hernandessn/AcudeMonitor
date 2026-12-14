using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AcudeMonitor.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddMeasurementPaginationIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_Measurements_SurveyId_MeasuredAt_Id",
                table: "Measurements",
                columns: new[] { "SurveyId", "MeasuredAt", "Id" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Measurements_SurveyId_MeasuredAt_Id",
                table: "Measurements");
        }
    }
}
