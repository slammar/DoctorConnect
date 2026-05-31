using DoctorConnect.Domain.Entities;

namespace DoctorConnect.Domain.Interfaces;

public interface IUnitOfWork : IDisposable
{
    IAppointmentRepository         Appointments      { get; }
    IDoctorRepository              Doctors           { get; }
    IDoctorAvailabilityRepository  Availabilities    { get; }
    IPatientRepository             Patients          { get; }
    IUserRepository                Users             { get; }
    ISpecialtyRepository           Specialties       { get; }
    IRepository<BlockedTime>       BlockedTimes      { get; }
    INotificationRepository        Notifications     { get; }
    IReviewRepository              Reviews           { get; }
    IRepository<PatientDocument>   PatientDocuments  { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
    Task BeginTransactionAsync(CancellationToken cancellationToken = default);
    Task CommitTransactionAsync(CancellationToken cancellationToken = default);
    Task RollbackTransactionAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Executes <paramref name="operation"/> inside a transaction that is
    /// compatible with the configured retry execution strategy.
    /// Use this instead of BeginTransaction/Commit when retries are enabled.
    /// </summary>
    Task ExecuteInTransactionAsync(Func<CancellationToken, Task> operation, CancellationToken cancellationToken = default);
}
