using DoctorConnect.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DoctorConnect.Infrastructure.Data.Configurations;

public class PatientDocumentConfiguration : IEntityTypeConfiguration<PatientDocument>
{
    public void Configure(EntityTypeBuilder<PatientDocument> builder)
    {
        builder.HasKey(d => d.Id);
        builder.Property(d => d.Id)
            .HasColumnName("DocumentId")
            .HasDefaultValueSql("NEWSEQUENTIALID()");

        builder.Property(d => d.DocumentType).HasConversion<int>().HasColumnType("int");

        builder.Property(d => d.FileName).HasMaxLength(500).IsRequired();
        builder.Property(d => d.FileUrl).HasMaxLength(1000).IsRequired();
        builder.Property(d => d.Description).HasMaxLength(1000);

        builder.Property(d => d.IsDeleted).HasDefaultValue(false);
        builder.Property(d => d.CreatedAt)
            .HasDefaultValueSql("GETUTCDATE()")
            .ValueGeneratedOnAdd();

        // PatientId → Users.UserId
        builder.HasOne(d => d.Patient)
            .WithMany()
            .HasForeignKey(d => d.PatientId)
            .HasConstraintName("FK_PatientDocuments_Users_PatientId")
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(d => d.Doctor)
            .WithMany(doc => doc.PatientDocuments)
            .HasForeignKey(d => d.DoctorId)
            .HasConstraintName("FK_PatientDocuments_Doctors_DoctorId")
            .IsRequired(false)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(d => d.Appointment)
            .WithMany()
            .HasForeignKey(d => d.AppointmentId)
            .HasConstraintName("FK_PatientDocuments_Appointments_AppointmentId")
            .IsRequired(false)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasIndex(d => d.PatientId)
            .HasFilter("[IsDeleted] = 0")
            .HasDatabaseName("IX_PatientDocuments_PatientId");

        builder.HasIndex(d => new { d.DoctorId, d.PatientId })
            .HasFilter("[IsDeleted] = 0")
            .HasDatabaseName("IX_PatientDocuments_DoctorId_PatientId");

        builder.ToTable("PatientDocuments");
    }
}
