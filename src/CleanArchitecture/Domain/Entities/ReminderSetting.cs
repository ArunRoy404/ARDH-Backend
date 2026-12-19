using System;
using CleanArchitecture.Shared.Domain.Enums;

namespace CleanArchitecture.Domain.Entities;

/// <summary>
/// One email reminder rule per audience and reminder type. Rows exist only after an admin saves
/// the reminder settings; until then the job uses <see cref="Constants.ReminderDefaults"/>.
/// </summary>
public class ReminderSetting
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public ReminderAudience Audience { get; set; }
    public ReminderType ReminderType { get; set; }
    public bool Enabled { get; set; } = true;
    /// <summary>Days before the expiry date the reminders start. Null for maintenance.</summary>
    public int? StartDaysBefore { get; set; }
    public int RepeatEveryDays { get; set; }
    public Guid? UpdatedBy { get; set; }
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
