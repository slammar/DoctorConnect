using DoctorConnect.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DoctorConnect.Infrastructure.Data.Configurations;

public class SpecialtyConfiguration : IEntityTypeConfiguration<Specialty>
{
    public void Configure(EntityTypeBuilder<Specialty> builder)
    {
        // ── PK ───────────────────────────────────────────────────────────────
        builder.HasKey(s => s.Id);
        builder.Property(s => s.Id)
            .HasColumnName("SpecialtyId")
            .HasDefaultValueSql("NEWSEQUENTIALID()");

        // ── Properties ────────────────────────────────────────────────────────
        builder.Property(s => s.Code)
            .IsRequired()
            .HasMaxLength(30)
            .UseCollation("Latin1_General_CI_AI");

        builder.Property(s => s.NameFr)
            .IsRequired()
            .HasMaxLength(150);

        // Arabic name — ensure nvarchar (default in EF but explicit for clarity)
        builder.Property(s => s.NameAr)
            .IsRequired()
            .HasMaxLength(150)
            .HasColumnType("nvarchar(150)");

        builder.Property(s => s.IconUrl)
            .HasMaxLength(500);

        builder.Property(s => s.IsActive)
            .HasDefaultValue(true);

        builder.Property(s => s.DisplayOrder)
            .HasDefaultValue(0);

        builder.Property(s => s.CreatedAt)
            .HasDefaultValueSql("GETUTCDATE()")
            .ValueGeneratedOnAdd();

        builder.Property(s => s.IsDeleted)
            .HasDefaultValue(false);

        // ── Indexes ───────────────────────────────────────────────────────────
        builder.HasIndex(s => s.Code)
            .IsUnique()
            .HasDatabaseName("IX_Specialties_Code");

        builder.HasIndex(s => new { s.IsActive, s.DisplayOrder })
            .HasDatabaseName("IX_Specialties_IsActive_DisplayOrder");

        // ── Table ─────────────────────────────────────────────────────────────
        builder.ToTable("Specialties");

        // ── Seed data ─────────────────────────────────────────────────────────
        builder.HasData(SeedSpecialties());
    }

