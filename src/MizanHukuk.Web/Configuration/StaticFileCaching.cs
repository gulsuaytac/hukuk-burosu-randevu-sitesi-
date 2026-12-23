namespace MizanHukuk.Web.Configuration;

/// <summary>
/// Statik dosyaların (CSS, JS, görseller) tarayıcıda önbelleğe alınması: tekrar gelen ziyaretçide site anında açılır.
/// asp-append-version ile eklenen dosyaların adresi içerik değişince değiştiği (?v=...) için bir yıl önbellekte kalabilir.
/// </summary>
public static class StaticFileCaching
{
    private const string VersionedAsset = "public, max-age=31536000, immutable";
    private const string UnversionedAsset = "public, max-age=86400";

    public static IApplicationBuilder UseCachedStaticFiles(this IApplicationBuilder app) =>
        app.UseStaticFiles(new StaticFileOptions
        {
            OnPrepareResponse = context =>
                context.Context.Response.Headers.CacheControl =
                    context.Context.Request.Query.ContainsKey("v") ? VersionedAsset : UnversionedAsset,
        });
}
