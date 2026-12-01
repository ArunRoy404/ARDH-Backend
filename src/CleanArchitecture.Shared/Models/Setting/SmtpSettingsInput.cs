using System.Text.Json;
using System.Text.Json.Serialization;

namespace CleanArchitecture.Shared.Models.Setting;

public class SmtpSettingsInput
{
    public string Host { get; set; } = string.Empty;
    public int Port { get; set; } = 465;
    public bool UseSsl { get; set; } = true;
    public string Username { get; set; } = string.Empty;
    public string From { get; set; } = string.Empty;
    public string DisplayName { get; set; } = "Ardh Property Management";
    // Null preserves/uses the saved password; empty explicitly clears it.
    [JsonConverter(typeof(SmtpPasswordJsonConverter))]
    public string? Password { get; set; }
}

public class SmtpSettingsUpdateRequest : SmtpSettingsInput
{
    [JsonConverter(typeof(SmtpPasswordJsonConverter))]
    public string AdminPassword { get; set; } = string.Empty;
}

public class SmtpPasswordRevealRequest
{
    [JsonConverter(typeof(SmtpPasswordJsonConverter))]
    public string AdminPassword { get; set; } = string.Empty;
}

// Override the API's global string-trimming converter for credentials only.
public sealed class SmtpPasswordJsonConverter : JsonConverter<string>
{
    public override string? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) => reader.GetString();
    public override void Write(Utf8JsonWriter writer, string value, JsonSerializerOptions options) => writer.WriteStringValue(value);
}

public class SmtpTestResult
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
}

public class SmtpSettingsViewModel
{
    public string Host { get; set; } = string.Empty;
    public int Port { get; set; }
    public bool UseSsl { get; set; }
    public string Username { get; set; } = string.Empty;
    public string From { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public bool HasPassword { get; set; }
    public string Password { get; set; } = string.Empty;
    public DateTime UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }
}
