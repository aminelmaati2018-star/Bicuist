namespace CleanupTool.Activation;

/// <summary>
/// User-facing activation status text — aligned with the per-PC partner-offer flow.
/// Server may override via <see cref="SessionStatusResponse.Message"/>.
/// </summary>
public static class ActivationStatusMessages
{
    /// <summary>Exact phrase required in the desktop activation instructions.</summary>
    public const string OpenLinkInPhonePhrase = "or open the link in your phone";

    public static string Resolve(SessionStatusResponse evt)
    {
        if (!string.IsNullOrWhiteSpace(evt.Message))
            return evt.Message.Trim();

        var status = (evt.Status ?? "pending").ToLowerInvariant();
        var partner = evt.PartnerAppName?.Trim();

        return status switch
        {
            "starting"        => "Preparing activation\u2026",
            "pending"         => "Waiting for your phone\u2026",
            "phone_opened"    => "Link opened on your phone",
            "redirecting"     => "Redirecting to partner app page",
            "store_opened"    => partner != null
                ? $"Partner app page opened \u2014 we found {partner} for you"
                : "Partner app page opened on your phone",
            "waiting_partner" => partner != null
                ? $"Download and open {partner} on your phone"
                : "Download and open the partner app on your phone",
            "grace_unlock"    => "No partner app for your region \u2014 unlocking this PC for free\u2026",
            "partner_opened"  => "Partner app opened \u2014 waiting for confirmation\u2026",
            "confirmed"       => "Confirmed \u2014 saving your lifetime licence for this PC",
            "unlocked"        => "Bicuist is unlocked on this PC \u2014 lifetime access",
            "error"           => "Could not connect to activation server.",
            "timeout"         => "Session timed out. Close and try again.",
            _                 => status
        };
    }
}
