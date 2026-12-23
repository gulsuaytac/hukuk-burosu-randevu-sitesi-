using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Options;
using MizanHukuk.Application.Abstractions;
using MizanHukuk.Application.Administration;
using MizanHukuk.Application.Availability;
using MizanHukuk.Application.Booking;
using MizanHukuk.Application.Retention;
using MizanHukuk.Web.Background;
using MizanHukuk.Domain.Scheduling;
using MizanHukuk.Web.Notifications;
using MizanHukuk.Web.Security;

namespace MizanHukuk.Web.Configuration;

public static class ServiceRegistration
{
    public static IServiceCollection AddSiteOptions(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<FirmOptions>(configuration.GetSection(FirmOptions.Section));
        services.Configure<BookingOptions>(configuration.GetSection(BookingOptions.Section));
        services.Configure<PracticeAreaOptions>(configuration.GetSection(PracticeAreaOptions.Section));
        services.Configure<AdminOptions>(configuration.GetSection(AdminOptions.Section));
        services.Configure<AnalyticsOptions>(configuration.GetSection(AnalyticsOptions.Section));
        services.Configure<MizanHukuk.Infrastructure.Persistence.BackupOptions>(configuration.GetSection(MizanHukuk.Infrastructure.Persistence.BackupOptions.Section));
        return services;
    }

    /// <summary>Domain ve Application katmanının servisleri.</summary>
    public static IServiceCollection AddBookingModule(this IServiceCollection services)
    {
        services.AddSingleton(provider => provider.GetRequiredService<IOptions<BookingOptions>>().Value.ToRules());
        services.AddSingleton(provider => new SlotCalendar(provider.GetRequiredService<BookingRules>()));
        services.AddSingleton(provider => new PracticeAreaCatalog(
            provider.GetRequiredService<IOptions<PracticeAreaOptions>>().Value.Items.Select(area => area.Name)));

        services.AddScoped<IAppointmentNotifier, AppointmentEmailNotifier>();
        services.AddScoped<BookingService>();
        services.AddScoped<AvailabilityService>();
        services.AddScoped<AppointmentAdminService>();
        services.AddScoped<AppointmentRetentionService>();
        services.AddHostedService<AppointmentRetentionWorker>();
        services.AddHostedService<DatabaseBackupWorker>();
        return services;
    }

    public static IServiceCollection AddAdminAuthentication(this IServiceCollection services, IWebHostEnvironment environment)
    {
        // Yayında çerezler yalnızca HTTPS üzerinden gönderilir; geliştirmede http://localhost da çalışsın.
        var isDevelopment = environment.IsDevelopment();
        var securePolicy = isDevelopment ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;

        // "__Host-" öneki tarayıcıya çerezin yalnızca HTTPS'te ve yalnızca bu alan adında geçerli olduğunu zorunlu kılar.
        string CookieName(string name) => isDevelopment ? name : $"__Host-{name}";

        void Harden(CookieAuthenticationOptions options)
        {
            options.LoginPath = "/Admin/Giris";
            options.Cookie.HttpOnly = true;
            options.Cookie.SameSite = SameSiteMode.Strict;
            options.Cookie.SecurePolicy = securePolicy;

            // Şifre veya 2FA anahtarı değiştiyse ya da oturum çok eskiyse çerez reddedilir.
            options.Events.OnValidatePrincipal = async context =>
            {
                var authenticator = context.HttpContext.RequestServices.GetRequiredService<AdminAuthenticator>();
                if (authenticator.IsSessionValid(context.Principal)) return;
                context.RejectPrincipal();
                await context.HttpContext.SignOutAsync(context.Scheme.Name);
            };
        }

        services.AddSingleton<AdminAuthenticator>();
        services.AddAuthentication(AdminAuthenticationSchemes.Admin)
            .AddCookie(AdminAuthenticationSchemes.Admin, options =>
            {
                Harden(options);
                options.Cookie.Name = CookieName("mizan-admin");
                options.ExpireTimeSpan = TimeSpan.FromHours(2);  // 2 saat işlem yapılmazsa oturum kapanır
                options.SlidingExpiration = true;
            })
            .AddCookie(AdminAuthenticationSchemes.PendingTwoFactor, options =>
            {
                // Şifre doğrulandıktan sonra kodu girmek için 5 dakika; bu çerez panele erişim sağlamaz.
                Harden(options);
                options.Cookie.Name = CookieName("mizan-admin-2fa");
                options.ExpireTimeSpan = TimeSpan.FromMinutes(5);
                options.SlidingExpiration = false;
            });
        services.AddAuthorization();
        services.AddAntiforgery(options =>
        {
            options.Cookie.Name = CookieName("mizan-af");
            options.Cookie.SecurePolicy = securePolicy;
            options.Cookie.SameSite = SameSiteMode.Strict;
        });
        services.Configure<CookieTempDataProviderOptions>(options =>
        {
            // Randevu onay sayfasına taşınan bilgi (şifreli) – yalnızca HTTPS, yalnızca bu site.
            options.Cookie.Name = CookieName("mizan-tempdata");
            options.Cookie.SecurePolicy = securePolicy;
            options.Cookie.SameSite = SameSiteMode.Lax;
            options.Cookie.HttpOnly = true;
        });
        return services;
    }

    /// <summary>
    /// Giriş çerezlerini ve form jetonlarını şifreleyen anahtarlar. Bir klasöre kaydedilmezse sunucu her
    /// yeniden başladığında oturumlar düşer; bazı hosting ortamlarında anahtarlar hiç saklanamaz.
    /// </summary>
    public static IServiceCollection AddPersistentDataProtection(this IServiceCollection services, IConfiguration configuration, IWebHostEnvironment environment)
    {
        var builder = services.AddDataProtection().SetApplicationName("MizanHukuk");
        var keysPath = configuration["DataProtection:KeysPath"];
        if (!string.IsNullOrWhiteSpace(keysPath))
            builder.PersistKeysToFileSystem(new DirectoryInfo(MizanHukuk.Infrastructure.Persistence.SqlitePaths.ResolveDirectoryPath(keysPath, environment.ContentRootPath)));
        return services;
    }
}
