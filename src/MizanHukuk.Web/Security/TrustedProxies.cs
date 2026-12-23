using System.Net;
using Microsoft.AspNetCore.HttpOverrides;

namespace MizanHukuk.Web.Security;

/// <summary>Formlar için en büyük istek gövdesi. Randevu ve giriş formları birkaç KB'tır.</summary>
public static class RequestLimits
{
    public const long MaxBodyBytes = 64 * 1024;
}

/// <summary>
/// Site bir vekil sunucunun (nginx, Cloudflare vb.) arkasındaysa, ziyaretçinin gerçek IP adresi X-Forwarded-For
/// başlığıyla gelir. Bu başlık YALNIZCA "ForwardedHeaders:KnownProxies" listesindeki adreslerden kabul edilir;
/// aksi hâlde saldırgan sahte bir IP yazarak hız sınırlarını aşabilirdi. Liste boşsa (IIS/Plesk) hiçbir şey yapılmaz.
/// </summary>
public static class TrustedProxies
{
    private const string Section = "ForwardedHeaders:KnownProxies";

    public static IServiceCollection AddTrustedProxies(this IServiceCollection services, IConfiguration configuration)
    {
        var proxies = (configuration.GetSection(Section).Get<string[]>() ?? [])
            .Select(value => IPAddress.TryParse(value, out var address) ? address : null)
            .OfType<IPAddress>()
            .ToList();

        services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders = proxies.Count > 0 ? ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto : ForwardedHeaders.None;
            options.ForwardLimit = 1;
            options.KnownProxies.Clear();
            options.KnownIPNetworks.Clear();
            foreach (var proxy in proxies) options.KnownProxies.Add(proxy);
        });
        return services;
    }

    public static IApplicationBuilder UseTrustedProxies(this IApplicationBuilder app) => app.UseForwardedHeaders();
}
