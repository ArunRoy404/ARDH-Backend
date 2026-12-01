using CleanArchitecture.Application.Common.Exceptions;
using CleanArchitecture.Application.Common.Interfaces;
using CleanArchitecture.Application.Common.Utilities;
using CleanArchitecture.Domain.Entities;
using CleanArchitecture.Shared.Models.Setting;

namespace CleanArchitecture.Application.Services;

public class SmtpSettingsService(IUnitOfWork unitOfWork, ICurrentUser currentUser,
    INotificationService notificationService, SmtpSecretProtector protector, IMailService mailService) : ISmtpSettingsService
{
    private async Task<Setting> GetSetting() =>
        await unitOfWork.SettingRepository.FirstOrDefaultAsync(x => true)
        ?? throw SettingException.NotFoundException("Application settings not found.");

    public async Task<SmtpSettingsViewModel> Get(CancellationToken cancellationToken)
    {
        var setting = await GetSetting();
        var updatedBy = setting.UpdatedBy.HasValue
            ? await unitOfWork.UserRepository.FirstOrDefaultAsync(x => x.Id == setting.UpdatedBy.Value) : null;
        var hasPassword = !string.IsNullOrEmpty(setting.SmtpPasswordEncrypted);
        return new SmtpSettingsViewModel
        {
            Host = setting.SmtpHost, Port = setting.SmtpPort, UseSsl = setting.SmtpUseSsl,
            Username = setting.SmtpUsername, From = setting.SmtpFrom, DisplayName = setting.SmtpDisplayName,
            HasPassword = hasPassword, Password = hasPassword ? "••••••••" : "",
            UpdatedAt = setting.UpdatedAt, UpdatedBy = updatedBy?.Name
        };
    }

    public async Task Update(SmtpSettingsUpdateRequest request, CancellationToken cancellationToken)
    {
        var setting = await GetSetting();
        VerifyAdminPassword(request.AdminPassword, setting);
        // Empty values are allowed (fields can be filled one at a time); columns are NOT NULL.
        setting.SmtpHost = request.Host ?? string.Empty;
        setting.SmtpPort = request.Port;
        setting.SmtpUseSsl = request.UseSsl;
        setting.SmtpUsername = request.Username ?? string.Empty;
        setting.SmtpFrom = request.From ?? string.Empty;
        setting.SmtpDisplayName = request.DisplayName ?? string.Empty;
        if (request.Password != null) setting.SmtpPasswordEncrypted = protector.Encrypt(request.Password);
        var userId = currentUser.GetCurrentUserId();
        if (userId != Guid.Empty) setting.UpdatedBy = userId;
        setting.UpdatedAt = DateTime.UtcNow;
        unitOfWork.SettingRepository.Update(setting);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await notificationService.CreateNotificationInternal("admin", "Email Settings Updated",
            "Email (SMTP) settings were updated.", cancellationToken);
    }

    public async Task<string> Reveal(SmtpPasswordRevealRequest request, CancellationToken cancellationToken)
    {
        var setting = await GetSetting();
        VerifyAdminPassword(request.AdminPassword, setting);
        if (string.IsNullOrEmpty(setting.SmtpPasswordEncrypted))
            throw SettingException.BadRequestException("No SMTP password has been saved.");
        if (!protector.TryDecrypt(setting.SmtpPasswordEncrypted, out var password))
            throw SettingException.BadRequestException(MailService.UnreadablePassword);
        var userId = currentUser.GetCurrentUserId();
        var user = await unitOfWork.UserRepository.FirstOrDefaultAsync(x => x.Id == userId);
        await notificationService.CreateNotificationInternal("admin", "SMTP Password Viewed",
            $"The saved SMTP password was viewed by {user?.Name ?? "Unknown admin"}.", cancellationToken);
        return password;
    }

    public async Task<SmtpTestResult> Test(SmtpSettingsInput request, CancellationToken cancellationToken)
    {
        if (request.Password == null)
        {
            var setting = await GetSetting();
            if (!protector.TryDecrypt(setting.SmtpPasswordEncrypted, out var password))
                return new SmtpTestResult { Message = MailService.UnreadablePassword };
            request.Password = password;
        }
        return await mailService.TestConnectionAsync(request, cancellationToken);
    }

    public async Task<SmtpTestResult> SendTestEmail(CancellationToken cancellationToken)
    {
        var userId = currentUser.GetCurrentUserId();
        var user = await unitOfWork.UserRepository.FirstOrDefaultAsync(x => x.Id == userId);
        if (user == null || string.IsNullOrWhiteSpace(user.Email))
            return new SmtpTestResult { Message = "Your account does not have an email address for the test email." };
        try
        {
            await mailService.SendEmailAsync(user.Email, "Ardh SMTP test email",
                "This is a test email from Ardh Property Management. Your saved SMTP settings are working.");
            return new SmtpTestResult { Success = true, Message = $"Test email sent to {user.Email}." };
        }
        catch (InvalidOperationException ex)
        {
            // MailService exposes sanitized messages only, with no inner exception.
            return new SmtpTestResult { Message = ex.Message };
        }
        catch
        {
            return new SmtpTestResult { Message = "The test email could not be sent. Check the SMTP settings." };
        }
    }

    private static void VerifyAdminPassword(string password, Setting setting)
    {
        var valid = false;
        try { valid = StringHelper.Verify(password, setting.AdminPassword); }
        catch { /* An invalid BCrypt hash is treated as an incorrect password. */ }
        if (!valid) throw SettingException.BadRequestException("Invalid Admin password.");
    }
}
