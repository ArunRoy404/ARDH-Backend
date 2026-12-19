namespace CleanArchitecture.Shared.Models.Setting;

/// <summary>One reminder rule. StartDaysBefore is used for AMC and lease only (null for maintenance).</summary>
public class ReminderRuleModel
{
    public bool Enabled { get; set; }
    public int? StartDaysBefore { get; set; }
    public int RepeatEveryDays { get; set; }
}

public class ReminderAudienceSettingsModel
{
    public ReminderRuleModel Maintenance { get; set; } = new();
    public ReminderRuleModel Amc { get; set; } = new();
    public ReminderRuleModel Lease { get; set; } = new();
}

public class ReminderSettingsUpdateRequest
{
    /// <summary>Daily send time in business time (IST), "HH:mm".</summary>
    public string SendTime { get; set; } = string.Empty;
    /// <summary>Rules for users with the admin role.</summary>
    public ReminderAudienceSettingsModel Admins { get; set; } = new();
    /// <summary>Rules for all other users (still limited to the modules they can access).</summary>
    public ReminderAudienceSettingsModel Others { get; set; } = new();
}

public class ReminderSettingsDefaultsModel
{
    public string SendTime { get; set; } = string.Empty;
    /// <summary>Same defaults for both audiences.</summary>
    public ReminderAudienceSettingsModel Rules { get; set; } = new();
}

public class ReminderSettingsViewModel : ReminderSettingsUpdateRequest
{
    public string TimeZone { get; set; } = string.Empty;
    /// <summary>Used by "Reset to defaults" on the settings screen (fills the form; Save applies it).</summary>
    public ReminderSettingsDefaultsModel Defaults { get; set; } = new();
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }
}
