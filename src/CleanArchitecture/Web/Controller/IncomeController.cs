using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CleanArchitecture.Application;
using CleanArchitecture.Application.Common.Interfaces;
using CleanArchitecture.Application.Common.Utilities;
using CleanArchitecture.Shared.Domain.Enums;
using CleanArchitecture.Shared.Models;
using CleanArchitecture.Shared.Models.BulkDelete;
using CleanArchitecture.Shared.Models.Income;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;

namespace CleanArchitecture.Web.Controller;

[Authorize]
[Route("api/income")]
public class IncomeController(IIncomeRecordService incomeRecordService, IUnitOfWork unitOfWork) : BaseController
{
    private readonly IIncomeRecordService _incomeRecordService = incomeRecordService;
    private readonly IUnitOfWork _unitOfWork = unitOfWork;

    /// <summary>
    /// [I-01] Retrieves all income records with support for pagination, search, and filters.
    /// </summary>
    /// <remarks>
    /// sortBy allowed: type, amount, flat, building, date, method, status. sortDir: asc (default) or desc.
    /// ownerId filters by the flat's current owner; records without a flat do not match.
    /// startDate and endDate use whole-day bounds; endDate includes the whole day.
    /// All supplied filters are combined with AND.
    /// </remarks>
    [HttpGet]
    [SwaggerResponse(200, "List of income records retrieved successfully.", typeof(PaginatedList<IncomeRecordViewModel>))]
    [SwaggerResponse(401, "Unauthorized access.")]
    public async Task<ActionResult<PaginatedList<IncomeRecordViewModel>>> Get(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] string? search = null,
        [FromQuery] IncomeType? incomeType = null,
        [FromQuery] IncomeStatus? status = null,
        [FromQuery] Guid? buildingId = null,
        [FromQuery] Guid? apartmentId = null,
        [FromQuery] Guid? ownerId = null,
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null,
        CancellationToken cancellationToken = default,
        [FromQuery] string? sortBy = null, [FromQuery] string? sortDir = null)
    {
        var result = await _incomeRecordService.GetPaginated(
            page, pageSize, search, incomeType, status, buildingId, apartmentId, startDate, endDate, cancellationToken,
            ownerId: ownerId, sortBy: sortBy, sortDir: sortDir);
        return Ok(result);
    }

    /// <summary>
    /// [I-02] Retrieves single income record details by ID.
    /// </summary>
    [HttpGet("{id:guid}")]
    [SwaggerResponse(200, "Income record details retrieved successfully.", typeof(IncomeRecordViewModel))]
    [SwaggerResponse(401, "Unauthorized access.")]
    [SwaggerResponse(404, "Income record not found.")]
    public async Task<ActionResult<IncomeRecordViewModel>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await _incomeRecordService.GetById(id, cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// [I-03] Creates a new income record.
    /// </summary>
    /// <remarks>
    /// Mandatory fields: incomeEntity, incomeType, amount, paymentDate, paymentMethod and status.
    /// For ApartmentWise income, buildingId and apartmentId are also mandatory.
    /// Valid enum values (exact):
    ///   incomeEntity = ApartmentWise | GeneralOthers
    ///   incomeType = Rent | Maintenance | SecurityDeposit | WaterCharge | Others
    ///   paymentMethod = TransferFromNestaway | DirectFromTenant | Cash | BankTransfer | Cheque | Others
    ///   status = Paid | Pending | Overdue | Partial
    /// Rules:
    ///   - Amount must be greater than 0.
    ///   - Income for an apartment is only allowed when the apartment is occupied.
    ///   - A duplicate entry (same apartment + income type + amount + payment month) is rejected.
    /// Income cannot predate the linked flat's ARDH lease start. On update this rule applies only
    /// when the payment date or flat changes; existing income and status-only edits are unaffected.
    /// </remarks>
    [HttpPost]
    [SwaggerResponse(200, "Income record created successfully.")]
    [SwaggerResponse(400, "Invalid request payload.")]
    [SwaggerResponse(401, "Unauthorized access.")]
    public async Task<IActionResult> Create([FromBody] IncomeRecordCreateRequest request, CancellationToken cancellationToken)
    {
        await _incomeRecordService.Create(request, cancellationToken);
        return Ok(new { message = "Income record created successfully." });
    }

    /// <summary>
    /// [I-04] Updates details of an existing income record.
    /// </summary>
    /// <remarks>
    /// Mandatory fields: incomeEntity, incomeType, amount, paymentDate, paymentMethod and status.
    /// For ApartmentWise income, buildingId and apartmentId are also mandatory.
    /// Valid enum values (exact):
    ///   incomeEntity = ApartmentWise | GeneralOthers
    ///   incomeType = Rent | Maintenance | SecurityDeposit | WaterCharge | Others
    ///   paymentMethod = TransferFromNestaway | DirectFromTenant | Cash | BankTransfer | Cheque | Others
    ///   status = Paid | Pending | Overdue | Partial
    /// Rules:
    ///   - Amount must be greater than 0.
    ///   - Income for an apartment is only allowed when the apartment is occupied.
    ///   - A duplicate entry (same apartment + income type + amount + payment month) is rejected.
    /// Income cannot predate the linked flat's ARDH lease start. On update this rule applies only
    /// when the payment date or flat changes; existing income and status-only edits are unaffected.
    /// </remarks>
    [HttpPut("{id:guid}")]
    [SwaggerResponse(200, "Income record updated successfully.")]
    [SwaggerResponse(400, "Invalid request payload.")]
    [SwaggerResponse(401, "Unauthorized access.")]
    [SwaggerResponse(404, "Income record not found.")]
    public async Task<IActionResult> Update(Guid id, [FromBody] IncomeRecordUpdateRequest request, CancellationToken cancellationToken)
    {
        await _incomeRecordService.Update(id, request, cancellationToken);
        return Ok(new { message = "Income record updated successfully." });
    }

    /// <summary>
    /// [I-05] Soft-deletes an income record.
    /// </summary>
    [HttpDelete("{id:guid}")]
    [SwaggerResponse(200, "Income record deleted successfully.")]
    [SwaggerResponse(400, "Invalid Admin password.")]
    [SwaggerResponse(401, "Unauthorized access.")]
    [SwaggerResponse(404, "Income record not found.")]
    public async Task<IActionResult> Delete(Guid id, [FromHeader(Name = "X-Admin-Password")] string? adminPassword, CancellationToken cancellationToken)
    {
        if (!await AdminPasswordHelper.IsValidAsync(_unitOfWork, adminPassword))
        {
            return BadRequest(new { message = "Invalid Admin password." });
        }

        await _incomeRecordService.Delete(id, cancellationToken);
        return Ok(new { message = "Income record deleted successfully." });
    }

    /// <summary>
    /// Soft-deletes selected income records with one admin password check.
    /// </summary>
    [HttpPost("bulk-delete")]
    [SwaggerResponse(200, "Bulk delete completed.", typeof(BulkDeleteResult))]
    [SwaggerResponse(400, "Invalid record selection or admin password.")]
    [SwaggerResponse(401, "Unauthorized access.")]
    public async Task<IActionResult> BulkDelete([FromBody] BulkDeleteRequest request, CancellationToken cancellationToken)
    {
        if (request.Ids.Count == 0)
        {
            return BadRequest(new { message = "Select at least one record." });
        }

        if (request.Ids.Contains(Guid.Empty))
        {
            return BadRequest(new { message = "Invalid record id." });
        }

        if (request.Ids.Distinct().Count() > 100)
        {
            return BadRequest(new { message = "You can delete at most 100 records at a time." });
        }

        if (!await AdminPasswordHelper.IsValidAsync(_unitOfWork, request.Password))
        {
            return BadRequest(new { message = "Invalid Admin password." });
        }

        var result = await _incomeRecordService.BulkDelete(request.Ids, cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// [I-06] Updates the status of an income record.
    /// </summary>
    [HttpPatch("{id:guid}/status")]
    [SwaggerResponse(200, "Income record status updated successfully.")]
    [SwaggerResponse(400, "Invalid request payload.")]
    [SwaggerResponse(401, "Unauthorized access.")]
    [SwaggerResponse(404, "Income record not found.")]
    public async Task<IActionResult> UpdateStatus(Guid id, [FromBody] IncomeRecordStatusUpdateRequest request, CancellationToken cancellationToken)
    {
        await _incomeRecordService.UpdateStatus(id, request, cancellationToken);
        return Ok(new { message = "Income status updated successfully." });
    }

    /// <summary>
    /// [I-07] Downloads the PDF receipt for a specific income record.
    /// </summary>
    [HttpGet("download/{id:guid}")]
    [SwaggerResponse(200, "PDF receipt generated and downloaded successfully.", typeof(FileResult))]
    [SwaggerResponse(401, "Unauthorized access.")]
    [SwaggerResponse(404, "Income record not found.")]
    public async Task<IActionResult> DownloadReceipt(Guid id, CancellationToken cancellationToken)
    {
        var bytes = await _incomeRecordService.GenerateReceiptPdf(id, cancellationToken);
        return File(bytes, "application/pdf", $"receipt_{id}.pdf");
    }

    /// <summary>
    /// [I-08] Exports all filtered income records to an XLSX file.
    /// </summary>
    /// <remarks>
    /// sortBy allowed: type, amount, flat, building, date, method, status. sortDir: asc (default) or desc.
    /// Uses the same filters as the income list, including apartmentId and ownerId (the flat's current owner).
    /// Records without a flat do not match ownerId. endDate includes the whole day; startDate starts at midnight.
    /// All supplied filters are combined with AND.
    /// </remarks>
    [HttpGet("download-xlsx")]
    [SwaggerResponse(200, "XLSX file exported and downloaded successfully.", typeof(FileResult))]
    [SwaggerResponse(401, "Unauthorized access.")]
    public async Task<IActionResult> DownloadXlsx(
        [FromQuery] string? search = null,
        [FromQuery] IncomeType? incomeType = null,
        [FromQuery] IncomeStatus? status = null,
        [FromQuery] Guid? buildingId = null,
        [FromQuery] Guid? apartmentId = null,
        [FromQuery] Guid? ownerId = null,
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null,
        CancellationToken cancellationToken = default,
        [FromQuery] string? sortBy = null, [FromQuery] string? sortDir = null)
    {
        var bytes = await _incomeRecordService.ExportToXlsx(
            search, incomeType, status, buildingId, startDate, endDate, cancellationToken,
            apartmentId: apartmentId, ownerId: ownerId, sortBy: sortBy, sortDir: sortDir);
        return File(bytes, CleanArchitecture.Application.Common.Utilities.XlsxHelper.ContentType, "income_records.xlsx");
    }
}
