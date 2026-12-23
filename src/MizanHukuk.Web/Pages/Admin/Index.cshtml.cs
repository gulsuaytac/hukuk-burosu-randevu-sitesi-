using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using MizanHukuk.Application.Abstractions;
using MizanHukuk.Application.Administration;
using MizanHukuk.Domain.Appointments;
using MizanHukuk.Web.Presentation;
using MizanHukuk.Web.Security;

namespace MizanHukuk.Web.Pages.Admin;

public sealed class IndexModel(AppointmentAdminService admin, IEmailSender emailSender, ILogger<IndexModel> logger) : PageModel
{
    /// <summary>E-posta sunucusu ayarlı değilse panelde uyarı gösterilir: danışanlara e-posta gitmiyor.</summary>
    public bool EmailSendingEnabled => emailSender.IsConfigured;

    public IReadOnlyList<Appointment> Appointments { get; private set; } = [];

    [TempData] public string? StatusMessage { get; set; }
    [TempData] public bool StatusIsError { get; set; }

    public async Task OnGetAsync(CancellationToken cancellationToken) =>
        Appointments = await admin.ListRecentAsync(cancellationToken);

    public async Task<IActionResult> OnPostChangeStatusAsync(Guid id, AppointmentStatus status, CancellationToken cancellationToken)
    {
        var outcome = ModelState.IsValid
            ? await admin.ChangeStatusAsync(id, status, cancellationToken)
            : new StatusChangeOutcome(StatusChangeResult.InvalidStatus);

        // Denetim kaydı: kim, hangi randevunun durumunu neye çevirdi, danışan bilgilendirildi mi.
        logger.LogInformation("Büro paneli: {Admin} randevu {AppointmentId} durumunu {Status} yaptı. Sonuç: {Result}, e-posta: {Notification}",
            User.Identity?.Name, id, status, outcome.Result, outcome.Notification);

        (StatusMessage, StatusIsError) = outcome.Result switch
        {
            StatusChangeResult.Updated => ($"Durum güncellendi: {Labels.StatusName(status)}.{NotificationMessage(outcome.Notification)}",
                                           outcome.Notification == ClientNotification.Failed),
            StatusChangeResult.SlotTaken => ("Bu saat başka bir randevuya verilmiş; iptal edilen randevu yeniden açılamaz.", true),
            StatusChangeResult.NotFound => ("Randevu bulunamadı.", true),
            _ => ("Geçersiz durum seçildi.", true),
        };
        return RedirectToPage();
    }

    private static string NotificationMessage(ClientNotification notification) => notification switch
    {
        ClientNotification.Sent => " Danışana bilgilendirme e-postası gönderildi.",
        ClientNotification.Failed => " Ancak danışana e-posta gönderilemedi (e-posta ayarları eksik veya geçici bir hata oluştu); lütfen danışanı telefonla bilgilendirin.",
        _ => string.Empty,
    };

    public async Task<IActionResult> OnPostLogoutAsync()
    {
        logger.LogInformation("Büro paneli: {Admin} çıkış yaptı.", User.Identity?.Name);
        await HttpContext.SignOutAsync(AdminAuthenticationSchemes.Admin);
        return RedirectToPage("/Index");
    }
}
