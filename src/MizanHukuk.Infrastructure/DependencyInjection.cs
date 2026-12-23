using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MizanHukuk.Application.Abstractions;
using MizanHukuk.Infrastructure.Email;
using MizanHukuk.Infrastructure.Persistence;
using MizanHukuk.Infrastructure.Time;

namespace MizanHukuk.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string connectionString, SmtpOptions smtp, BackupOptions backup)
    {
        services.AddDbContext<AppDbContext>(options => options.UseSqlite(connectionString));
        services.AddScoped<IAppointmentRepository, EfAppointmentRepository>();
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<IClock, TurkeyClock>();
        services.AddSingleton(provider => new SqliteDatabaseBackup(connectionString, backup, provider.GetRequiredService<TimeProvider>()));

        if (smtp.IsConfigured)
        {
            services.AddSingleton(smtp);
            services.AddSingleton<IEmailSender, SmtpEmailSender>();
        }
        else
        {
            services.AddSingleton<IEmailSender, LoggingEmailSender>();
        }
        return services;
    }

    /// <summary>Veritabanını oluşturur veya bekleyen migration'ları uygular (docs/KURULUM.md → "Veritabanı şeması").</summary>
    public static async Task MigrateDatabaseAsync(this IServiceProvider services)
    {
        await using var scope = services.CreateAsyncScope();
        await DatabaseInitializer.MigrateAsync(scope.ServiceProvider.GetRequiredService<AppDbContext>());
    }
}
