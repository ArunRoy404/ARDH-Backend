namespace CleanArchitecture.Shared.Domain.Enums;

/// <summary>
/// Who an email reminder rule applies to: users with the <c>admin</c> role, or everyone else
/// (still filtered by module access).
/// </summary>
public enum ReminderAudience
{
    Admins,
    Others
}
