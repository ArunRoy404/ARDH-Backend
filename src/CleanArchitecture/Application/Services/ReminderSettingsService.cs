using System.Globalization;
using CleanArchitecture.Application.Common.Exceptions;
using CleanArchitecture.Application.Common.Interfaces;
using CleanArchitecture.Domain.Constants;
using CleanArchitecture.Domain.Entities;
using CleanArchitecture.Shared.Domain.Enums;
using CleanArchitecture.Shared.Models.Setting;

namespace CleanArchitecture.Application.Services;

/// <summary>The settings the reminder job actually uses: saved values, or defaults where nothing is saved.</summary>
public sealed record EffectiveReminderSettings(TimeSpan SendTime, IReadOnlyDictionary<(ReminderAudience, ReminderType), ReminderRuleModel> Rules)
{
    public ReminderRuleModel For(ReminderAudience audience, ReminderType type) => Rules[(audience, type)];
}

public class ReminderSettingsService(IUnitOfWork unitOfWork, ICurrentUser currentUser,
    INotificationService notificationService) : IReminderSettingsService
{
    private const string TimeFormat = "hh\\:mm";

    public static async Task<EffectiveReminderSettings> LoadEffective(IUnitOfWork unitOfWork)
    {
        var setting = await unitOfWork.SettingRepository.FirstOrDefaultAsync(x => true);
        var saved = await unitOfWork.ReminderSettingRepository.GetAllAsync();

        var rules = new Dictionary<(ReminderAudience, ReminderType), ReminderRuleModel>();
        foreach (var audience in Enum.GetValues<ReminderAudience>())
        {
            foreach (var type in Enum.GetValues<ReminderType>())
            {
                var row = saved.FirstOrDefault(x => x.Audience == audience && x.ReminderType == type);
                rules[(audience, type)] = row != null
                    ? new ReminderRuleModel { Enabled = row.Enabled, StartDaysBefore = row.StartDaysBefore, RepeatEveryDays = row.RepeatEveryDays }
                    : DefaultRule(type);
            }
        }

        return new EffectiveReminderSettings(setting?.ReminderSendTime ?? ReminderDefaults.SendTime, rules);
    }

    public async Task<ReminderSettingsViewModel> Get(CancellationToken cancellationToken)
    {
        var effective = await LoadEffective(unitOfWork);
        var latest = (await unitOfWork.ReminderSettingRepository.GetAllAsync())
            .OrderByDescending(x => x.UpdatedAt).FirstOrDefault();
        var updatedBy = latest?.UpdatedBy is Guid userId
            ? await unitOfWork.UserRepository.FirstOrDefaultAsync(x => x.Id == userId) : null;

        return new ReminderSettingsViewModel
        {
            SendTime = effective.SendTime.ToString(TimeFormat, CultureInfo.InvariantCulture),
            Admins = ToAudienceModel(effective, ReminderAudience.Admins),
            Others = ToAudienceModel(effective, ReminderAudience.Others),
            TimeZone = ReminderDefaults.BusinessTimeZoneLabel,
            Defaults = new ReminderSettingsDefaultsModel
            {
                SendTime = ReminderDefaults.SendTime.ToString(TimeFormat, CultureInfo.InvariantCulture),
                Rules = new ReminderAudienceSettingsModel
                {
                    Maintenance = DefaultRule(ReminderType.Maintenance),
                    Amc = DefaultRule(ReminderType.Amc),
                    Lease = DefaultRule(ReminderType.Lease)
                }
            },
            UpdatedAt = latest?.UpdatedAt,
            UpdatedBy = updatedBy?.Name
        };
    }

    public async Task Update(ReminderSettingsUpdateRequest request, CancellationToken cancellationToken)
    {
        var setting = await unitOfWork.SettingRepository.FirstOrDefaultAsync(x => true)
            ?? throw SettingException.NotFoundException("Application settings not found.");
        var sendTime = TimeSpan.ParseExact(request.SendTime, TimeFormat, CultureInfo.InvariantCulture);

        var userId = currentUser.GetCurrentUserId();
        Guid? updatedBy = userId != Guid.Empty ? userId : null;
        var now = DateTime.UtcNow;

        var saved = await unitOfWork.ReminderSettingRepository.GetAllAsync();
        foreach (var (audience, model) in new[] { (ReminderAudience.Admins, request.Admins), (ReminderAudience.Others, request.Others) })
        {
            foreach (var (type, rule) in new[] { (ReminderType.Maintenance, model.Maintenance), (ReminderType.Amc, model.Amc), (ReminderType.Lease, model.Lease) })
            {
                var row = saved.FirstOrDefault(x => x.Audience == audience && x.ReminderType == type);
                var isNew = row == null;
                row ??= new ReminderSetting { Id = Guid.NewGuid(), Audience = audience, ReminderType = type };

                row.Enabled = rule.Enabled;
                // Maintenance has no lead time: it starts when a request becomes Pending.
                row.StartDaysBefore = type == ReminderType.Maintenance ? null : rule.StartDaysBefore;
                row.RepeatEveryDays = rule.RepeatEveryDays;
                row.UpdatedBy = updatedBy;
                row.UpdatedAt = now;

                if (isNew) await unitOfWork.ReminderSettingRepository.AddAsync(row);
                else unitOfWork.ReminderSettingRepository.Update(row);
            }
        }

        setting.ReminderSendTime = sendTime;
        unitOfWork.SettingRepository.Update(setting);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        await notificationService.CreateNotificationInternal("admin", "Email Reminder Settings Updated",
            "Email reminder settings were updated.", cancellationToken);
    }

    private static ReminderAudienceSettingsModel ToAudienceModel(EffectiveReminderSettings effective, ReminderAudience audience) => new()
    {
        Maintenance = effective.For(audience, ReminderType.Maintenance),
        Amc = effective.For(audience, ReminderType.Amc),
        Lease = effective.For(audience, ReminderType.Lease)
    };

    private static ReminderRuleModel DefaultRule(ReminderType type)
    {
        var (enabled, startDaysBefore, repeatEveryDays) = ReminderDefaults.For(type);
        return new ReminderRuleModel { Enabled = enabled, StartDaysBefore = startDaysBefore, RepeatEveryDays = repeatEveryDays };
    }
}
