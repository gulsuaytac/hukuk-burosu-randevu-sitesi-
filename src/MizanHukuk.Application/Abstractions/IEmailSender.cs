namespace MizanHukuk.Application.Abstractions;

public sealed record EmailMessage(string ToAddress, string ToName, string Subject, string PlainTextBody, string? ReplyToAddress = null);

public enum EmailDelivery
{
    Sent,

    /// <summary>E-posta sunucusu (SMTP) ayarlanmadığı için gönderilmedi.</summary>
    NotConfigured,
}

/// <summary>E-posta gönderimi. Uygulaması Infrastructure katmanındadır (SMTP). Gönderim hatasında istisna fırlatır.</summary>
public interface IEmailSender
{
    /// <summary>E-posta sunucusu ayarlı mı? Değilse büro panelinde uyarı gösterilir.</summary>
    bool IsConfigured { get; }

    Task<EmailDelivery> SendAsync(EmailMessage message, CancellationToken cancellationToken);
}
