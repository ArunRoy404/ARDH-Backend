using System.Net.Sockets;
using CleanArchitecture.Application.Common.Interfaces;
using CleanArchitecture.Application.Common.Utilities;
using CleanArchitecture.Shared.Models.Setting;
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

namespace CleanArchitecture.Application.Services;

public class MailService(IUnitOfWork unitOfWork, SmtpSecretProtector protector) : IMailService
{
    public const string NotConfigured = "Email is not set up. An admin can set it in Settings → Email (SMTP).";
    public const string UnreadablePassword = "The saved SMTP password can't be read. An admin must enter it again in Settings → Email (SMTP).";

    public async Task SendEmailAsync(string email, string subject, string htmlMessage)
    {
        var saved = await unitOfWork.SettingRepository.FirstOrDefaultAsync(x => true);
        if (saved == null) throw new InvalidOperationException(NotConfigured);
        if (!protector.TryDecrypt(saved.SmtpPasswordEncrypted, out var password))
            throw new InvalidOperationException(UnreadablePassword);
        var settings = new SmtpSettingsInput
        {
            Host = saved.SmtpHost, Port = saved.SmtpPort, UseSsl = saved.SmtpUseSsl,
            Username = saved.SmtpUsername, Password = password, From = saved.SmtpFrom,
            DisplayName = saved.SmtpDisplayName
        };
        EnsureConfigured(settings);
        try
        {
            var fromDisplayName = string.IsNullOrWhiteSpace(settings.DisplayName) ? settings.From : settings.DisplayName;
            var message = new MimeMessage();
            message.From.Add(new MailboxAddress(fromDisplayName, settings.From));
            message.To.Add(MailboxAddress.Parse(email));
            message.Subject = subject;
            message.Body = new TextPart("html") { Text = "<html><body>" + htmlMessage + "</body></html>" };

            using var client = new SmtpClient();
            await client.ConnectAsync(settings.Host, settings.Port, SocketOptions(settings));
            await client.AuthenticateAsync(settings.Username, settings.Password!);
            await client.SendAsync(message);
            await client.DisconnectAsync(true);
        }
        catch (Exception ex)
        {
            // Server responses may echo credentials. Callers log this exception:
            // expose only sanitized messages, never the original/inner exception.
            throw new InvalidOperationException(FailureMessage(ex, settings));
        }
    }

    public async Task<SmtpTestResult> TestConnectionAsync(SmtpSettingsInput settings, CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(15));
        try
        {
            EnsureConfigured(settings);
            using var client = new SmtpClient { Timeout = 15000 };
            await client.ConnectAsync(settings.Host, settings.Port, SocketOptions(settings), timeout.Token);
            await client.AuthenticateAsync(settings.Username, settings.Password!, timeout.Token);
            await client.DisconnectAsync(true, timeout.Token);
            return new SmtpTestResult { Success = true, Message = "Connected and logged in successfully. No email was sent." };
        }
        catch (Exception ex)
        {
            return new SmtpTestResult
            {
                Success = false,
                Message = timeout.IsCancellationRequested || IsTimeout(ex)
                    ? "The mail server did not respond in time."
                    : FailureMessage(ex, settings)
            };
        }
    }

    private static bool IsTimeout(Exception ex) => ex is TimeoutException or OperationCanceledException ||
        ex is SocketException { SocketErrorCode: SocketError.TimedOut } ||
        (ex.InnerException != null && IsTimeout(ex.InnerException));

    private static SecureSocketOptions SocketOptions(SmtpSettingsInput settings) =>
        settings.UseSsl ? SecureSocketOptions.SslOnConnect : SecureSocketOptions.StartTls;

    private static void EnsureConfigured(SmtpSettingsInput settings)
    {
        if (string.IsNullOrWhiteSpace(settings.Host) || string.IsNullOrWhiteSpace(settings.From) ||
            string.IsNullOrWhiteSpace(settings.Username) || string.IsNullOrWhiteSpace(settings.Password))
            throw new InvalidOperationException(NotConfigured);
    }

    private static string FailureMessage(Exception ex, SmtpSettingsInput settings) => ex switch
    {
        OperationCanceledException or TimeoutException => "The mail server did not respond in time.",
        SslHandshakeException or System.Security.Authentication.AuthenticationException =>
            "The secure connection failed. Check the SSL setting for this port (465 = SSL on, 587 = SSL off/STARTTLS).",
        MailKit.Security.AuthenticationException => "Login failed. Check the username and password.",
        SocketException => $"Could not connect to {settings.Host}:{settings.Port}. Check the host and port.",
        NotSupportedException => "The secure connection failed. Check the SSL setting for this port (465 = SSL on, 587 = SSL off/STARTTLS).",
        InvalidOperationException when ex.Message == NotConfigured => NotConfigured,
        // Fixed short messages avoid disclosing arbitrary server responses.
        IOException => "Connection test failed: the mail server closed the connection unexpectedly.",
        SmtpCommandException => "Connection test failed: the mail server rejected the request.",
        _ => "Connection test failed: an unexpected mail server error occurred. Check the SMTP settings."
    };
}
