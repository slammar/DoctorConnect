using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace DoctorConnect.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddDoctorVerificationFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "RejectionNote",
                table: "Doctors",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "VerifiedAt",
                table: "Doctors",
                type: "datetime2",
                nullable: true);

            migrationBuilder.InsertData(
                table: "Specialties",
                columns: new[] { "SpecialtyId", "Code", "CreatedAt", "CreatedBy", "DisplayOrder", "IconUrl", "IsActive", "NameAr", "NameFr", "UpdatedAt", "UpdatedBy" },
                values: new object[,]
                {
                    { new Guid("00000000-0000-0000-0000-000000000011"), "RADIOLOGIE", new DateTime(2024, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, 11, "/icons/specialties/radiology.svg", true, "الأشعة والتصوير الطبي", "Radiologie & Imagerie Médicale", null, null },
                    { new Guid("00000000-0000-0000-0000-000000000012"), "UROLOGIE", new DateTime(2024, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, 12, "/icons/specialties/urology.svg", true, "أمراض المسالك البولية والتناسلية", "Urologie", null, null },
                    { new Guid("00000000-0000-0000-0000-000000000013"), "ORL", new DateTime(2024, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, 13, "/icons/specialties/ent.svg", true, "أمراض الأنف والأذن والحنجرة", "ORL — Oto-Rhino-Laryngologie", null, null },
                    { new Guid("00000000-0000-0000-0000-000000000014"), "GASTRO", new DateTime(2024, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, 14, "/icons/specialties/gastroenterology.svg", true, "أمراض الجهاز الهضمي والكبد", "Gastro-entérologie & Hépatologie", null, null },
                    { new Guid("00000000-0000-0000-0000-000000000015"), "ENDOCRINO", new DateTime(2024, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, 15, "/icons/specialties/endocrinology.svg", true, "الغدد الصماء والسكري", "Endocrinologie & Diabétologie", null, null },
                    { new Guid("00000000-0000-0000-0000-000000000016"), "PNEUMO", new DateTime(2024, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, 16, "/icons/specialties/pulmonology.svg", true, "أمراض الصدر والجهاز التنفسي", "Pneumologie", null, null },
                    { new Guid("00000000-0000-0000-0000-000000000017"), "RHUMATO", new DateTime(2024, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, 17, "/icons/specialties/rheumatology.svg", true, "أمراض الروماتيزم والمفاصل", "Rhumatologie", null, null },
                    { new Guid("00000000-0000-0000-0000-000000000018"), "NEPHRO", new DateTime(2024, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, 18, "/icons/specialties/nephrology.svg", true, "أمراض الكلى", "Néphrologie", null, null },
                    { new Guid("00000000-0000-0000-0000-000000000019"), "CHIRURGIE", new DateTime(2024, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, 19, "/icons/specialties/surgery.svg", true, "الجراحة العامة", "Chirurgie Générale", null, null },
                    { new Guid("00000000-0000-0000-0000-000000000020"), "MEDECINE_INT", new DateTime(2024, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, 20, "/icons/specialties/internal-medicine.svg", true, "الطب الباطني", "Médecine Interne", null, null },
                    { new Guid("00000000-0000-0000-0000-000000000021"), "KINE", new DateTime(2024, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, 21, "/icons/specialties/physiotherapy.svg", true, "العلاج الطبيعي وإعادة التأهيل", "Kinésithérapie & Rééducation", null, null },
                    { new Guid("00000000-0000-0000-0000-000000000022"), "STOMATO", new DateTime(2024, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, 22, "/icons/specialties/stomatology.svg", true, "جراحة الفم والوجه والفكين", "Stomatologie & Chirurgie Maxillo-faciale", null, null },
                    { new Guid("00000000-0000-0000-0000-000000000023"), "ONCO", new DateTime(2024, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, 23, "/icons/specialties/oncology.svg", true, "علم الأورام", "Oncologie", null, null },
                    { new Guid("00000000-0000-0000-0000-000000000024"), "HEMATO", new DateTime(2024, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, 24, "/icons/specialties/hematology.svg", true, "أمراض الدم", "Hématologie", null, null },
                    { new Guid("00000000-0000-0000-0000-000000000025"), "ANESTHO", new DateTime(2024, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, 25, "/icons/specialties/anesthesiology.svg", true, "التخدير والإنعاش", "Anesthésie-Réanimation", null, null }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "Specialties",
                keyColumn: "SpecialtyId",
                keyValue: new Guid("00000000-0000-0000-0000-000000000011"));

            migrationBuilder.DeleteData(
                table: "Specialties",
                keyColumn: "SpecialtyId",
                keyValue: new Guid("00000000-0000-0000-0000-000000000012"));

            migrationBuilder.DeleteData(
                table: "Specialties",
                keyColumn: "SpecialtyId",
                keyValue: new Guid("00000000-0000-0000-0000-000000000013"));

            migrationBuilder.DeleteData(
                table: "Specialties",
                keyColumn: "SpecialtyId",
                keyValue: new Guid("00000000-0000-0000-0000-000000000014"));

            migrationBuilder.DeleteData(
                table: "Specialties",
                keyColumn: "SpecialtyId",
                keyValue: new Guid("00000000-0000-0000-0000-000000000015"));

            migrationBuilder.DeleteData(
                table: "Specialties",
                keyColumn: "SpecialtyId",
                keyValue: new Guid("00000000-0000-0000-0000-000000000016"));

            migrationBuilder.DeleteData(
                table: "Specialties",
                keyColumn: "SpecialtyId",
                keyValue: new Guid("00000000-0000-0000-0000-000000000017"));

            migrationBuilder.DeleteData(
                table: "Specialties",
                keyColumn: "SpecialtyId",
                keyValue: new Guid("00000000-0000-0000-0000-000000000018"));

            migrationBuilder.DeleteData(
                table: "Specialties",
                keyColumn: "SpecialtyId",
                keyValue: new Guid("00000000-0000-0000-0000-000000000019"));

            migrationBuilder.DeleteData(
                table: "Specialties",
                keyColumn: "SpecialtyId",
                keyValue: new Guid("00000000-0000-0000-0000-000000000020"));

            migrationBuilder.DeleteData(
                table: "Specialties",
                keyColumn: "SpecialtyId",
                keyValue: new Guid("00000000-0000-0000-0000-000000000021"));

            migrationBuilder.DeleteData(
                table: "Specialties",
                keyColumn: "SpecialtyId",
                keyValue: new Guid("00000000-0000-0000-0000-000000000022"));

            migrationBuilder.DeleteData(
                table: "Specialties",
                keyColumn: "SpecialtyId",
                keyValue: new Guid("00000000-0000-0000-0000-000000000023"));

            migrationBuilder.DeleteData(
                table: "Specialties",
                keyColumn: "SpecialtyId",
                keyValue: new Guid("00000000-0000-0000-0000-000000000024"));

            migrationBuilder.DeleteData(
                table: "Specialties",
                keyColumn: "SpecialtyId",
                keyValue: new Guid("00000000-0000-0000-0000-000000000025"));

            migrationBuilder.DropColumn(
                name: "RejectionNote",
                table: "Doctors");

            migrationBuilder.DropColumn(
                name: "VerifiedAt",
                table: "Doctors");
        }
    }
}
