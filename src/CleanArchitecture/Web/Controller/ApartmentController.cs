using System;
using System.Threading;
using System.Threading.Tasks;
using CleanArchitecture.Application;
using CleanArchitecture.Application.Common.Interfaces;
using CleanArchitecture.Application.Common.Utilities;
using System.Collections.Generic;
using CleanArchitecture.Shared.Models;
using CleanArchitecture.Shared.Models.Apartment;
using CleanArchitecture.Shared.Models.ApartmentChargeHistory;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;

namespace CleanArchitecture.Web.Controller;

[Authorize]
[Route("api/apartments")]
public class ApartmentController(IApartmentService apartmentService, IUnitOfWork unitOfWork) : BaseController
{
    private readonly IApartmentService _apartmentService = apartmentService;
    private readonly IUnitOfWork _unitOfWork = unitOfWork;

    /// <summary>
    /// [AP-01] List all apartments with pagination, search, and filters.
    /// </summary>
    /// <remarks>
    /// sortBy allowed: flatNumber, nestawayId, apartmentType, floor, currentTenantName, expectedRent, status. sortDir: asc (default) or desc.
    /// </remarks>
    [HttpGet]
    [SwaggerResponse(200, "List of apartments retrieved successfully.", typeof(PaginatedList<ApartmentViewModel>))]
    [SwaggerResponse(401, "Unauthorized access.")]
    public async Task<ActionResult<PaginatedList<ApartmentViewModel>>> Get(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] string? search = null,
        [FromQuery] Guid? buildingId = null,
        [FromQuery] Guid? ownerId = null,
        [FromQuery] string? apartmentType = null,
        [FromQuery] string? status = null, // Filter by occupancy: "Occupied" or "Vacant"
        CancellationToken cancellationToken = default,
        [FromQuery] string? sortBy = null, [FromQuery] string? sortDir = null)
    {
        var apartments = await _apartmentService.GetPaginated(page, pageSize, search, buildingId, ownerId, apartmentType, status, cancellationToken, sortBy: sortBy, sortDir: sortDir);
        return Ok(apartments);
    }

    /// <summary>
    /// [AP-06] Exports apartments to XLSX with the same filters as the list endpoint.
    /// </summary>
    /// <remarks>
    /// sortBy allowed: flatNumber, nestawayId, apartmentType, floor, currentTenantName, expectedRent, status. sortDir: asc (default) or desc.
    /// </remarks>
    [HttpGet("download-xlsx")]
    [SwaggerResponse(200, "XLSX file containing filtered apartments.")]
    [SwaggerResponse(401, "Unauthorized access.")]
    public async Task<IActionResult> DownloadXlsx(
        [FromQuery] string? search = null,
        [FromQuery] Guid? buildingId = null,
        [FromQuery] Guid? ownerId = null,
        [FromQuery] string? apartmentType = null,
        [FromQuery] string? status = null,
        CancellationToken cancellationToken = default,
        [FromQuery] string? sortBy = null, [FromQuery] string? sortDir = null)
    {
        var bytes = await _apartmentService.ExportToXlsx(search, buildingId, ownerId, apartmentType, status, cancellationToken, sortBy: sortBy, sortDir: sortDir);
        return File(bytes, CleanArchitecture.Application.Common.Utilities.XlsxHelper.ContentType, "apartments.xlsx");
    }

    /// <summary>
    /// [AP-02] Retrieves single apartment details by ID.
    /// </summary>
    [HttpGet("{id}")]
    [SwaggerResponse(200, "Apartment details retrieved successfully.", typeof(ApartmentViewModel))]
    [SwaggerResponse(401, "Unauthorized access.")]
    [SwaggerResponse(404, "Apartment not found.")]
    public async Task<ActionResult<ApartmentViewModel>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var apartment = await _apartmentService.GetById(id, cancellationToken);
        return Ok(apartment);
    }

    /// <summary>
    /// [AP-07] Retrieves the rent/maintenance/water charge history timeline for an apartment.
    /// </summary>
    [HttpGet("{id}/charge-history")]
    [SwaggerResponse(200, "Apartment charge history retrieved successfully.", typeof(List<ApartmentChargeHistoryViewModel>))]
    [SwaggerResponse(401, "Unauthorized access.")]
    [SwaggerResponse(404, "Apartment not found.")]
    public async Task<ActionResult<List<ApartmentChargeHistoryViewModel>>> GetChargeHistory(Guid id, CancellationToken cancellationToken)
    {
        var history = await _apartmentService.GetChargeHistory(id, cancellationToken);
        return Ok(history);
    }

    /// <summary>Adds a dated charge range, closing an earlier open range when applicable.</summary>
    [HttpPost("{id}/charge-history")]
    [SwaggerResponse(200, "Charge range added.")]
    [SwaggerResponse(400, "Invalid range or overlapping dates.")]
    [SwaggerResponse(401, "Unauthorized access.")]
    [SwaggerResponse(404, "Apartment not found.")]
    public async Task<IActionResult> AddChargeRange(Guid id, [FromBody] ApartmentChargeRangeCreateRequest request, CancellationToken cancellationToken)
    {
        await _apartmentService.AddChargeRange(id, request, cancellationToken);
        return Ok(new { message = "Charge range added successfully." });
    }

    /// <summary>Updates a charge range belonging to this apartment.</summary>
    [HttpPut("{id}/charge-history/{rangeId}")]
    [SwaggerResponse(200, "Charge range updated.")]
    [SwaggerResponse(400, "Invalid range or overlapping dates.")]
    [SwaggerResponse(401, "Unauthorized access.")]
    [SwaggerResponse(404, "Apartment or range not found.")]
    public async Task<IActionResult> UpdateChargeRange(Guid id, Guid rangeId, [FromBody] ApartmentChargeRangeUpdateRequest request, CancellationToken cancellationToken)
    {
        await _apartmentService.UpdateChargeRange(id, rangeId, request, cancellationToken);
        return Ok(new { message = "Charge range updated successfully." });
    }

    /// <summary>Permanently deletes a charge range; requires the admin password header.</summary>
    [HttpDelete("{id}/charge-history/{rangeId}")]
    [SwaggerResponse(200, "Charge range deleted.")]
    [SwaggerResponse(400, "Invalid Admin password.")]
    [SwaggerResponse(401, "Unauthorized access.")]
    [SwaggerResponse(404, "Apartment or range not found.")]
    public async Task<IActionResult> DeleteChargeRange(Guid id, Guid rangeId, [FromHeader(Name = "X-Admin-Password")] string? adminPassword, CancellationToken cancellationToken)
    {
        if (!await AdminPasswordHelper.IsValidAsync(_unitOfWork, adminPassword))
            return BadRequest(new { message = "Invalid Admin password." });
        await _apartmentService.DeleteChargeRange(id, rangeId, cancellationToken);
        return Ok(new { message = "Charge range deleted successfully." });
    }

    /// <summary>
    /// [AP-03] Creates a new apartment.
    /// </summary>
    [HttpPost]
    [SwaggerResponse(200, "Apartment created successfully.")]
    [SwaggerResponse(400, "Invalid request, the specified building/owner does not exist, or the flat number already exists in this building.")]
    [SwaggerResponse(401, "Unauthorized access.")]
    public async Task<IActionResult> Create([FromBody] ApartmentCreateRequest request, CancellationToken cancellationToken)
    {
        await _apartmentService.Create(request, cancellationToken);
        return Ok(new { message = "Apartment created successfully." });
    }

    /// <summary>
    /// [AP-04] Updates details of an existing apartment.
    /// </summary>
    /// <remarks>
    /// This update replaces leaseStartDate. Omitting it or sending null clears the ARDH lease start.
    /// Deploy with the J2 frontend form, which always sends this field.
    /// </remarks>
    [HttpPut("{id}")]
    [SwaggerResponse(200, "Apartment updated successfully.")]
    [SwaggerResponse(400, "Invalid request, the specified building/owner does not exist, or the flat number already exists in this building.")]
    [SwaggerResponse(401, "Unauthorized access.")]
    [SwaggerResponse(404, "Apartment not found.")]
    public async Task<IActionResult> Update(Guid id, [FromBody] ApartmentUpdateRequest request, CancellationToken cancellationToken)
    {
        await _apartmentService.Update(id, request, cancellationToken);
        return Ok(new { message = "Apartment updated successfully." });
    }

    /// <summary>
    /// [AP-05] Soft-deletes an apartment by ID.
    /// </summary>
    [HttpDelete("{id}")]
    [SwaggerResponse(200, "Apartment deleted successfully.")]
    [SwaggerResponse(400, "Invalid Admin password.")]
    [SwaggerResponse(401, "Unauthorized access.")]
    [SwaggerResponse(404, "Apartment not found.")]
    public async Task<IActionResult> Delete(Guid id, [FromHeader(Name = "X-Admin-Password")] string? adminPassword, CancellationToken cancellationToken)
    {
        if (!await AdminPasswordHelper.IsValidAsync(_unitOfWork, adminPassword))
        {
            return BadRequest(new { message = "Invalid Admin password." });
        }

        await _apartmentService.Delete(id, cancellationToken);
        return Ok(new { message = "Apartment deleted successfully." });
    }
}
