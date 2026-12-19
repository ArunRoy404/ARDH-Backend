using CleanArchitecture.Domain.Constants;
using CleanArchitecture.Shared.Models.Setting;
using FluentValidation;

namespace CleanArchitecture.Web.Validations;

public class ReminderSettingsUpdateRequestValidation : AbstractValidator<ReminderSettingsUpdateRequest>
{
    public ReminderSettingsUpdateRequestValidation()
    {
        RuleFor(x => x.SendTime)
            .Matches(@"^([01]\d|2[0-3]):[0-5]\d$")
            .WithMessage("Send time must be in HH:mm format (00:00 to 23:59).");

        RuleFor(x => x.Admins).NotNull().WithMessage("Admin reminder settings are required.")
            .SetValidator(new ReminderAudienceSettingsValidation("Admins"));
        RuleFor(x => x.Others).NotNull().WithMessage("Other users' reminder settings are required.")
            .SetValidator(new ReminderAudienceSettingsValidation("Other users"));
    }
}

// Child validators take a label, so they are internal: the assembly scan only registers public validators.
internal class ReminderAudienceSettingsValidation : AbstractValidator<ReminderAudienceSettingsModel>
{
    public ReminderAudienceSettingsValidation(string audienceLabel)
    {
        RuleFor(x => x.Maintenance).NotNull().WithMessage($"{audienceLabel}: maintenance settings are required.")
            .SetValidator(new ReminderRuleValidation($"{audienceLabel} - Maintenance", requiresStartDays: false));
        RuleFor(x => x.Amc).NotNull().WithMessage($"{audienceLabel}: AMC settings are required.")
            .SetValidator(new ReminderRuleValidation($"{audienceLabel} - AMC", requiresStartDays: true));
        RuleFor(x => x.Lease).NotNull().WithMessage($"{audienceLabel}: lease settings are required.")
            .SetValidator(new ReminderRuleValidation($"{audienceLabel} - Lease", requiresStartDays: true));
    }
}

internal class ReminderRuleValidation : AbstractValidator<ReminderRuleModel>
{
    public ReminderRuleValidation(string label, bool requiresStartDays)
    {
        RuleFor(x => x.RepeatEveryDays)
            .InclusiveBetween(ReminderDefaults.MinDays, ReminderDefaults.MaxDays)
            .WithMessage($"{label}: repeat every must be between {ReminderDefaults.MinDays} and {ReminderDefaults.MaxDays} days.");

        if (requiresStartDays)
        {
            RuleFor(x => x.StartDaysBefore)
                .NotNull().WithMessage($"{label}: start (days before) is required.")
                .InclusiveBetween(ReminderDefaults.MinDays, ReminderDefaults.MaxDays)
                .WithMessage($"{label}: start must be between {ReminderDefaults.MinDays} and {ReminderDefaults.MaxDays} days before.");
        }
    }
}
