using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DoctorConnect.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Phase7Phase8Changes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // PatientDocument.DoctorId → nullable (patients can upload their own documents)
            migrationBuilder.DropForeignKey(
                name: "FK_PatientDocuments_Doctors_DoctorId",
                table: "PatientDocuments");

            migrationBuilder.AlterColumn<Guid>(
                name: "DoctorId",
                table: "PatientDocuments",
                type: "uniqueidentifier",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier");

            migrationBuilder.AddForeignKey(
                name: "FK_PatientDocuments_Doctors_DoctorId",
                table: "PatientDocuments",
                column: "DoctorId",
                principalTable: "Doctors",
                principalColumn: "DoctorId",
                onDelete: ReferentialAction.Restrict);

            // Review moderation fields
            migrationBuilder.AddColumn<bool>(
                name: "IsReported",
                table: "Reviews",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "ModerationNote",
                table: "Reviews",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "IsReported",     table: "Reviews");
            migrationBuilder.DropColumn(name: "ModerationNote", table: "Reviews");

            migrationBuilder.DropForeignKey(
                name: "FK_PatientDocuments_Doctors_DoctorId",
                table: "PatientDocuments");

            migrationBuilder.AlterColumn<Guid>(
                name: "DoctorId",
                table: "PatientDocuments",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true);

            migrationBuilder.AddForeignKey(
                name: "FK_PatientDocuments_Doctors_DoctorId",
                table: "PatientDocuments",
                column: "DoctorId",
                principalTable: "Doctors",
                principalColumn: "DoctorId",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
