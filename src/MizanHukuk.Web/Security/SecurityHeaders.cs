using Microsoft.Extensions.Options;
using MizanHukuk.Web.Configuration;

namespace MizanHukuk.Web.Security;

/// <summary>
/// Her yanıta tarayıcı güvenlik başlıklarını ekler.
/// İçerik Güvenliği Politikası (CSP) yalnızca kendi dosyalarımıza ve (açıksa) istatistik hizmetine izin verir; sayfaya sızdırılmaya çalışılan bir betik (XSS) tarayıcı tarafından çalıştırılmaz.
/// </summary>
public static class SecurityHeaders
{
    /// <param name="analytics">İstatistik ayarları; kapalıysa dışarıya hiçbir adres açılmaz.</param>
    public static string BuildContentSecurityPolicy(AnalyticsOptions analytics)
    {
        static string Append(string? origin) => origin is null ? string.Empty : $" {origin}";
        return
            "default-src 'self'; " +
            $"script-src 'self'{Append(analytics.Origin)}; " +
            "style-src 'self'; " +
            "font-src 'self'; " +
            "img-src 'self' data:; " +
            $"connect-src 'self'{Append(analytics.CollectOrigin)}; " +
            "form-action 'self'; " +
            "frame-ancestors 'none'; " +
            "base-uri 'self'; " +
            "object-src 'none'";
    }

    public static IApplicationBuilder UseSecurityHeaders(this IApplicationBuilder app)
    {
        var analytics = app.ApplicationServices.GetRequiredService<IOptions<AnalyticsOptions>>().Value;
        var contentSecurityPolicy = BuildContentSecurityPolicy(analytics);

        return app.Use(async (context, next) =>
        {
            context.Response.OnStarting(() =>
            {
                var headers = context.Response.Headers;
                headers.ContentSecurityPolicy = contentSecurityPolicy;
                headers.XContentTypeOptions = "nosniff";
                headers.XFrameOptions = "DENY";
                headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
                headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=(), payment=()";
                headers["Cross-Origin-Opener-Policy"] = "same-origin";

                if (context.Request.Path.StartsWithSegments("/Admin"))
                {
                    // Müvekkil bilgileri tarayıcı önbelleğinde kalmasın, arama motorları paneli dizine eklemesin.
                    headers.CacheControl = "no-store";
                    headers["X-Robots-Tag"] = "noindex, nofollow";
                }
                return Task.CompletedTask;
            });
            await next();
        });
    }
}
