using CleanArchitecture.Application.Common.Interfaces;
using CleanArchitecture.Application.Common.Utilities;
using CleanArchitecture.Shared.Models;
using CleanArchitecture.Shared.Models.WaterTanker;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;

namespace CleanArchitecture.Web.Controller;

[Authorize]
[Route("api/expenses/water-tankers")]
public class WaterTankerReportsController(IWaterTankerReportService reportService) : BaseController
{
    /// <summary>Lists water tanker deliveries within an inclusive date range, across all statuses.</summary>
    /// <remarks>
    /// sortBy allowed: expenseDate, buildingName, flatNumber, tankerNumber, timeOfDelivery, deliveryDriverName, managerInAttendance, litersFilled, amount, vendorName, status, reference. sortDir: asc (default) or desc.
    /// </remarks>
    [HttpGet]
    [SwaggerResponse(200, "Water tanker deliveries retrieved successfully.", typeof(PaginatedList<WaterTankerReportItemViewModel>))]
    [SwaggerResponse(400, "Missing or invalid date range.")]
    [SwaggerResponse(401, "Unauthorized access.")]
    [SwaggerResponse(403, "Access denied.")]
    public async Task<ActionResult<PaginatedList<WaterTankerReportItemViewModel>>> GetWaterTankerReport(
        [FromQuery] DateTime fromDate, [FromQuery] DateTime toDate, [FromQuery] Guid? buildingId = null,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 10, CancellationToken cancellationToken = default,
        [FromQuery] string? sortBy = null, [FromQuery] string? sortDir = null)
    {
        return Ok(await reportService.GetWaterTankerReport(buildingId, fromDate, toDate, page, pageSize, cancellationToken, sortBy: sortBy, sortDir: sortDir));
    }

    /// <summary>Returns delivery count, total litres and total amount for the same report filters.</summary>
    [HttpGet("summary")]
    [SwaggerResponse(200, "Water tanker summary retrieved successfully.", typeof(WaterTankerReportSummaryViewModel))]
    [SwaggerResponse(400, "Missing or invalid date range.")]
    [SwaggerResponse(401, "Unauthorized access.")]
    [SwaggerResponse(403, "Access denied.")]
    public async Task<ActionResult<WaterTankerReportSummaryViewModel>> GetWaterTankerReportSummary(
        [FromQuery] DateTime fromDate, [FromQuery] DateTime toDate, [FromQuery] Guid? buildingId = null,
        CancellationToken cancellationToken = default)
    {
        return Ok(await reportService.GetWaterTankerReportSummary(buildingId, fromDate, toDate, cancellationToken));
    }

    /// <summary>Exports matching deliveries and one totals row to XLSX; empty reports contain only headers.</summary>
    /// <remarks>
    /// sortBy allowed: expenseDate, buildingName, flatNumber, tankerNumber, timeOfDelivery, deliveryDriverName, managerInAttendance, litersFilled, amount, vendorName, status, reference. sortDir: asc (default) or desc.
    /// </remarks>
    [HttpGet("export")]
    [SwaggerResponse(200, "Water tanker XLSX exported successfully.", typeof(FileResult))]
    [SwaggerResponse(400, "Missing or invalid date range.")]
    [SwaggerResponse(401, "Unauthorized access.")]
    [SwaggerResponse(403, "Access denied.")]
    public async Task<IActionResult> ExportWaterTankerReport(
        [FromQuery] DateTime fromDate, [FromQuery] DateTime toDate, [FromQuery] Guid? buildingId = null,
        CancellationToken cancellationToken = default,
        [FromQuery] string? sortBy = null, [FromQuery] string? sortDir = null)
    {
        var bytes = await reportService.ExportWaterTankerReportToXlsx(buildingId, fromDate, toDate, cancellationToken, sortBy: sortBy, sortDir: sortDir);
        return File(bytes, XlsxHelper.ContentType, "water_tanker_report.xlsx");
    }
}
