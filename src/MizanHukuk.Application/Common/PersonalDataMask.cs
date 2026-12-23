namespace MizanHukuk.Application.Common;

/// <summary>Kişisel verileri loglara açık yazmamak için maskeler (KVKK m.12 veri güvenliği).</summary>
public static class PersonalDataMask
{
    /// <summary>"ayse.yilmaz@example.com" → "a***@example.com"</summary>
    public static string Email(string? email)
    {
        if (string.IsNullOrWhiteSpace(email)) return "—";
        var at = email.IndexOf('@');
        return at <= 0 ? "***" : $"{email[0]}***{email[at..]}";
    }
}
