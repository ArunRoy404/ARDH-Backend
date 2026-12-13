using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using CleanArchitecture.Shared.Domain.Enums;
using CleanArchitecture.Shared.Models;
using CleanArchitecture.Shared.Models.BulkDelete;
using CleanArchitecture.Shared.Models.Maintenance;

namespace CleanArchitecture.Application.Common.Interfaces;

public interface IMaintenanceRequestService
{
    Task<PaginatedList<MaintenanceRequestViewModel>> GetPaginated(
        int page,
        int pageSize,
        string? search,
        MaintenanceStatus? status,
        MaintenancePriority? priority,
        string? category,
        Guid? buildingId,
        Guid? vendorId,
        Guid? equipmentId,
        Guid? apartmentId,
        CancellationToken cancellationToken, string? sortBy = null, string? sortDir = null);

    Task<MaintenanceRequestViewModel> GetById(Guid id, CancellationToken cancellationToken);

    Task<byte[]> ExportToXlsx(
        string? search,
        MaintenanceStatus? status,
        MaintenancePriority? priority,
        string? category,
        Guid? buildingId,
        Guid? vendorId,
        Guid? equipmentId,
        Guid? apartmentId,
        CancellationToken cancellationToken, string? sortBy = null, string? sortDir = null);

    Task Create(MaintenanceRequestCreateRequest request, CancellationToken cancellationToken);

    Task Update(Guid id, MaintenanceRequestUpdateRequest request, CancellationToken cancellationToken);

    Task Delete(Guid id, CancellationToken cancellationToken);
    Task<BulkDeleteResult> BulkDelete(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken);

    Task UpdateStatus(Guid id, MaintenanceRequestStatusUpdateRequest request, CancellationToken cancellationToken);

    Task Assign(Guid id, MaintenanceRequestAssignRequest request, CancellationToken cancellationToken);

    Task<MaintenanceRequestStatsViewModel> GetStats(CancellationToken cancellationToken);
}
