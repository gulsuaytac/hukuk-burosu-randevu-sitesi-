using MizanHukuk.Infrastructure;
using MizanHukuk.Infrastructure.Email;
using MizanHukuk.Infrastructure.Persistence;
using MizanHukuk.Web.Configuration;
using MizanHukuk.Web.Endpoints;
using MizanHukuk.Web.Security;

// "dotnet run -- hash-password": büro paneli şifresinin özetini üretir, siteyi başlatmaz.
if (HashPasswordCommand.IsRequested(args)) return HashPasswordCommand.Run();

// "dotnet run -- setup-2fa": büro paneli için iki aşamalı doğrulamayı kurar, siteyi başlatmaz.
if (SetupTwoFactorCommand.IsRequested(args)) return SetupTwoFactorCommand.Run(args);

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.ConfigureKestrel(options =>
{
    options.AddServerHeader = false;                      // sunucu yazılımını ilan etme
    options.Limits.MaxRequestBodySize = RequestLimits.MaxBodyBytes; // formlar küçük; büyük gövdelerle sunucuyu yormayı engelle
});
builder.Services.Configure<Microsoft.AspNetCore.Builder.IISServerOptions>(options => options.MaxRequestBodySize = RequestLimits.MaxBodyBytes);
builder.Services.AddTrustedProxies(builder.Configuration);
builder.Services.AddHsts(options => { options.MaxAge = TimeSpan.FromDays(365); options.IncludeSubDomains = true; });

var connectionString = SqlitePaths.ResolveConnectionString(
    builder.Configuration.GetConnectionString("Default")
        ?? throw new InvalidOperationException("appsettings.json içinde ConnectionStrings:Default tanımlı değil."),
    builder.Environment.ContentRootPath);
var smtpOptions = builder.Configuration.GetSection(SmtpOptions.Section).Get<SmtpOptions>() ?? new SmtpOptions();
var backupOptions = builder.Configuration.GetSection(BackupOptions.Section).Get<BackupOptions>() ?? new BackupOptions();

builder.Services
    .AddSiteOptions(builder.Configuration)
    .AddBookingModule()
    .AddInfrastructure(connectionString, smtpOptions, backupOptions)
    .AddPersistentDataProtection(builder.Configuration, builder.Environment)
    .AddAdminAuthentication(builder.Environment)
    .AddFormRateLimiting()
    .AddRazorPages(options =>
    {
        options.Conventions.AuthorizeFolder("/Admin");
        options.Conventions.AllowAnonymousToPage("/Admin/Giris");
        options.Conventions.AllowAnonymousToPage("/Admin/Dogrulama"); // kendi içinde "şifre doğrulandı" çerezini ister
    });

var app = builder.Build();

var adminAuthenticator = app.Services.GetRequiredService<AdminAuthenticator>();
if (adminAuthenticator.ConfigurationProblem is { } adminProblem)
    app.Logger.LogError("{Problem}", adminProblem);
else if (!app.Environment.IsDevelopment() && !adminAuthenticator.IsTwoFactorEnabled)
    app.Logger.LogWarning("Büro paneli için iki aşamalı doğrulama kapalı. Açmak için: dotnet run --project src/MizanHukuk.Web -- setup-2fa");

app.UseTrustedProxies(); // vekil sunucu ayarlıysa gerçek ziyaretçi IP'si (hız sınırı ve loglar için)

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/hata/500");
    app.UseHsts();
}

app.UseSecurityHeaders();
app.UseStatusCodePagesWithReExecute("/hata/{0}"); // özel 404 ve diğer hata sayfaları
app.UseHttpsRedirection();
app.UseCachedStaticFiles();
app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapRazorPages();
app.MapAvailabilityApi();
app.MapSeoEndpoints();
app.MapGet("/gizlilik-politikasi", () => Results.Redirect("/kvkk-aydinlatma-metni", permanent: true));

await app.Services.MigrateDatabaseAsync();
await app.RunAsync();
return 0;
