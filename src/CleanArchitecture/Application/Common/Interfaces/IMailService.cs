using CleanArchitecture.Shared.Models.Setting;

namespace CleanArchitecture.Application.Common.Interfaces;

public interface IMailService
{
    Task SendEmailAsync(string email, string subject, string htmlMessage);
    Task<SmtpTestResult> TestConnectionAsync(SmtpSettingsInput settings, CancellationToken cancellationToken);
}
