using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CleanArchitecture.Application;
using CleanArchitecture.Application.Common.Interfaces;
using CleanArchitecture.Application.Common.Utilities;
using CleanArchitecture.Shared.Models;
using CleanArchitecture.Shared.Models.BulkDelete;
using CleanArchitecture.Shared.Models.Equipment;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;

namespace CleanArchitecture.Web.Controller;

[Authorize]
[Route("api/equipment")]
public class EquipmentController(IEquipmentService equipmentService, IUnitOfWork unitOfWork) : BaseController
{
    private readonly IEquipmentService _equipmentService = equipmentService;
    private readonly IUnitOfWork _unitOfWork = unitOfWork;

    /// <summary>
    /// [E-01] Retrieves a paginated list of equipment with optional search and filters.
    /// </summary>
    /// <remarks>Optional sortBy: name, type, building, brand, status. sortDir: asc or desc (default asc). Omit sortBy to preserve existing order. Invalid input returns 400.</remarks>
    [HttpGet]
    [SwaggerResponse(200, "List of equipment retrieved successfully.", typeof(PaginatedList<EquipmentViewModel>))]
    [SwaggerResponse(401, "Unauthorized access.")]
    public async Task<ActionResult<PaginatedList<EquipmentViewModel>>> Get(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] string? search = null,
        [FromQuery] Guid? buildingId = null,
        [FromQuery] string? type = null,
        [FromQuery] string? status = null,
        CancellationToken cancellationToken = default,
        [FromQuery] string? sortBy = null,
        [FromQuery] string? sortDir = null)
    {
        var equipment = await _equipmentService.GetPaginated(page, pageSize, search, buildingId, type, status, cancellationToken, sortBy, sortDir);
        return Ok(equipment);
    }

    /// <summary>
    /// [E-07] Exports equipment to XLSX with the same filters as the list endpoint.
    /// </summary>
    /// <remarks>Optional sortBy: name, type, building, brand, status. sortDir: asc or desc (default asc). Omit sortBy to preserve existing order. Invalid input returns 400.</remarks>
    [HttpGet("download-xlsx")]
    [SwaggerResponse(200, "XLSX file containing filtered equipment.")]
    [SwaggerResponse(401, "Unauthorized access.")]
    public async Task<IActionResult> DownloadXlsx(
        [FromQuery] string? search = null,
        [FromQuery] Guid? buildingId = null,
        [FromQuery] string? type = null,
        [FromQuery] string? status = null,
        CancellationToken cancellationToken = default,
        [FromQuery] string? sortBy = null,
        [FromQuery] string? sortDir = null)
    {
        var bytes = await _equipmentService.ExportToXlsx(search, buildingId, type, status, cancellationToken, sortBy, sortDir);
        return File(bytes, CleanArchitecture.Application.Common.Utilities.XlsxHelper.ContentType, "equipment.xlsx");
    }

    /// <summary>
    /// [E-02] Retrieves single equipment details by ID.
    /// </summary>
    [HttpGet("{id:guid}")]
    [SwaggerResponse(200, "Equipment details retrieved successfully.", typeof(EquipmentViewModel))]
    [SwaggerResponse(401, "Unauthorized access.")]
    [SwaggerResponse(404, "Equipment not found.")]
    public async Task<ActionResult<EquipmentViewModel>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var equipment = await _equipmentService.GetById(id, cancellationToken);
        return Ok(equipment);
    }

    /// <summary>
    /// [E-03] Creates a new equipment.
    /// </summary>
    [HttpPost]
    [SwaggerResponse(200, "Equipment created successfully.")]
    [SwaggerResponse(400, "Invalid request payload.")]
    [SwaggerResponse(401, "Unauthorized access.")]
    public async Task<IActionResult> Create([FromBody] EquipmentCreateRequest request, CancellationToken cancellationToken)
    {
        await _equipmentService.Create(request, cancellationToken);
        return Ok(new { message = "Equipment created successfully." });
    }

    /// <summary>
    /// [E-04] Updates details of an existing equipment.
    /// </summary>
    [HttpPut("{id:guid}")]
    [SwaggerResponse(200, "Equipment updated successfully.")]
    [SwaggerResponse(400, "Invalid request payload.")]
    [SwaggerResponse(401, "Unauthorized access.")]
    [SwaggerResponse(404, "Equipment not found.")]
    public async Task<IActionResult> Update(Guid id, [FromBody] EquipmentUpdateRequest request, CancellationToken cancellationToken)
    {
        await _equipmentService.Update(id, request, cancellationToken);
        return Ok(new { message = "Equipment updated successfully." });
    }

    /// <summary>
    /// [E-05] Soft-deletes an equipment.
    /// </summary>
    [HttpDelete("{id:guid}")]
    [SwaggerResponse(200, "Equipment deleted successfully.")]
    [SwaggerResponse(400, "Invalid Admin password.")]
    [SwaggerResponse(401, "Unauthorized access.")]
    [SwaggerResponse(404, "Equipment not found.")]
    public async Task<IActionResult> Delete(Guid id, [FromHeader(Name = "X-Admin-Password")] string? adminPassword, CancellationToken cancellationToken)
    {
        if (!await AdminPasswordHelper.IsValidAsync(_unitOfWork, adminPassword))
        {
            return BadRequest(new { message = "Invalid Admin password." });
        }

        await _equipmentService.Delete(id, cancellationToken);
        return Ok(new { message = "Equipment deleted successfully." });
    }

    /// <summary>
    /// Soft-deletes selected equipment items with one admin password check.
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

        var result = await _equipmentService.BulkDelete(request.Ids, cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// [E-06] Updates equipment status only.
    /// </summary>
    [HttpPatch("{id:guid}/status")]
    [SwaggerResponse(200, "Equipment status updated successfully.")]
    [SwaggerResponse(400, "Invalid status value.")]
    [SwaggerResponse(401, "Unauthorized access.")]
    [SwaggerResponse(404, "Equipment not found.")]
    public async Task<IActionResult> UpdateStatus(Guid id, [FromBody] EquipmentStatusUpdateRequest request, CancellationToken cancellationToken)
    {
        await _equipmentService.UpdateStatus(id, request, cancellationToken);
        return Ok(new { message = "Equipment status updated successfully." });
    }
}
