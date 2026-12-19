using System;
using CleanArchitecture.Shared.Domain.Enums;

namespace CleanArchitecture.Domain.Constants;

/// <summary>
/// Email reminder defaults (client answers 2026-12-19) and the reminder clock. Used whenever no
/// saved <c>reminder_settings</c> row / send time exists, so nothing needs seeding in the database.
/// </summary>
public static class ReminderDefaults
{
    public const int MinDays = 1;
    public const int MaxDays = 365;

    /// <summary>The client's business runs on India Standard Time (UTC+05:30, no daylight saving).</summary>
    public static readonly TimeSpan BusinessUtcOffset = TimeSpan.FromMinutes(330);
    public const string BusinessTimeZoneLabel = "IST (UTC+05:30)";

    public static readonly TimeSpan SendTime = new(9, 0, 0);

    /// <summary>In-app (bell) notifications for AMC and lease expiry start this many days before.</summary>
    public const int InAppExpiryNoticeDays = 30;

    public static (bool Enabled, int? StartDaysBefore, int RepeatEveryDays) For(ReminderType type) => type switch
    {
        ReminderType.Maintenance => (true, null, 2),
        ReminderType.Amc => (true, 30, 7),
        ReminderType.Lease => (true, 30, 7),
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, null)
    };

    public static DateTime ToBusinessTime(DateTime utc) => utc + BusinessUtcOffset;
}
