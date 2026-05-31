-- Apply InitialCreate migration manually
-- Run: sqlcmd -S "(localdb)\MSSQLLocalDB" -d DoctorConnectDb -i schema.sql

CREATE TABLE [Specialties] (
    [SpecialtyId] uniqueidentifier NOT NULL DEFAULT NEWSEQUENTIALID(),
    [Code] nvarchar(30) COLLATE Latin1_General_CI_AI NOT NULL,
    [NameFr] nvarchar(150) NOT NULL,
    [NameAr] nvarchar(150) NOT NULL,
    [IconUrl] nvarchar(500) NULL,
    [IsActive] bit NOT NULL DEFAULT 1,
    [DisplayOrder] int NOT NULL DEFAULT 0,
    [CreatedAt] datetime2 NOT NULL DEFAULT GETUTCDATE(),
    [UpdatedAt] datetime2 NULL,
    [IsDeleted] bit NOT NULL DEFAULT 0,
    [CreatedBy] nvarchar(max) NULL,
    [UpdatedBy] nvarchar(max) NULL,
    CONSTRAINT [PK_Specialties] PRIMARY KEY ([SpecialtyId])
);
GO

CREATE TABLE [Users] (
    [UserId] uniqueidentifier NOT NULL DEFAULT NEWSEQUENTIALID(),
    [FirstName] nvarchar(100) NOT NULL,
    [LastName] nvarchar(100) NOT NULL,
    [Email] nvarchar(256) COLLATE Latin1_General_CI_AI NOT NULL,
    [PasswordHash] nvarchar(512) NOT NULL,
    [PhoneNumber] nvarchar(20) NULL,
    [Gender] int NOT NULL,
    [DateOfBirth] datetime2 NULL,
    [Role] int NOT NULL,
    [IsEmailVerified] bit NOT NULL DEFAULT 0,
    [IsActive] bit NOT NULL DEFAULT 1,
    [RefreshToken] nvarchar(512) NULL,
    [RefreshTokenExpiryTime] datetime2 NULL,
    [ProfilePictureUrl] nvarchar(1000) NULL,
    [Address] nvarchar(500) NULL,
    [City] nvarchar(100) NULL,
    [CreatedAt] datetime2 NOT NULL DEFAULT GETUTCDATE(),
    [UpdatedAt] datetime2 NULL,
    [IsDeleted] bit NOT NULL DEFAULT 0,
    [CreatedBy] nvarchar(max) NULL,
    [UpdatedBy] nvarchar(max) NULL,
    CONSTRAINT [PK_Users] PRIMARY KEY ([UserId])
);
GO

