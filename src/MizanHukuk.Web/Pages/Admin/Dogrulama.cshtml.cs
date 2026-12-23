using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using MizanHukuk.Web.Security;

namespace MizanHukuk.Web.Pages.Admin;

/// <summary>Büro paneli girişinin 2. adımı: doğrulama uygulamasındaki 6 haneli kod.</summary>
public sealed class DogrulamaModel(AdminAuthenticator authenticator, ILogger<DogrulamaModel> logger) : PageModel
{
    [BindProperty] public string? Code { get; set; }
    [BindProperty(SupportsGet = true)] public string? ReturnUrl { get; set; }

    public string? ErrorMessage { get; private set; }

    public async Task<IActionResult> OnGetAsync() =>
        await HasPendingLoginAsync() ? Page() : RedirectToPage("/Admin/Giris");

    public async Task<IActionResult> OnPostAsync()
    {
        var pending = await HttpContext.AuthenticateAsync(AdminAuthenticationSchemes.PendingTwoFactor);
        if (!pending.Succeeded) return RedirectToPage("/Admin/Giris"); // 5 dakika doldu veya 1. adım atlanmaya çalışıldı

        if (!authenticator.VerifyTwoFactorCode(Code))
        {
            logger.LogWarning("Büro paneli: hatalı iki aşamalı doğrulama kodu. IP: {Ip}", HttpContext.Connection.RemoteIpAddress);
            if (authenticator.IsTwoFactorLocked)
                logger.LogError("Büro paneli: çok sayıda hatalı doğrulama kodu; doğrulama 15 dakika kilitlendi. Şifre başkasının elinde olabilir.");
            ErrorMessage = authenticator.IsTwoFactorLocked
                ? "Çok sayıda hatalı kod girildi. Güvenlik için doğrulama 15 dakika kapatıldı; daha sonra tekrar deneyin."
                : "Kod hatalı veya süresi dolmuş. Uygulamadaki güncel kodu girin.";
            return Page();
        }

        await HttpContext.SignOutAsync(AdminAuthenticationSchemes.PendingTwoFactor);
        await HttpContext.SignInAsync(AdminAuthenticationSchemes.Admin, authenticator.CreatePrincipal(AdminAuthenticationSchemes.Admin));
        logger.LogInformation("Büro paneli: {Admin} iki aşamalı doğrulamayla giriş yaptı. IP: {Ip}",
            pending.Principal?.Identity?.Name, HttpContext.Connection.RemoteIpAddress);

        return LocalRedirect(Url.IsLocalUrl(ReturnUrl) ? ReturnUrl! : "/Admin");
    }

    private async Task<bool> HasPendingLoginAsync() =>
        (await HttpContext.AuthenticateAsync(AdminAuthenticationSchemes.PendingTwoFactor)).Succeeded;
}
