using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;
using MizanHukuk.Application.Abstractions;

namespace MizanHukuk.Infrastructure.Email;

/// <summary>E-postayı SMTP sunucusu üzerinden gönderir (Gmail, Yandex, Outlook, hosting firmasının sunucusu…).</summary>
internal sealed class SmtpEmailSender(SmtpOptions options) : IEmailSender
{
    public bool IsConfigured => true;

    public async Task<EmailDelivery> SendAsync(EmailMessage message, CancellationToken cancellationToken)
    {
        var mime = new MimeMessage
        {
            Subject = message.Subject,
            Body = new TextPart("plain") { Text = message.PlainTextBody },
        };
        mime.From.Add(new MailboxAddress(options.FromName, options.FromAddress));
        mime.To.Add(new MailboxAddress(message.ToName, message.ToAddress));
        if (message.ReplyToAddress is not null) mime.ReplyTo.Add(MailboxAddress.Parse(message.ReplyToAddress));

        using var client = new SmtpClient();
        await client.ConnectAsync(options.Host, options.Port, SecureSocketOptions.Auto, cancellationToken);
        if (!string.IsNullOrEmpty(options.Username))
            await client.AuthenticateAsync(options.Username, options.Password, cancellationToken);
        await client.SendAsync(mime, cancellationToken);
        await client.DisconnectAsync(quit: true, cancellationToken);
        return EmailDelivery.Sent;
    }
}
