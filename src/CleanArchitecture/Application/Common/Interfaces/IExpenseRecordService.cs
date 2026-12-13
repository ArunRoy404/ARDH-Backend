using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using CleanArchitecture.Shared.Domain.Enums;
using CleanArchitecture.Shared.Models;
using CleanArchitecture.Shared.Models.BulkDelete;
using CleanArchitecture.Shared.Models.Expenses;

namespace CleanArchitecture.Application.Common.Interfaces;

public interface IExpenseRecordService
{
    Task<PaginatedList<ExpenseRecordViewModel>> GetPaginated(
        int page,
        int pageSize,
        string? search,
        ExpenseCategory? category,
        ExpenseStatus? status,
        ExpenseNature? nature,
        Guid? buildingId,
        Guid? vendorId,
        Guid? apartmentId,
        DateTime? startDate,
        DateTime? endDate,
        CancellationToken cancellationToken,
        string? sortBy = null,
        string? sortDir = null,
        bool reportSort = false);

    Task<ExpenseRecordViewModel> GetById(Guid id, CancellationToken cancellationToken);

    Task Create(ExpenseRecordCreateRequest request, CancellationToken cancellationToken);

    Task Update(Guid id, ExpenseRecordUpdateRequest request, CancellationToken cancellationToken);

    Task Delete(Guid id, CancellationToken cancellationToken);
    Task<BulkDeleteResult> BulkDelete(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken);

    Task UpdateStatus(Guid id, ExpenseRecordStatusUpdateRequest request, CancellationToken cancellationToken);

    Task<byte[]> ExportToXlsx(
        string? search,
        ExpenseCategory? category,
        ExpenseStatus? status,
        ExpenseNature? nature,
        Guid? buildingId,
        Guid? vendorId,
        DateTime? startDate,
        DateTime? endDate,
        CancellationToken cancellationToken,
        string? sortBy = null,
        string? sortDir = null,
        bool reportSort = false);
}
