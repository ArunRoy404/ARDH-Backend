using CleanArchitecture.Application.Common.Interfaces;
using CleanArchitecture.Shared.Models.Setting;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;

namespace CleanArchitecture.Web.Controller;

[Authorize(Roles = "admin")]
[Route("api/settings/reminders")]
public class ReminderSettingsController(IReminderSettingsService service) : BaseController
{
    [HttpGet]
    [SwaggerOperation(Summary = "Get email reminder settings (saved values or defaults) and the defaults (admin only).")]
    [SwaggerResponse(200, "Email reminder settings.", typeof(ReminderSettingsViewModel))]
    [SwaggerResponse(401, "Unauthorized access.")]
    [SwaggerResponse(403, "Access denied. Admin role required.")]
    public async Task<ActionResult<ReminderSettingsViewModel>> Get(CancellationToken cancellationToken) =>
        Ok(await service.Get(cancellationToken));

    [HttpPut]
    [SwaggerOperation(Summary = "Save email reminder settings for admins and other users (admin only).")]
    [SwaggerResponse(200, "Email reminder settings updated.")]
    [SwaggerResponse(400, "Invalid request.")]
    [SwaggerResponse(401, "Unauthorized access.")]
    [SwaggerResponse(403, "Access denied. Admin role required.")]
    public async Task<IActionResult> Update([FromBody] ReminderSettingsUpdateRequest request, CancellationToken cancellationToken)
    {
        await service.Update(request, cancellationToken);
        return Ok(new { message = "Email reminder settings updated successfully." });
    }
}
