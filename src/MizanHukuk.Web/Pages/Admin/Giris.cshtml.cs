using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using MizanHukuk.Web.Security;

namespace MizanHukuk.Web.Pages.Admin;

/// <summary>Büro paneli girişinin 1. adımı: kullanıcı adı ve şifre.</summary>
public sealed class GirisModel(AdminAuthenticator authenticator, IWebHostEnvironment environment, ILogger<GirisModel> logger) : PageModel
{
    [BindProperty] public string? Username { get; set; }
    [BindProperty] public string? Password { get; set; }
    [BindProperty(SupportsGet = true)] public string? ReturnUrl { get; set; }

    public string? ErrorMessage { get; private set; }

    /// <summary>"Şifre ayarlanmamış" uyarısı yalnızca geliştirme ortamında gösterilir; yayında yapılandırma bilgisi sızdırılmaz.</summary>
    public bool ShowSetupHint => environment.IsDevelopment() && !authenticator.IsConfigured;

    public void OnGet() { }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!authenticator.VerifyCredentials(Username, Password))
        {
            logger.LogWarning("Büro paneli: başarısız giriş denemesi. IP: {Ip}", HttpContext.Connection.RemoteIpAddress);
            ErrorMessage = "Kullanıcı adı veya şifre hatalı.";
            return Page();
        }

        var returnUrl = Url.IsLocalUrl(ReturnUrl) ? ReturnUrl! : "/Admin";

        if (authenticator.IsTwoFactorEnabled)
        {
            // Şifre doğru; panel ancak telefondaki kod da girilince açılır.
            await HttpContext.SignInAsync(AdminAuthenticationSchemes.PendingTwoFactor,
                authenticator.CreatePrincipal(AdminAuthenticationSchemes.PendingTwoFactor));
            return RedirectToPage("/Admin/Dogrulama", new { ReturnUrl = returnUrl });
        }

        await HttpContext.SignInAsync(AdminAuthenticationSchemes.Admin, authenticator.CreatePrincipal(AdminAuthenticationSchemes.Admin));
        logger.LogInformation("Büro paneli: {Admin} giriş yaptı (iki aşamalı doğrulama kapalı). IP: {Ip}", Username, HttpContext.Connection.RemoteIpAddress);
        return LocalRedirect(returnUrl);
    }
}
