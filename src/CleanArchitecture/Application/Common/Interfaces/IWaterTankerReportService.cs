using CleanArchitecture.Shared.Models;
using CleanArchitecture.Shared.Models.WaterTanker;

namespace CleanArchitecture.Application.Common.Interfaces;

public interface IWaterTankerReportService
{
    Task<PaginatedList<WaterTankerReportItemViewModel>> GetWaterTankerReport(
        Guid? buildingId, DateTime fromDate, DateTime toDate, int page, int pageSize, CancellationToken cancellationToken, string? sortBy = null, string? sortDir = null);

    Task<WaterTankerReportSummaryViewModel> GetWaterTankerReportSummary(
        Guid? buildingId, DateTime fromDate, DateTime toDate, CancellationToken cancellationToken);

    Task<byte[]> ExportWaterTankerReportToXlsx(
        Guid? buildingId, DateTime fromDate, DateTime toDate, CancellationToken cancellationToken, string? sortBy = null, string? sortDir = null);
}
