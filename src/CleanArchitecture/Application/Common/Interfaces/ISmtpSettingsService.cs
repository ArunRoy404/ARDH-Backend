using CleanArchitecture.Shared.Models.Setting;

namespace CleanArchitecture.Application.Common.Interfaces;

public interface ISmtpSettingsService
{
    Task<SmtpSettingsViewModel> Get(CancellationToken cancellationToken);
    Task Update(SmtpSettingsUpdateRequest request, CancellationToken cancellationToken);
    Task<string> Reveal(SmtpPasswordRevealRequest request, CancellationToken cancellationToken);
    Task<SmtpTestResult> Test(SmtpSettingsInput request, CancellationToken cancellationToken);
    Task<SmtpTestResult> SendTestEmail(CancellationToken cancellationToken);
}
