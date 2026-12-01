using CleanArchitecture.Application.Common.Interfaces;
using CleanArchitecture.Shared.Models.Setting;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;
using System.Text.Json;

namespace CleanArchitecture.Web.Controller;

[Authorize(Roles = "admin")]
[Route("api/settings/smtp")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class SmtpSettingsController(ISmtpSettingsService service) : BaseController
{
    // The existing ObjectResult wrapper moves message/success into an envelope.
    // These endpoints have their own specified response shape. Avoid that wrapper
    // and the global string-trimming converter (reveals must preserve every byte).
    private static JsonResult SmtpJson(object value) => new(value, new JsonSerializerOptions(JsonSerializerDefaults.Web));

    [HttpGet]
    [SwaggerOperation(Summary = "Get SMTP settings with a masked password (admin only).")]
    [SwaggerResponse(200, "Masked SMTP settings.", typeof(SmtpSettingsViewModel))]
    public async Task<IActionResult> Get(CancellationToken cancellationToken) =>
        SmtpJson(await service.Get(cancellationToken));

    [HttpPut]
    [SwaggerOperation(Summary = "Save SMTP settings after verifying the admin password.")]
    public async Task<IActionResult> Update([FromBody] SmtpSettingsUpdateRequest request, CancellationToken cancellationToken)
    {
        await service.Update(request, cancellationToken);
        return SmtpJson(new { message = "Email (SMTP) settings updated successfully." });
    }

    [HttpPost("reveal")]
    [SwaggerOperation(Summary = "Reveal the saved SMTP password after verifying the admin password.")]
    public async Task<IActionResult> Reveal([FromBody] SmtpPasswordRevealRequest request, CancellationToken cancellationToken) =>
        SmtpJson(new { password = await service.Reveal(request, cancellationToken) });

    [HttpPost("test")]
    [SwaggerOperation(Summary = "Test SMTP connection and login without saving settings or sending email.")]
    [SwaggerResponse(200, "Connection test result; no email sent.", typeof(SmtpTestResult))]
    public async Task<IActionResult> Test([FromBody] SmtpSettingsInput request, CancellationToken cancellationToken) =>
        SmtpJson(await service.Test(request, cancellationToken));

    [HttpPost("test-email")]
    [SwaggerOperation(Summary = "Send a test email to the logged-in admin using saved SMTP settings.")]
    [SwaggerResponse(200, "Test email result.", typeof(SmtpTestResult))]
    public async Task<IActionResult> SendTestEmail(CancellationToken cancellationToken) =>
        SmtpJson(await service.SendTestEmail(cancellationToken));
}
