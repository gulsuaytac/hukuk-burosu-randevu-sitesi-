using Microsoft.AspNetCore.Mvc.ViewFeatures;
using MizanHukuk.Web.Configuration;

namespace MizanHukuk.Web.Presentation;

/// <summary>
/// Sayfa başlığı, açıklaması ve arama motoru ayarları. Her sayfa yalnızca farklı olanı ayarlar:
///   ViewData.SetMetadata(title: "KVKK Aydınlatma Metni", description: "...");
/// Ayarlanmayanlar için varsayılanlar kullanılır.
/// </summary>
public sealed record PageMetadata(string? Title, string? Description, bool NoIndex, string? CanonicalPath)
{
    private const string Key = nameof(PageMetadata);

    public static PageMetadata From(ViewDataDictionary viewData) =>
        viewData[Key] as PageMetadata ?? new PageMetadata(viewData["Title"] as string, null, false, null);

    /// <summary>Arama sonuçlarında görünen başlık (en fazla ~60 karakter önerilir).</summary>
    public string FullTitle(FirmOptions firm) =>
        Title is null ? $"{firm.Name} | {firm.LawyerName}" : $"{Title} | {firm.Name}";

    /// <summary>
    /// Arama sonuçlarında başlığın altında görünen metin (en fazla ~155 karakter önerilir).
    /// Dava türü veya randevu çağrısı eklemeyin: TBB Reklam Yasağı Yönetmeliği m.7/e, aramalarda öne çıkmaya yönelik anahtar sözcükleri yasaklar.
    /// </summary>
    public string DescriptionOrDefault(FirmOptions firm) => Description ??
        $"{firm.Name} – {firm.LawyerName}. Büro ve iletişim bilgileri.";
}

public static class PageMetadataExtensions
{
    public static void SetMetadata(this ViewDataDictionary viewData, string? title = null, string? description = null,
        bool noIndex = false, string? canonicalPath = null)
    {
        viewData["Title"] = title;
        viewData[nameof(PageMetadata)] = new PageMetadata(title, description, noIndex, canonicalPath);
    }
}

/// <summary>Sitenin tam adresini üretir (canonical, sitemap, Open Graph görseli için mutlak adres gerekir).</summary>
public static class SiteUrl
{
    public static string Base(HttpContext context, FirmOptions firm) =>
        string.IsNullOrWhiteSpace(firm.WebsiteUrl)
            ? $"{context.Request.Scheme}://{context.Request.Host}"
            : firm.WebsiteUrl.TrimEnd('/');

    public static string Absolute(HttpContext context, FirmOptions firm, string path) => Base(context, firm) + path;
}
