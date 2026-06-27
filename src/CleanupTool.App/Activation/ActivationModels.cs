using System.Text.Json.Serialization;

namespace CleanupTool.Activation;

public sealed class SessionStartResponse
{
    [JsonPropertyName("sessionId")] public string SessionId { get; set; } = "";
    [JsonPropertyName("activationUrl")] public string ActivationUrl { get; set; } = "";
}

public sealed class SessionStatusResponse
{
    /// <summary>SSE status: pending, phone_opened, redirecting, store_opened, waiting_partner, partner_opened, confirmed.</summary>
    [JsonPropertyName("status")] public string Status { get; set; } = "pending";
    /// <summary>Partner app title shown in desktop live status once matched for the user's region/device.</summary>
    [JsonPropertyName("partnerAppName")] public string? PartnerAppName { get; set; }
    /// <summary>Optional server-authored status line; overrides built-in copy when set.</summary>
    [JsonPropertyName("message")] public string? Message { get; set; }
    [JsonPropertyName("licenseToken")] public string? LicenseToken { get; set; }
    [JsonPropertyName("sig")] public string? Signature { get; set; }
    [JsonPropertyName("activatedAt")] public string? ActivatedAt { get; set; }
}

public sealed class LicenseRecord
{
    [JsonPropertyName("pcId")] public string PcId { get; set; } = "";
    [JsonPropertyName("activated")] public bool Activated { get; set; }
    [JsonPropertyName("activatedAt")] public string ActivatedAt { get; set; } = "";
    [JsonPropertyName("token")] public string LicenseToken { get; set; } = "";
    [JsonPropertyName("sig")] public string Signature { get; set; } = "";
}
