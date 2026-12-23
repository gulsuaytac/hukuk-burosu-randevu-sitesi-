using System.Text;
using System.Xml.Linq;
using Microsoft.Extensions.Options;
using MizanHukuk.Web.Configuration;
using MizanHukuk.Web.Presentation;

namespace MizanHukuk.Web.Endpoints;

/// <summary>
/// Arama motorları için /robots.txt ve /sitemap.xml. Alan adı koda yazılmaz; yayındaki adresten
/// (veya Firm:WebsiteUrl ayarından) üretilir, böylece alan adı değişse de doğru kalır.
/// </summary>
public static class SeoEndpoints
{
    /// <summary>Arama motorlarında görünmesi istenen sayfalar. Yeni bir herkese açık sayfa eklenirse buraya da ekleyin.</summary>
    private static readonly (string Path, string ChangeFrequency, string Priority)[] PublicPages =
    [
        ("/", "weekly", "1.0"),
        ("/kvkk-aydinlatma-metni", "yearly", "0.3"),
        ("/kullanim-kosullari", "yearly", "0.3"),
    ];

    public static IEndpointRouteBuilder MapSeoEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/robots.txt", (HttpContext context, IOptions<FirmOptions> firm) =>
        {
            var robots = new StringBuilder()
                .AppendLine("User-agent: *")
                .AppendLine("Disallow: /Admin")
                .AppendLine("Disallow: /Randevu/")
                .AppendLine("Disallow: /api/")
                .AppendLine("Disallow: /hata/")
                .AppendLine()
                .AppendLine($"Sitemap: {SiteUrl.Absolute(context, firm.Value, "/sitemap.xml")}");
            return Results.Text(robots.ToString(), "text/plain; charset=utf-8");
        });

        app.MapGet("/sitemap.xml", (HttpContext context, IOptions<FirmOptions> firm) =>
        {
            XNamespace ns = "http://www.sitemaps.org/schemas/sitemap/0.9";
            var sitemap = new XDocument(
                new XDeclaration("1.0", "utf-8", null),
                new XElement(ns + "urlset",
                    PublicPages.Select(page => new XElement(ns + "url",
                        new XElement(ns + "loc", SiteUrl.Absolute(context, firm.Value, page.Path)),
                        new XElement(ns + "changefreq", page.ChangeFrequency),
                        new XElement(ns + "priority", page.Priority)))));
            return Results.Text(sitemap.Declaration + Environment.NewLine + sitemap.Root, "application/xml; charset=utf-8");
        });

        return app;
    }
}
