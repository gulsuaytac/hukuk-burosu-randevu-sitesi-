using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace MizanHukuk.Web.Security;

/// <summary>
/// Botlara ve şifre denemelerine karşı: aynı IP adresinden kısa sürede sınırlı sayıda istek kabul edilir.
/// Sınır adres metnine göre değil, isteğin ulaştığı sayfaya göre uygulanır; böylece "/", "/Index" veya
/// "/index/" gibi farklı yazımlarla aşılamaz. Normal sayfa görüntülemeleri sınırlanmaz.
/// </summary>
public static class FormRateLimiting
{
    private sealed record Limit(string Key, int PermitLimit, TimeSpan Window);

    private static readonly IReadOnlyDictionary<string, Limit> PagePostLimits = new Dictionary<string, Limit>
    {
        ["/Index"] = new("booking", 5, TimeSpan.FromMinutes(10)),      // randevu formu
        ["/Admin/Giris"] = new("admin-login", 5, TimeSpan.FromMinutes(15)), // panel girişi
        ["/Admin/Dogrulama"] = new("admin-2fa", 5, TimeSpan.FromMinutes(15)), // iki aşamalı doğrulama kodu
    };

    private static readonly Limit AvailabilityApi = new("availability-api", 60, TimeSpan.FromMinutes(1));

    // Yanıt gövdesi boş bırakılır; ziyaretçi, UseStatusCodePagesWithReExecute sayesinde sitenin
    // tasarımındaki /hata/429 sayfasını görür.
    public static IServiceCollection AddFormRateLimiting(this IServiceCollection services) =>
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(Partition);
        });

    private static RateLimitPartition<string> Partition(HttpContext context)
    {
        var limit = FindLimit(context);
        if (limit is null) return RateLimitPartition.GetNoLimiter(string.Empty);

        var clientIp = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        return RateLimitPartition.GetFixedWindowLimiter($"{limit.Key}|{clientIp}", _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = limit.PermitLimit,
            Window = limit.Window,
            QueueLimit = 0,
        });
    }

    private static Limit? FindLimit(HttpContext context)
    {
        if (context.Request.Path.StartsWithSegments("/api/availability")) return AvailabilityApi;
        if (!HttpMethods.IsPost(context.Request.Method)) return null;

        var page = context.GetEndpoint()?.Metadata.GetMetadata<PageActionDescriptor>()?.ViewEnginePath;
        return page is not null && PagePostLimits.TryGetValue(page, out var limit) ? limit : null;
    }
}