CREATE TABLE [Doctors] (
    [DoctorId] uniqueidentifier NOT NULL DEFAULT NEWSEQUENTIALID(),
    [UserId] uniqueidentifier NOT NULL,
    [SpecialtyId] uniqueidentifier NOT NULL,
    [LicenseNumber] nvarchar(50) COLLATE Latin1_General_CI_AI NOT NULL,
    [Biography] nvarchar(2000) NULL,
    [YearsOfExperience] int NOT NULL DEFAULT 0,
    [ConsultationFee] decimal(10, 3) NOT NULL DEFAULT 0,
    [ClinicName] nvarchar(200) NULL,
    [ClinicAddress] nvarchar(500) NULL,
    [City] nvarchar(100) COLLATE Latin1_General_CI_AI NULL,
    [Latitude] float NULL,
    [Longitude] float NULL,
    [ConsultationDurationMinutes] int NOT NULL DEFAULT 30,
    [IsAvailable] bit NOT NULL DEFAULT 1,
    [IsVerified] bit NOT NULL DEFAULT 0,
    [Rating] decimal(3, 2) NOT NULL DEFAULT 0.00,
    [TotalReviews] int NOT NULL DEFAULT 0,
    [SubscriptionTier] int NOT NULL DEFAULT 0,
    [CreatedAt] datetime2 NOT NULL DEFAULT GETUTCDATE(),
    [UpdatedAt] datetime2 NULL,
    [IsDeleted] bit NOT NULL DEFAULT 0,
    [CreatedBy] nvarchar(max) NULL,
    [UpdatedBy] nvarchar(max) NULL,
    CONSTRAINT [PK_Doctors] PRIMARY KEY ([DoctorId]),
    CONSTRAINT [FK_Doctors_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([UserId]) ON DELETE CASCADE,
    CONSTRAINT [FK_Doctors_Specialties_SpecialtyId] FOREIGN KEY ([SpecialtyId]) REFERENCES [Specialties] ([SpecialtyId]) ON DELETE NO ACTION
);
GO

CREATE TABLE [Patients] (
    [PatientId] uniqueidentifier NOT NULL DEFAULT NEWSEQUENTIALID(),
    [UserId] uniqueidentifier NOT NULL,
    [BloodType] nvarchar(5) NULL,
    [Allergies] nvarchar(1000) NULL,
    [ChronicConditions] nvarchar(1000) NULL,
    [EmergencyContactName] nvarchar(100) NULL,
    [EmergencyContactPhone] nvarchar(20) NULL,
    [InsuranceProvider] nvarchar(200) NULL,
    [InsuranceNumber] nvarchar(100) NULL,
    [CreatedAt] datetime2 NOT NULL DEFAULT GETUTCDATE(),
    [UpdatedAt] datetime2 NULL,
    [IsDeleted] bit NOT NULL DEFAULT 0,
    [CreatedBy] nvarchar(max) NULL,
    [UpdatedBy] nvarchar(max) NULL,
    CONSTRAINT [PK_Patients] PRIMARY KEY ([PatientId]),
    CONSTRAINT [FK_Patients_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([UserId]) ON DELETE CASCADE
);
GO

CREATE TABLE [Appointments] (
    [AppointmentId] uniqueidentifier NOT NULL DEFAULT NEWSEQUENTIALID(),
    [PatientId] uniqueidentifier NOT NULL,
    [DoctorId] uniqueidentifier NOT NULL,
    [AppointmentDate] date NOT NULL,
    [StartTime] time(0) NOT NULL,
    [EndTime] time(0) NOT NULL,
    [Status] int NOT NULL DEFAULT 0,
    [ReasonForVisit] nvarchar(500) NULL,
    [Notes] nvarchar(2000) NULL,
    [CancellationReason] nvarchar(500) NULL,
    [IsFirstVisit] bit NOT NULL DEFAULT 0,
    [IsVirtual] bit NOT NULL DEFAULT 0,
    [MeetingLink] nvarchar(500) NULL,
    [Fee] decimal(10, 3) NULL,
    [IsPaid] bit NOT NULL DEFAULT 0,
    [ConfirmedAt] datetime2 NULL,
    [CancelledAt] datetime2 NULL,
    [ReminderSentAt] datetime2 NULL,
    [RowVersion] rowversion NOT NULL,
    [CreatedAt] datetime2 NOT NULL DEFAULT GETUTCDATE(),
    [UpdatedAt] datetime2 NULL,
    [IsDeleted] bit NOT NULL DEFAULT 0,
    [CreatedBy] nvarchar(max) NULL,
    [UpdatedBy] nvarchar(max) NULL,
    CONSTRAINT [PK_Appointments] PRIMARY KEY ([AppointmentId]),
    CONSTRAINT [CK_Appointments_EndTime_AfterStartTime] CHECK ([EndTime] > [StartTime]),
    CONSTRAINT [FK_Appointments_Users_PatientId] FOREIGN KEY ([PatientId]) REFERENCES [Users] ([UserId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Appointments_Doctors_DoctorId] FOREIGN KEY ([DoctorId]) REFERENCES [Doctors] ([DoctorId]) ON DELETE NO ACTION
);
GO

CREATE TABLE [DoctorAvailabilities] (
    [DoctorAvailabilityId] uniqueidentifier NOT NULL DEFAULT NEWSEQUENTIALID(),
    [DoctorId] uniqueidentifier NOT NULL,
    [DayOfWeek] tinyint NOT NULL,
    [StartTime] time(0) NOT NULL,
    [EndTime] time(0) NOT NULL,
    [IsActive] bit NOT NULL DEFAULT 1,
    [CreatedAt] datetime2 NOT NULL DEFAULT GETUTCDATE(),
    [UpdatedAt] datetime2 NULL,
    [IsDeleted] bit NOT NULL DEFAULT 0,
    [CreatedBy] nvarchar(max) NULL,
    [UpdatedBy] nvarchar(max) NULL,
    CONSTRAINT [PK_DoctorAvailabilities] PRIMARY KEY ([DoctorAvailabilityId]),
    CONSTRAINT [CK_DoctorAvailabilities_EndTime_AfterStartTime] CHECK ([EndTime] > [StartTime]),
    CONSTRAINT [FK_DoctorAvailabilities_Doctors_DoctorId] FOREIGN KEY ([DoctorId]) REFERENCES [Doctors] ([DoctorId]) ON DELETE CASCADE
);
GO

-- Indexes
CREATE UNIQUE INDEX [IX_Users_Email] ON [Users] ([Email]);
CREATE INDEX [IX_Users_PhoneNumber] ON [Users] ([PhoneNumber]) WHERE [PhoneNumber] IS NOT NULL;
CREATE INDEX [IX_Users_IsDeleted] ON [Users] ([IsDeleted]) WHERE [IsDeleted] = 0;
CREATE UNIQUE INDEX [IX_Specialties_Code] ON [Specialties] ([Code]);
CREATE INDEX [IX_Specialties_IsActive_DisplayOrder] ON [Specialties] ([IsActive], [DisplayOrder]);
CREATE UNIQUE INDEX [UX_Doctors_LicenseNumber] ON [Doctors] ([LicenseNumber]);
CREATE INDEX [IX_Doctors_SpecialtyId] ON [Doctors] ([SpecialtyId]);
CREATE INDEX [IX_Doctors_City] ON [Doctors] ([City]) WHERE [City] IS NOT NULL AND [IsDeleted] = 0;
CREATE INDEX [IX_Doctors_SpecialtyId_City] ON [Doctors] ([SpecialtyId], [City]) WHERE [IsDeleted] = 0 AND [IsAvailable] = 1;
CREATE INDEX [IX_Doctors_IsVerified_IsAvailable_SubscriptionTier] ON [Doctors] ([IsVerified], [IsAvailable], [SubscriptionTier]) WHERE [IsDeleted] = 0;
CREATE INDEX [IX_Appointments_DoctorId_AppointmentDate] ON [Appointments] ([DoctorId], [AppointmentDate]) WHERE [IsDeleted] = 0;
CREATE INDEX [IX_Appointments_Status] ON [Appointments] ([Status]) WHERE [IsDeleted] = 0;
CREATE INDEX [IX_Appointments_PatientId] ON [Appointments] ([PatientId]);
CREATE INDEX [IX_Appointments_DoctorId_AppointmentDate_Status] ON [Appointments] ([DoctorId], [AppointmentDate], [Status]) WHERE [IsDeleted] = 0 AND [Status] NOT IN (2, 4);
CREATE UNIQUE INDEX [UX_DoctorAvailabilities_DoctorId_Day_StartTime] ON [DoctorAvailabilities] ([DoctorId], [DayOfWeek], [StartTime]) WHERE [IsDeleted] = 0 AND [IsActive] = 1;
GO

-- Seed specialties
INSERT INTO [Specialties] ([SpecialtyId],[Code],[NameFr],[NameAr],[IconUrl],[IsActive],[DisplayOrder],[IsDeleted],[CreatedAt])
VALUES
(N'00000000-0000-0000-0000-000000000001',N'GENERAL',    N'Médecin Généraliste',       N'طبيب عام',              N'/icons/specialties/general.svg',       1,1, 0,'2024-01-01'),
(N'00000000-0000-0000-0000-000000000002',N'CARDIO',     N'Cardiologie',               N'أمراض القلب',           N'/icons/specialties/cardiology.svg',    1,2, 0,'2024-01-01'),
(N'00000000-0000-0000-0000-000000000003',N'DERMATO',    N'Dermatologie',              N'الأمراض الجلدية',       N'/icons/specialties/dermatology.svg',   1,3, 0,'2024-01-01'),
(N'00000000-0000-0000-0000-000000000004',N'DENTISTE',   N'Dentiste',                  N'طب الأسنان',            N'/icons/specialties/dentistry.svg',     1,4, 0,'2024-01-01'),
(N'00000000-0000-0000-0000-000000000005',N'PEDIATRIE',  N'Pédiatrie',                 N'طب الأطفال',            N'/icons/specialties/pediatrics.svg',    1,5, 0,'2024-01-01'),
(N'00000000-0000-0000-0000-000000000006',N'GYNECO',     N'Gynécologie & Obstétrique', N'أمراض النساء والتوليد', N'/icons/specialties/gynecology.svg',    1,6, 0,'2024-01-01'),
(N'00000000-0000-0000-0000-000000000007',N'NEURO',      N'Neurologie',                N'أمراض الأعصاب',         N'/icons/specialties/neurology.svg',     1,7, 0,'2024-01-01'),
(N'00000000-0000-0000-0000-000000000008',N'OPHTALMO',   N'Ophtalmologie',             N'طب العيون',             N'/icons/specialties/ophthalmology.svg', 1,8, 0,'2024-01-01'),
(N'00000000-0000-0000-0000-000000000009',N'ORTHO',      N'Orthopédie',                N'جراحة العظام',          N'/icons/specialties/orthopedics.svg',   1,9, 0,'2024-01-01'),
(N'00000000-0000-0000-0000-000000000010',N'PSYCHIATRIE',N'Psychiatrie',               N'الطب النفسي',           N'/icons/specialties/psychiatry.svg',    1,10,0,'2024-01-01');
GO

-- Mark migration as applied
INSERT INTO [__EFMigrationsHistory] ([MigrationId],[ProductVersion])
VALUES (N'20260409000000_InitialCreate', N'8.0.13');
GO
