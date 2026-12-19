using System;
using System.Threading;
using System.Threading.Tasks;
using CleanArchitecture.Application;
using CleanArchitecture.Application.Common.Exceptions;
using CleanArchitecture.Application.Repositories;
using CleanArchitecture.Infrastructure.Data;
using CleanArchitecture.Infrastructure.Interface;

namespace CleanArchitecture.Infrastructure;

public class UnitOfWork : IUnitOfWork
{
    private readonly ApplicationDbContext _context;

    public IUserRepository UserRepository { get; }
    public IForgotPasswordRepository ForgotPasswordRepository { get; }
    public IBuildingRepository BuildingRepository { get; }
    public ISettingRepository SettingRepository { get; }
    public IDeletedHistoryRepository DeletedHistoryRepository { get; }
    public IOwnerRepository OwnerRepository { get; }
    public IApartmentRepository ApartmentRepository { get; }
    public ITenantRepository TenantRepository { get; }
    public ITenantMoveOutRecordRepository TenantMoveOutRecordRepository { get; }
    public IVendorRepository VendorRepository { get; }
    public IEquipmentRepository EquipmentRepository { get; }
    public IAmcContractRepository AmcContractRepository { get; }
    public IMaintenanceRequestRepository MaintenanceRequestRepository { get; }
    public IIncomeRecordRepository IncomeRecordRepository { get; }
    public IExpenseRecordRepository ExpenseRecordRepository { get; }
    public INotificationRepository NotificationRepository { get; }
    public INotificationRecipientRepository NotificationRecipientRepository { get; }
    public IActivityRepository ActivityRepository { get; }
    public IBulkUploadRepository BulkUploadRepository { get; }
    public IEmailReminderLogRepository EmailReminderLogRepository { get; }
    public ITenantRentHistoryRepository TenantRentHistoryRepository { get; }
    public IApartmentChargeHistoryRepository ApartmentChargeHistoryRepository { get; }
    public IReminderSettingRepository ReminderSettingRepository { get; }

    public UnitOfWork(ApplicationDbContext dbContext)
    {
        _context = dbContext;
        UserRepository = new UserRepository(_context);
        ForgotPasswordRepository = new ForgotPasswordRepository(_context);
        BuildingRepository = new BuildingRepository(_context);
        SettingRepository = new SettingRepository(_context);
        DeletedHistoryRepository = new DeletedHistoryRepository(_context);
        OwnerRepository = new OwnerRepository(_context);
        ApartmentRepository = new ApartmentRepository(_context);
        TenantRepository = new TenantRepository(_context);
        TenantMoveOutRecordRepository = new TenantMoveOutRecordRepository(_context);
        VendorRepository = new VendorRepository(_context);
        EquipmentRepository = new EquipmentRepository(_context);
        AmcContractRepository = new AmcContractRepository(_context);
        MaintenanceRequestRepository = new MaintenanceRequestRepository(_context);
        IncomeRecordRepository = new IncomeRecordRepository(_context);
        ExpenseRecordRepository = new ExpenseRecordRepository(_context);
        NotificationRepository = new NotificationRepository(_context);
        NotificationRecipientRepository = new NotificationRecipientRepository(_context);
        ActivityRepository = new ActivityRepository(_context);
        BulkUploadRepository = new BulkUploadRepository(_context);
        EmailReminderLogRepository = new EmailReminderLogRepository(_context);
        TenantRentHistoryRepository = new TenantRentHistoryRepository(_context);
        ApartmentChargeHistoryRepository = new ApartmentChargeHistoryRepository(_context);
        ReminderSettingRepository = new ReminderSettingRepository(_context);
    }

    public async Task SaveChangesAsync(CancellationToken token)
        => await _context.SaveChangesAsync(token);

    public void ClearChangeTracker()
        => _context.ChangeTracker.Clear();

    public async Task ExecuteTransactionAsync(Action action, CancellationToken token)
    {
        using var transaction = await _context.Database.BeginTransactionAsync(token);
        try
        {
            action();
            await _context.SaveChangesAsync(token);
            await transaction.CommitAsync(token);
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync(token);

            // Preserve business-level errors thrown inside the transaction so the
            // original meaningful message reaches the client untouched.
            if (ex is UserFriendlyException)
            {
                throw;
            }

            throw TransactionException.TransactionNotExecuteException(ex);
        }
    }

    public async Task ExecuteTransactionAsync(Func<Task> action, CancellationToken token)
    {
        using var transaction = await _context.Database.BeginTransactionAsync(token);
        try
        {
            await action();
            await _context.SaveChangesAsync(token);
            await transaction.CommitAsync(token);
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync(token);

            // Preserve business-level errors thrown inside the transaction so the
            // original meaningful message reaches the client untouched.
            if (ex is UserFriendlyException)
            {
                throw;
            }

            throw TransactionException.TransactionNotExecuteException(ex);
        }
    }
}
