using DoctorConnect.Domain.Entities;
using DoctorConnect.Domain.Interfaces;
using DoctorConnect.Infrastructure.Data;
using DoctorConnect.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace DoctorConnect.Infrastructure.UnitOfWork;

public class UnitOfWork : IUnitOfWork
{
    private readonly ApplicationDbContext _context;
    private IDbContextTransaction? _transaction;

    private IAppointmentRepository?        _appointments;
    private IDoctorRepository?             _doctors;
    private IDoctorAvailabilityRepository? _availabilities;
    private IPatientRepository?            _patients;
    private IUserRepository?               _users;
    private ISpecialtyRepository?          _specialties;
    private IRepository<BlockedTime>?      _blockedTimes;
    private INotificationRepository?       _notifications;
    private IReviewRepository?             _reviews;
    private IRepository<PatientDocument>?  _patientDocuments;

    public UnitOfWork(ApplicationDbContext context)
    {
        _context = context;
    }

    public IAppointmentRepository Appointments
        => _appointments ??= new AppointmentRepository(_context);

    public IDoctorRepository Doctors
        => _doctors ??= new DoctorRepository(_context);

    public IDoctorAvailabilityRepository Availabilities
        => _availabilities ??= new AvailabilityRepository(_context);

    public IPatientRepository Patients
        => _patients ??= new PatientRepository(_context);

    public IUserRepository Users
        => _users ??= new UserRepository(_context);

    public ISpecialtyRepository Specialties
        => _specialties ??= new SpecialtyRepository(_context);

    public IRepository<BlockedTime> BlockedTimes
        => _blockedTimes ??= new GenericRepository<BlockedTime>(_context);

    public INotificationRepository Notifications
        => _notifications ??= new NotificationRepository(_context);

    public IReviewRepository Reviews
        => _reviews ??= new ReviewRepository(_context);

    public IRepository<PatientDocument> PatientDocuments
        => _patientDocuments ??= new GenericRepository<PatientDocument>(_context);

    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        => await _context.SaveChangesAsync(cancellationToken);

    public async Task BeginTransactionAsync(CancellationToken cancellationToken = default)
        => _transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

    public async Task CommitTransactionAsync(CancellationToken cancellationToken = default)
    {
        if (_transaction is null) throw new InvalidOperationException("No active transaction.");
        await _transaction.CommitAsync(cancellationToken);
        await _transaction.DisposeAsync();
        _transaction = null;
    }

    public async Task RollbackTransactionAsync(CancellationToken cancellationToken = default)
    {
        if (_transaction is null) return;
        await _transaction.RollbackAsync(cancellationToken);
        await _transaction.DisposeAsync();
        _transaction = null;
    }

    public Task ExecuteInTransactionAsync(
        Func<CancellationToken, Task> operation,
        CancellationToken cancellationToken = default)
    {
        var strategy = _context.Database.CreateExecutionStrategy();
        return strategy.ExecuteAsync(async ct =>
        {
            await using var tx = await _context.Database.BeginTransactionAsync(ct);
            try
            {
                await operation(ct);
                await tx.CommitAsync(ct);
            }
            catch
            {
                await tx.RollbackAsync(ct);
                throw;
            }
        }, cancellationToken);
    }

    public void Dispose()
    {
        _transaction?.Dispose();
        _context.Dispose();
    }
}
