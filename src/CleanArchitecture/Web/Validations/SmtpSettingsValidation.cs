using CleanArchitecture.Shared.Models.Setting;
using FluentValidation;

namespace CleanArchitecture.Web.Validations;

// Format rules only: empty values are allowed so an admin can fill in an empty
// configuration one field at a time. Sending email still requires every field
// (MailService refuses until host, username, password and From are set).
public class SmtpSettingsFormatValidation : AbstractValidator<SmtpSettingsInput>
{
    public SmtpSettingsFormatValidation()
    {
        RuleFor(x => x.Host).MaximumLength(255).WithMessage("Host must not exceed 255 characters.");
        RuleFor(x => x.Port).InclusiveBetween(1, 65535).WithMessage("Port must be between 1 and 65535.");
        RuleFor(x => x.Username).MaximumLength(255).WithMessage("Username must not exceed 255 characters.");
        RuleFor(x => x.From)
            .EmailAddress().When(x => !string.IsNullOrWhiteSpace(x.From))
            .WithMessage("A valid From email address is required.")
            .MaximumLength(255).WithMessage("From email must not exceed 255 characters.");
        RuleFor(x => x.DisplayName).MaximumLength(255).WithMessage("Display name must not exceed 255 characters.");
        // Base64 overhead + nonce/tag must fit the nvarchar(1000) encrypted column.
        RuleFor(x => x.Password).Must(x => x == null || System.Text.Encoding.UTF8.GetByteCount(x) <= 719)
            .WithMessage("SMTP password must not exceed 719 UTF-8 bytes.");
    }
}

// Connection test: everything needed to log in must be present.
public class SmtpSettingsInputValidation : AbstractValidator<SmtpSettingsInput>
{
    public SmtpSettingsInputValidation()
    {
        Include(new SmtpSettingsFormatValidation());
        RuleFor(x => x.Host).NotEmpty().WithMessage("Host is required.");
        RuleFor(x => x.Username).NotEmpty().WithMessage("Username is required.");
        RuleFor(x => x.From).NotEmpty().WithMessage("From email is required.");
    }
}

public class SmtpSettingsUpdateRequestValidation : AbstractValidator<SmtpSettingsUpdateRequest>
{
    public SmtpSettingsUpdateRequestValidation()
    {
        Include(new SmtpSettingsFormatValidation());
        RuleFor(x => x.AdminPassword).NotEmpty().WithMessage("Admin password is required.");
    }
}

public class SmtpPasswordRevealRequestValidation : AbstractValidator<SmtpPasswordRevealRequest>
{
    public SmtpPasswordRevealRequestValidation()
    {
        RuleFor(x => x.AdminPassword).NotEmpty().WithMessage("Admin password is required.");
    }
}
