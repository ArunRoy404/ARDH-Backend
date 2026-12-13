using System;
using System.Threading;
using System.Threading.Tasks;
using CleanArchitecture.Application;
using CleanArchitecture.Application.Common.Interfaces;
using CleanArchitecture.Application.Common.Utilities;
using CleanArchitecture.Shared.Domain.Enums;
using CleanArchitecture.Shared.Models;
using CleanArchitecture.Shared.Models.Owner;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;

namespace CleanArchitecture.Web.Controller;

[Authorize]
[Route("api/owners")]
public class OwnerController(IOwnerService ownerService, IUnitOfWork unitOfWork) : BaseController
{
    private readonly IOwnerService _ownerService = ownerService;
    private readonly IUnitOfWork _unitOfWork = unitOfWork;

    /// <summary>
    /// [O-01] Retrieves a paginated, filtered list of all owners.
    /// </summary>
    /// <remarks>Optional sortBy: fullName, phone, email, city, status. sortDir: asc or desc (default asc). Omit sortBy to preserve existing order. Invalid input returns 400.</remarks>
    [HttpGet]
    [SwaggerResponse(200, "List of owners retrieved successfully.", typeof(PaginatedList<OwnerViewModel>))]
    [SwaggerResponse(401, "Unauthorized access.")]
    public async Task<ActionResult<PaginatedList<OwnerViewModel>>> Get(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] string? search = null,
        [FromQuery] OwnerStatus? status = null,
        CancellationToken cancellationToken = default,
        [FromQuery] string? sortBy = null,
        [FromQuery] string? sortDir = null)
    {
        var owners = await _ownerService.GetPaginated(page, pageSize, search, status, cancellationToken, sortBy, sortDir);
        return Ok(owners);
    }

    /// <summary>
    /// [O-06] Exports owners to XLSX with the same filters as the list endpoint.
    /// </summary>
    /// <remarks>Optional sortBy: fullName, phone, email, city, status. sortDir: asc or desc (default asc). Omit sortBy to preserve existing order. Invalid input returns 400.</remarks>
    [HttpGet("download-xlsx")]
    [SwaggerResponse(200, "XLSX file containing filtered owners.")]
    [SwaggerResponse(401, "Unauthorized access.")]
    public async Task<IActionResult> DownloadXlsx(
        [FromQuery] string? search = null,
        [FromQuery] OwnerStatus? status = null,
        CancellationToken cancellationToken = default,
        [FromQuery] string? sortBy = null,
        [FromQuery] string? sortDir = null)
    {
        var bytes = await _ownerService.ExportToXlsx(search, status, cancellationToken, sortBy, sortDir);
        return File(bytes, CleanArchitecture.Application.Common.Utilities.XlsxHelper.ContentType, "owners.xlsx");
    }

    /// <summary>
    /// [O-02] Retrieves owner details by ID.
    /// </summary>
    [HttpGet("{id}")]
    [SwaggerResponse(200, "Owner details retrieved successfully.", typeof(OwnerViewModel))]
    [SwaggerResponse(401, "Unauthorized access.")]
    [SwaggerResponse(404, "Owner not found.")]
    public async Task<ActionResult<OwnerViewModel>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var owner = await _ownerService.GetById(id, cancellationToken);
        return Ok(owner);
    }

    /// <summary>
    /// [O-03] Creates a new owner.
    /// </summary>
    [HttpPost]
    [SwaggerResponse(200, "Owner created successfully.")]
    [SwaggerResponse(400, "Invalid request or name/email/phone/ID number/account number already exists.")]
    [SwaggerResponse(401, "Unauthorized access.")]
    public async Task<IActionResult> Create([FromBody] OwnerCreateRequest request, CancellationToken cancellationToken)
    {
        await _ownerService.Create(request, cancellationToken);
        return Ok(new { message = "Owner created successfully." });
    }

    /// <summary>
    /// [O-04] Updates the details of an existing owner.
    /// </summary>
    [HttpPut("{id}")]
    [SwaggerResponse(200, "Owner updated successfully.")]
    [SwaggerResponse(400, "Invalid request or name/email/phone/ID number/account number already exists.")]
    [SwaggerResponse(401, "Unauthorized access.")]
    [SwaggerResponse(404, "Owner not found.")]
    public async Task<IActionResult> Update(Guid id, [FromBody] OwnerUpdateRequest request, CancellationToken cancellationToken)
    {
        await _ownerService.Update(id, request, cancellationToken);
        return Ok(new { message = "Owner updated successfully." });
    }

    /// <summary>
    /// [O-05] Soft-deletes an owner by ID.
    /// </summary>
    [HttpDelete("{id}")]
    [SwaggerResponse(200, "Owner deleted successfully.")]
    [SwaggerResponse(400, "Invalid Admin password.")]
    [SwaggerResponse(401, "Unauthorized access.")]
    [SwaggerResponse(404, "Owner not found.")]
    public async Task<IActionResult> Delete(Guid id, [FromHeader(Name = "X-Admin-Password")] string? adminPassword, CancellationToken cancellationToken)
    {
        if (!await AdminPasswordHelper.IsValidAsync(_unitOfWork, adminPassword))
        {
            return BadRequest(new { message = "Invalid Admin password." });
        }

        await _ownerService.Delete(id, cancellationToken);
        return Ok(new { message = "Owner deleted successfully." });
    }
}
