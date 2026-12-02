using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Repository.Migrations
{
    /// <inheritdoc />
    public partial class AddUniqueIndexToBookedTimeSegments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_BookedTimeSegments_DoctorId_Date",
                table: "BookedTimeSegments");

            migrationBuilder.CreateIndex(
                name: "IX_BookedTimeSegments_DoctorId_Date_StartTime",
                table: "BookedTimeSegments",
                columns: new[] { "DoctorId", "Date", "StartTime" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_BookedTimeSegments_DoctorId_Date_StartTime",
                table: "BookedTimeSegments");

            migrationBuilder.CreateIndex(
                name: "IX_BookedTimeSegments_DoctorId_Date",
                table: "BookedTimeSegments",
                columns: new[] { "DoctorId", "Date" });
        }
    }
}
