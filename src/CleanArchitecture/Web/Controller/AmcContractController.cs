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
using CleanArchitecture.Shared.Models.AmcContract;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;

namespace CleanArchitecture.Web.Controller;

[Authorize]
[Route("api/amc-contracts")]
public class AmcContractController(IAmcContractService amcContractService, IUnitOfWork unitOfWork) : BaseController
{
    private readonly IAmcContractService _amcContractService = amcContractService;
    private readonly IUnitOfWork _unitOfWork = unitOfWork;

    /// <summary>
    /// [AMC-01] Retrieves a paginated list of AMC contracts with optional search and filters.
    /// </summary>
    [HttpGet]
    [SwaggerResponse(200, "List of AMC contracts retrieved successfully.", typeof(PaginatedList<AmcContractViewModel>))]
    [SwaggerResponse(401, "Unauthorized access.")]
    public async Task<ActionResult<PaginatedList<AmcContractViewModel>>> Get(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] string? search = null,
        [FromQuery] AmcStatus? status = null,
        [FromQuery] AmcContractType? contractType = null,
        [FromQuery] Guid? vendorId = null,
        [FromQuery] Guid? equipmentId = null,
        CancellationToken cancellationToken = default)
    {
        var contracts = await _amcContractService.GetPaginated(page, pageSize, search, status, contractType, vendorId, equipmentId, cancellationToken);
        return Ok(contracts);
    }

    /// <summary>
    /// [AMC-03] Retrieves summary statistics for AMC contracts.
    /// </summary>
    [HttpGet("stats")]
    [SwaggerResponse(200, "AMC contract statistics retrieved successfully.", typeof(AmcContractStatsViewModel))]
    [SwaggerResponse(401, "Unauthorized access.")]
    public async Task<ActionResult<AmcContractStatsViewModel>> GetStats(CancellationToken cancellationToken)
    {
        var stats = await _amcContractService.GetStats(cancellationToken);
        return Ok(stats);
    }

    /// <summary>
    /// [AMC-02] Retrieves single AMC contract details by ID.
    /// </summary>
    [HttpGet("{id:guid}")]
    [SwaggerResponse(200, "AMC contract details retrieved successfully.", typeof(AmcContractViewModel))]
    [SwaggerResponse(401, "Unauthorized access.")]
    [SwaggerResponse(404, "AMC contract not found.")]
    public async Task<ActionResult<AmcContractViewModel>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var contract = await _amcContractService.GetById(id, cancellationToken);
        return Ok(contract);
    }

    /// <summary>
    /// [AMC-04] Creates a new AMC contract.
    /// </summary>
    /// <remarks>
    /// Mandatory fields: AMC code, contract number, contract title, contract type, equipment ID, vendor ID,
    /// start date, end date, contract amount, payment terms, and service frequency. All other fields are optional.
    /// Valid enum values (exact):
    ///   contractType = Comprehensive | NonComprehensive | PreventativeMaintenance | BreakdownMaintenance | OperationsAndMaintenance | Other
    ///   paymentTerms = BankTransfer | Cheque | Cash | UpiDigitalTransfer | QuarterlyAdvance | MonthlyPostpaid | Other
    ///   serviceFrequency = Monthly | Quarterly | HalfYearly | Yearly | OneTime
    ///   status = Active | Expiring | Expired | Cancelled
    /// AMC code and contract number must each be unique across all contracts (including soft-deleted ones).
    /// </remarks>
    [HttpPost]
    [SwaggerResponse(200, "AMC contract created successfully.")]
    [SwaggerResponse(400, "Invalid request payload, or a duplicate AMC code / contract number.")]
    [SwaggerResponse(401, "Unauthorized access.")]
    public async Task<IActionResult> Create([FromBody] AmcContractCreateRequest request, CancellationToken cancellationToken)
    {
        await _amcContractService.Create(request, cancellationToken);
        return Ok(new { message = "AMC contract created successfully." });
    }

    /// <summary>
    /// [AMC-05] Updates details of an existing AMC contract.
    /// </summary>
    /// <remarks>
    /// Mandatory fields: AMC code, contract number, contract title, contract type, equipment ID, vendor ID,
    /// start date, end date, contract amount, payment terms, and service frequency. All other fields are optional.
    /// Valid enum values (exact):
    ///   contractType = Comprehensive | NonComprehensive | PreventativeMaintenance | BreakdownMaintenance | OperationsAndMaintenance | Other
    ///   paymentTerms = BankTransfer | Cheque | Cash | UpiDigitalTransfer | QuarterlyAdvance | MonthlyPostpaid | Other
    ///   serviceFrequency = Monthly | Quarterly | HalfYearly | Yearly | OneTime
    ///   status = Active | Expiring | Expired | Cancelled
    /// AMC code and contract number must each remain unique across all other contracts (including soft-deleted ones).
    /// </remarks>
    [HttpPut("{id:guid}")]
    [SwaggerResponse(200, "AMC contract updated successfully.")]
    [SwaggerResponse(400, "Invalid request payload, or a duplicate AMC code / contract number.")]
    [SwaggerResponse(401, "Unauthorized access.")]
    [SwaggerResponse(404, "AMC contract not found.")]
    public async Task<IActionResult> Update(Guid id, [FromBody] AmcContractUpdateRequest request, CancellationToken cancellationToken)
    {
        await _amcContractService.Update(id, request, cancellationToken);
        return Ok(new { message = "AMC contract updated successfully." });
    }

    /// <summary>
    /// [AMC-05] Soft-deletes an AMC contract.
    /// </summary>
    [HttpDelete("{id:guid}")]
    [SwaggerResponse(200, "AMC Contract deleted successfully.")]
    [SwaggerResponse(400, "Invalid Admin password.")]
    [SwaggerResponse(401, "Unauthorized access.")]
    [SwaggerResponse(404, "AMC Contract not found.")]
    public async Task<IActionResult> Delete(Guid id, [FromQuery] string? password, CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(password))
        {
            if (HttpContext.Request.Headers.TryGetValue("X-Admin-Password", out var headerPassword))
            {
                password = headerPassword.ToString();
            }
        }

        var settings = await _unitOfWork.SettingRepository.FirstOrDefaultAsync(x => true);
        if (settings == null || string.IsNullOrEmpty(password) || !CleanArchitecture.Application.Common.Utilities.StringHelper.Verify(password, settings.AdminPassword))
        {
            return BadRequest(new { message = "Invalid Admin password." });
        }

        await _amcContractService.Delete(id, cancellationToken);
        return Ok(new { message = "AMC Contract deleted successfully." });
    }

    /// <summary>
    /// Soft-deletes selected AMC contracts with one admin password check.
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

        var result = await _amcContractService.BulkDelete(request.Ids, cancellationToken);
        return Ok(result);
    }
}
