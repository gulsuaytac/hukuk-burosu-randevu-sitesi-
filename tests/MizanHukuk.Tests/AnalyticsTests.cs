using MizanHukuk.Web.Configuration;
using MizanHukuk.Web.Security;

namespace MizanHukuk.Tests;

public sealed class AnalyticsTests
{
    [Fact]
    public void Kapaliyken_hicbir_dis_adres_izinli_degildir()
    {
        var analytics = new AnalyticsOptions { Provider = AnalyticsProvider.None, SiteId = "example.com" };
        var policy = SecurityHeaders.BuildContentSecurityPolicy(analytics);

        Assert.False(analytics.IsEnabled);
        Assert.Contains("script-src 'self';", policy);
        Assert.Contains("connect-src 'self';", policy);
    }

    [Fact]
    public void Site_kimligi_bossa_istatistik_kapali_kalir()
    {
        Assert.False(new AnalyticsOptions { Provider = AnalyticsProvider.Plausible, SiteId = "" }.IsEnabled);
    }

    [Theory]
    [InlineData(AnalyticsProvider.Plausible, "", "https://plausible.io", "https://plausible.io")]
    [InlineData(AnalyticsProvider.Umami, "", "https://cloud.umami.is", "https://gateway.umami.is")] // Umami Cloud veriyi ayrı adrese gönderir
    [InlineData(AnalyticsProvider.Umami, "https://istatistik.example.com/script.js", "https://istatistik.example.com", "https://istatistik.example.com")]
    public void Aciksa_yalnizca_secilen_hizmetin_adreslerine_izin_verilir(
        AnalyticsProvider provider, string scriptUrl, string expectedScriptOrigin, string expectedCollectOrigin)
    {
        var analytics = new AnalyticsOptions { Provider = provider, SiteId = "site-id", ScriptUrl = scriptUrl };

        var policy = SecurityHeaders.BuildContentSecurityPolicy(analytics);

        Assert.Contains($"script-src 'self' {expectedScriptOrigin};", policy);
        Assert.Contains($"connect-src 'self' {expectedCollectOrigin};", policy);
    }
}
