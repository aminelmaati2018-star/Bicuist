using CleanupTool;
using CleanupTool.Activation;

namespace CleanupTool.Tests.Unit;

public class ActivationStatusMessagesTests
{
    [Fact]
    public void OpenLinkInPhonePhrase_IsExactWording() =>
        Assert.Equal("or open the link in your phone", ActivationStatusMessages.OpenLinkInPhonePhrase);

    [Fact]
    public void Resolve_Redirecting_UsesPartnerPageWording() =>
        Assert.Equal("Redirecting to partner app page",
            ActivationStatusMessages.Resolve(new SessionStatusResponse { Status = "redirecting" }));

    [Fact]
    public void Resolve_WaitingPartner_IncludesPartnerAppName()
    {
        var text = ActivationStatusMessages.Resolve(new SessionStatusResponse
        {
            Status = "waiting_partner",
            PartnerAppName = "Example Game"
        });
        Assert.Contains("Example Game", text);
        Assert.Contains("Download and open", text);
    }

    [Fact]
    public void Resolve_StoreOpened_IncludesPartnerAppName()
    {
        var text = ActivationStatusMessages.Resolve(new SessionStatusResponse
        {
            Status = "store_opened",
            PartnerAppName = "Example Game"
        });
        Assert.Contains("Example Game", text);
    }

    [Fact]
    public void Resolve_PrefersServerMessage()
    {
        const string custom = "Custom live update from server";
        Assert.Equal(custom, ActivationStatusMessages.Resolve(new SessionStatusResponse
        {
            Status = "waiting_partner",
            PartnerAppName = "Ignored",
            Message = custom
        }));
    }

    [Fact]
    public void WebsiteUrl_IsSet() =>
        Assert.Equal("https://bicuist.com", ProductMetadata.WebsiteUrl);
}
