using System;
using System.Threading;
using System.Threading.Tasks;
using CleanArchitecture.Shared.Models;
using CleanArchitecture.Shared.Models.Occupancy;

namespace CleanArchitecture.Application.Common.Interfaces;

public interface IOccupancyReportService
{
    Task<PaginatedList<OccupancyReportItemViewModel>> GetOccupancyReport(
        Guid? buildingId,
        Guid? apartmentId,
        DateTime fromDate,
        DateTime toDate,
        int page,
        int pageSize,
        CancellationToken cancellationToken, string? sortBy = null, string? sortDir = null);

    Task<OccupancyReportSummaryViewModel> GetOccupancyReportSummary(
        Guid? buildingId,
        Guid? apartmentId,
        DateTime fromDate,
        DateTime toDate,
        CancellationToken cancellationToken);

    Task<byte[]> ExportOccupancyReportToXlsx(
        Guid? buildingId,
        Guid? apartmentId,
        DateTime fromDate,
        DateTime toDate,
        CancellationToken cancellationToken, string? sortBy = null, string? sortDir = null);
    Task<PaginatedList<VarianceReportItemViewModel>> GetVarianceReport(
        Guid? buildingId, Guid? apartmentId, DateTime fromDate, DateTime toDate,
        int page, int pageSize, CancellationToken cancellationToken, string? sortBy = null, string? sortDir = null);

    Task<VarianceReportSummaryViewModel> GetVarianceReportSummary(
        Guid? buildingId, Guid? apartmentId, DateTime fromDate, DateTime toDate,
        CancellationToken cancellationToken);

    Task<byte[]> ExportVarianceReportToXlsx(
        Guid? buildingId, Guid? apartmentId, DateTime fromDate, DateTime toDate,
        CancellationToken cancellationToken, string? sortBy = null, string? sortDir = null);
}
