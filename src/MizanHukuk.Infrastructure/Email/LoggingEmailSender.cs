using Microsoft.Extensions.Logging;
using MizanHukuk.Application.Abstractions;
using MizanHukuk.Application.Common;

namespace MizanHukuk.Infrastructure.Email;

/// <summary>SMTP ayarlanmamışken kullanılır: e-postayı göndermez, yalnızca loglar (geliştirme için).</summary>
internal sealed class LoggingEmailSender(ILogger<LoggingEmailSender> logger) : IEmailSender
{
    public bool IsConfigured => false;

    public Task<EmailDelivery> SendAsync(EmailMessage message, CancellationToken cancellationToken)
    {
        logger.LogWarning("SMTP ayarlı olmadığı için e-posta gönderilmedi. Alıcı: {To}", PersonalDataMask.Email(message.ToAddress));
        return Task.FromResult(EmailDelivery.NotConfigured);
    }
}