    private static IEnumerable<Specialty> SeedSpecialties()
    {
        // IDs are deterministic (hardcoded) so re-running migration is idempotent
        return
        [
            new Specialty
            {
                Id                = new Guid("00000000-0000-0000-0000-000000000001"),
                Code              = "GENERAL",
                NameFr            = "Médecin Généraliste",
                NameAr            = "طبيب عام",
                IconUrl           = "/icons/specialties/general.svg",
                IsActive          = true,
                DisplayOrder      = 1,
                CreatedAt         = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            },
            new Specialty
            {
                Id                = new Guid("00000000-0000-0000-0000-000000000002"),
                Code              = "CARDIO",
                NameFr            = "Cardiologie",
                NameAr            = "أمراض القلب",
                IconUrl           = "/icons/specialties/cardiology.svg",
                IsActive          = true,
                DisplayOrder      = 2,
                CreatedAt         = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            },
            new Specialty
            {
                Id                = new Guid("00000000-0000-0000-0000-000000000003"),
                Code              = "DERMATO",
                NameFr            = "Dermatologie",
                NameAr            = "الأمراض الجلدية",
                IconUrl           = "/icons/specialties/dermatology.svg",
                IsActive          = true,
                DisplayOrder      = 3,
                CreatedAt         = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            },
            new Specialty
            {
                Id                = new Guid("00000000-0000-0000-0000-000000000004"),
                Code              = "DENTISTE",
                NameFr            = "Dentiste",
                NameAr            = "طب الأسنان",
                IconUrl           = "/icons/specialties/dentistry.svg",
                IsActive          = true,
                DisplayOrder      = 4,
                CreatedAt         = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            },
            new Specialty
            {
                Id                = new Guid("00000000-0000-0000-0000-000000000005"),
                Code              = "PEDIATRIE",
                NameFr            = "Pédiatrie",
                NameAr            = "طب الأطفال",
                IconUrl           = "/icons/specialties/pediatrics.svg",
                IsActive          = true,
                DisplayOrder      = 5,
                CreatedAt         = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            },
            new Specialty
            {
                Id                = new Guid("00000000-0000-0000-0000-000000000006"),
                Code              = "GYNECO",
                NameFr            = "Gynécologie & Obstétrique",
                NameAr            = "أمراض النساء والتوليد",
                IconUrl           = "/icons/specialties/gynecology.svg",
                IsActive          = true,
                DisplayOrder      = 6,
                CreatedAt         = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            },
            new Specialty
            {
                Id                = new Guid("00000000-0000-0000-0000-000000000007"),
                Code              = "NEURO",
                NameFr            = "Neurologie",
                NameAr            = "أمراض الأعصاب",
                IconUrl           = "/icons/specialties/neurology.svg",
                IsActive          = true,
                DisplayOrder      = 7,
                CreatedAt         = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            },
            new Specialty
            {
                Id                = new Guid("00000000-0000-0000-0000-000000000008"),
                Code              = "OPHTALMO",
                NameFr            = "Ophtalmologie",
                NameAr            = "طب العيون",
                IconUrl           = "/icons/specialties/ophthalmology.svg",
                IsActive          = true,
                DisplayOrder      = 8,
                CreatedAt         = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            },
            new Specialty
            {
                Id                = new Guid("00000000-0000-0000-0000-000000000009"),
                Code              = "ORTHO",
                NameFr            = "Orthopédie",
                NameAr            = "جراحة العظام",
                IconUrl           = "/icons/specialties/orthopedics.svg",
                IsActive          = true,
                DisplayOrder      = 9,
                CreatedAt         = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            },
            new Specialty
            {
                Id                = new Guid("00000000-0000-0000-0000-000000000010"),
                Code              = "PSYCHIATRIE",
                NameFr            = "Psychiatrie",
                NameAr            = "الطب النفسي",
                IconUrl           = "/icons/specialties/psychiatry.svg",
                IsActive          = true,
                DisplayOrder      = 10,
                CreatedAt         = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            },
            new Specialty
            {
                Id                = new Guid("00000000-0000-0000-0000-000000000011"),
                Code              = "RADIOLOGIE",
                NameFr            = "Radiologie & Imagerie Médicale",
                NameAr            = "الأشعة والتصوير الطبي",
                IconUrl           = "/icons/specialties/radiology.svg",
                IsActive          = true,
                DisplayOrder      = 11,
                CreatedAt         = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            },
            new Specialty
            {
                Id                = new Guid("00000000-0000-0000-0000-000000000012"),
                Code              = "UROLOGIE",
                NameFr            = "Urologie",
                NameAr            = "أمراض المسالك البولية والتناسلية",
                IconUrl           = "/icons/specialties/urology.svg",
                IsActive          = true,
                DisplayOrder      = 12,
                CreatedAt         = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            },
            new Specialty
            {
                Id                = new Guid("00000000-0000-0000-0000-000000000013"),
                Code              = "ORL",
                NameFr            = "ORL — Oto-Rhino-Laryngologie",
                NameAr            = "أمراض الأنف والأذن والحنجرة",
                IconUrl           = "/icons/specialties/ent.svg",
                IsActive          = true,
                DisplayOrder      = 13,
                CreatedAt         = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            },
            new Specialty
            {
                Id                = new Guid("00000000-0000-0000-0000-000000000014"),
                Code              = "GASTRO",
                NameFr            = "Gastro-entérologie & Hépatologie",
                NameAr            = "أمراض الجهاز الهضمي والكبد",
                IconUrl           = "/icons/specialties/gastroenterology.svg",
                IsActive          = true,
                DisplayOrder      = 14,
                CreatedAt         = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            },
            new Specialty
            {
                Id                = new Guid("00000000-0000-0000-0000-000000000015"),
                Code              = "ENDOCRINO",
                NameFr            = "Endocrinologie & Diabétologie",
                NameAr            = "الغدد الصماء والسكري",
                IconUrl           = "/icons/specialties/endocrinology.svg",
                IsActive          = true,
                DisplayOrder      = 15,
                CreatedAt         = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            },
            new Specialty
            {
                Id                = new Guid("00000000-0000-0000-0000-000000000016"),
                Code              = "PNEUMO",
                NameFr            = "Pneumologie",
                NameAr            = "أمراض الصدر والجهاز التنفسي",
                IconUrl           = "/icons/specialties/pulmonology.svg",
                IsActive          = true,
                DisplayOrder      = 16,
                CreatedAt         = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            },
            new Specialty
            {
                Id                = new Guid("00000000-0000-0000-0000-000000000017"),
                Code              = "RHUMATO",
                NameFr            = "Rhumatologie",
                NameAr            = "أمراض الروماتيزم والمفاصل",
                IconUrl           = "/icons/specialties/rheumatology.svg",
                IsActive          = true,
                DisplayOrder      = 17,
                CreatedAt         = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            },
            new Specialty
            {
                Id                = new Guid("00000000-0000-0000-0000-000000000018"),
                Code              = "NEPHRO",
                NameFr            = "Néphrologie",
                NameAr            = "أمراض الكلى",
                IconUrl           = "/icons/specialties/nephrology.svg",
                IsActive          = true,
                DisplayOrder      = 18,
                CreatedAt         = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            },
            new Specialty
            {
                Id                = new Guid("00000000-0000-0000-0000-000000000019"),
                Code              = "CHIRURGIE",
                NameFr            = "Chirurgie Générale",
                NameAr            = "الجراحة العامة",
                IconUrl           = "/icons/specialties/surgery.svg",
                IsActive          = true,
                DisplayOrder      = 19,
                CreatedAt         = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            },
            new Specialty
            {
                Id                = new Guid("00000000-0000-0000-0000-000000000020"),
                Code              = "MEDECINE_INT",
                NameFr            = "Médecine Interne",
                NameAr            = "الطب الباطني",
                IconUrl           = "/icons/specialties/internal-medicine.svg",
                IsActive          = true,
                DisplayOrder      = 20,
                CreatedAt         = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            },
            new Specialty
            {
                Id                = new Guid("00000000-0000-0000-0000-000000000021"),
                Code              = "KINE",
                NameFr            = "Kinésithérapie & Rééducation",
                NameAr            = "العلاج الطبيعي وإعادة التأهيل",
                IconUrl           = "/icons/specialties/physiotherapy.svg",
                IsActive          = true,
                DisplayOrder      = 21,
                CreatedAt         = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            },
            new Specialty
            {
                Id                = new Guid("00000000-0000-0000-0000-000000000022"),
                Code              = "STOMATO",
                NameFr            = "Stomatologie & Chirurgie Maxillo-faciale",
                NameAr            = "جراحة الفم والوجه والفكين",
                IconUrl           = "/icons/specialties/stomatology.svg",
                IsActive          = true,
                DisplayOrder      = 22,
                CreatedAt         = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            },
            new Specialty
            {
                Id                = new Guid("00000000-0000-0000-0000-000000000023"),
                Code              = "ONCO",
                NameFr            = "Oncologie",
                NameAr            = "علم الأورام",
                IconUrl           = "/icons/specialties/oncology.svg",
                IsActive          = true,
                DisplayOrder      = 23,
                CreatedAt         = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            },
            new Specialty
            {
                Id                = new Guid("00000000-0000-0000-0000-000000000024"),
                Code              = "HEMATO",
                NameFr            = "Hématologie",
                NameAr            = "أمراض الدم",
                IconUrl           = "/icons/specialties/hematology.svg",
                IsActive          = true,
                DisplayOrder      = 24,
                CreatedAt         = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            },
            new Specialty
            {
                Id                = new Guid("00000000-0000-0000-0000-000000000025"),
                Code              = "ANESTHO",
                NameFr            = "Anesthésie-Réanimation",
                NameAr            = "التخدير والإنعاش",
                IconUrl           = "/icons/specialties/anesthesiology.svg",
                IsActive          = true,
                DisplayOrder      = 25,
                CreatedAt         = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            }
        ];
    }
}
