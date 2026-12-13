using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using CleanArchitecture.Shared.Domain.Enums;
using CleanArchitecture.Shared.Models;
using CleanArchitecture.Shared.Models.BulkDelete;
using CleanArchitecture.Shared.Models.Income;

namespace CleanArchitecture.Application.Common.Interfaces;

public interface IIncomeRecordService
{
    Task<PaginatedList<IncomeRecordViewModel>> GetPaginated(
        int page,
        int pageSize,
        string? search,
        IncomeType? incomeType,
        IncomeStatus? status,
        Guid? buildingId,
        Guid? apartmentId,
        DateTime? startDate,
        DateTime? endDate,
        CancellationToken cancellationToken,
        Guid? ownerId = null,
        string? sortBy = null,
        string? sortDir = null,
        bool reportSort = false);

    Task<IncomeRecordViewModel> GetById(Guid id, CancellationToken cancellationToken);

    Task Create(IncomeRecordCreateRequest request, CancellationToken cancellationToken);

    Task Update(Guid id, IncomeRecordUpdateRequest request, CancellationToken cancellationToken);

    Task Delete(Guid id, CancellationToken cancellationToken);
    Task<BulkDeleteResult> BulkDelete(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken);

    Task UpdateStatus(Guid id, IncomeRecordStatusUpdateRequest request, CancellationToken cancellationToken);

    Task<byte[]> GenerateReceiptPdf(Guid id, CancellationToken cancellationToken);

    Task<byte[]> ExportToXlsx(
        string? search,
        IncomeType? incomeType,
        IncomeStatus? status,
        Guid? buildingId,
        DateTime? startDate,
        DateTime? endDate,
        CancellationToken cancellationToken,
        Guid? apartmentId = null,
        Guid? ownerId = null,
        string? sortBy = null,
        string? sortDir = null,
        bool reportSort = false);
}
