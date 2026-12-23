using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace MizanHukuk.Web.Pages;

/// <summary>
/// Tüm hata sayfaları (404, 500 vb.). Program.cs'teki UseStatusCodePagesWithReExecute ve UseExceptionHandler
/// buraya yönlendirir; tarayıcıya giden durum kodu korunur (arama motorları 404'ü doğru anlar).
/// </summary>
[IgnoreAntiforgeryToken] // hata, bir form gönderimi sırasında da oluşabilir
public sealed class HataModel : PageModel
{
    public int Code { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string Message { get; private set; } = string.Empty;

    public void OnGet(int code) => Describe(code);

    public void OnPost(int code) => Describe(code);

    private void Describe(int code)
    {
        Code = code;
        (Title, Message) = code switch
        {
            404 => ("Aradığınız sayfa bulunamadı",
                    "Sayfa kaldırılmış, adı değişmiş ya da adres yanlış yazılmış olabilir. Ana sayfadan devam edebilir veya doğrudan randevu alabilirsiniz."),
            429 => ("Kısa sürede çok fazla deneme yapıldı",
                    "Güvenlik nedeniyle formu birkaç dakika boyunca gönderemezsiniz. Lütfen 10 dakika sonra tekrar deneyin ya da bize telefonla ulaşın."),
            403 or 401 => ("Bu sayfaya erişim izniniz yok", "Ana sayfaya dönerek devam edebilirsiniz."),
            400 => ("İstek işlenemedi",
                    "Sayfa uzun süre açık kaldığı için güvenlik süresi dolmuş olabilir. Sayfayı yenileyip tekrar deneyin."),
            _ => ("Bir sorun oluştu",
                  "İsteğiniz şu anda tamamlanamadı. Lütfen birkaç dakika sonra tekrar deneyin; acil durumlarda bizi telefonla arayın."),
        };

        // Sayfa doğrudan açılırsa (/hata/404) da doğru durum kodu dönsün.
        if (HttpContext.Features.Get<Microsoft.AspNetCore.Diagnostics.IStatusCodeReExecuteFeature>() is null && code is >= 400 and < 600)
            Response.StatusCode = code;
    }
}
