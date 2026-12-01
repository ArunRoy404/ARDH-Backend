using CleanArchitecture.Shared.Models.Setting;
using FluentValidation;

namespace CleanArchitecture.Web.Validations;

public class SmtpSettingsInputValidation : AbstractValidator<SmtpSettingsInput>
{
    public SmtpSettingsInputValidation()
    {
        RuleFor(x => x.Host).NotEmpty().WithMessage("Host is required.")
            .MaximumLength(255).WithMessage("Host must not exceed 255 characters.");
        RuleFor(x => x.Port).InclusiveBetween(1, 65535).WithMessage("Port must be between 1 and 65535.");
        RuleFor(x => x.Username).NotEmpty().WithMessage("Username is required.")
            .MaximumLength(255).WithMessage("Username must not exceed 255 characters.");
        RuleFor(x => x.From).NotEmpty().WithMessage("From email is required.")
            .EmailAddress().WithMessage("A valid From email address is required.")
            .MaximumLength(255).WithMessage("From email must not exceed 255 characters.");
        RuleFor(x => x.DisplayName).MaximumLength(255).WithMessage("Display name must not exceed 255 characters.");
        // Base64 overhead + nonce/tag must fit the nvarchar(1000) encrypted column.
        RuleFor(x => x.Password).Must(x => x == null || System.Text.Encoding.UTF8.GetByteCount(x) <= 719)
            .WithMessage("SMTP password must not exceed 719 UTF-8 bytes.");
    }
}

public class SmtpSettingsUpdateRequestValidation : AbstractValidator<SmtpSettingsUpdateRequest>
{
    public SmtpSettingsUpdateRequestValidation()
    {
        Include(new SmtpSettingsInputValidation());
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
