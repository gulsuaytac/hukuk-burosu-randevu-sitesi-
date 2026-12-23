using System.Security.Cryptography;
using System.Text;

namespace MizanHukuk.Web.Security;

/// <summary>
/// Zamana dayalı tek kullanımlık şifre (TOTP, RFC 6238): Google Authenticator, Microsoft Authenticator vb.
/// uygulamaların her 30 saniyede ürettiği 6 haneli kod. Ek paket kullanmaz; RFC'deki test değerleriyle doğrulanır.
/// </summary>
public static class Totp
{
    public const int Digits = 6;
    public static readonly TimeSpan Period = TimeSpan.FromSeconds(30);

    /// <summary>Telefon saati ile sunucu saati arasındaki küçük farka tolerans: önceki ve sonraki kod da kabul edilir.</summary>
    private const int AllowedClockDriftSteps = 1;

    private const string Base32Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";
    private const int SecretLengthBytes = 20; // 160 bit, RFC 4226'nın önerdiği uzunluk

    public static byte[] GenerateSecret() => RandomNumberGenerator.GetBytes(SecretLengthBytes);

    public static long TimeStep(DateTimeOffset time) => time.ToUnixTimeSeconds() / (long)Period.TotalSeconds;

    /// <summary>Belirli bir zaman adımı için kodu hesaplar (RFC 4226 HOTP).</summary>
    public static string ComputeCode(byte[] secret, long timeStep, int digits = Digits)
    {
        Span<byte> counter = stackalloc byte[8];
        System.Buffers.Binary.BinaryPrimitives.WriteInt64BigEndian(counter, timeStep);

        Span<byte> hash = stackalloc byte[HMACSHA1.HashSizeInBytes];
        HMACSHA1.HashData(secret, counter, hash);

        var offset = hash[^1] & 0x0F;
        var binary = ((hash[offset] & 0x7F) << 24) | (hash[offset + 1] << 16) | (hash[offset + 2] << 8) | hash[offset + 3];
        var code = binary % (int)Math.Pow(10, digits);
        return code.ToString(new string('0', digits));
    }

    /// <summary>
    /// Kodu doğrular. Eşleşen zaman adımını döner; böylece aynı kodun ikinci kez kullanılması engellenebilir.
    /// </summary>
    public static bool TryVerify(byte[] secret, string? code, DateTimeOffset now, out long matchedStep)
    {
        matchedStep = -1;
        var normalized = code?.Replace(" ", string.Empty);
        if (normalized is not { Length: Digits } || !normalized.All(char.IsAsciiDigit)) return false;

        var current = TimeStep(now);
        for (var step = current - AllowedClockDriftSteps; step <= current + AllowedClockDriftSteps; step++)
        {
            var expected = Encoding.ASCII.GetBytes(ComputeCode(secret, step));
            if (CryptographicOperations.FixedTimeEquals(expected, Encoding.ASCII.GetBytes(normalized)))
            {
                matchedStep = step;
                return true;
            }
        }
        return false;
    }

    /// <summary>Doğrulama uygulamalarının QR kodda okuduğu adres.</summary>
    public static string ProvisioningUri(byte[] secret, string issuer, string account) =>
        $"otpauth://totp/{Uri.EscapeDataString(issuer)}:{Uri.EscapeDataString(account)}" +
        $"?secret={ToBase32(secret)}&issuer={Uri.EscapeDataString(issuer)}&digits={Digits}&period={(int)Period.TotalSeconds}";

    public static string ToBase32(byte[] data)
    {
        var builder = new StringBuilder((data.Length * 8 + 4) / 5);
        int buffer = 0, bitsLeft = 0;
        foreach (var value in data)
        {
            buffer = (buffer << 8) | value;
            bitsLeft += 8;
            while (bitsLeft >= 5)
            {
                builder.Append(Base32Alphabet[(buffer >> (bitsLeft - 5)) & 31]);
                bitsLeft -= 5;
            }
        }
        if (bitsLeft > 0) builder.Append(Base32Alphabet[(buffer << (5 - bitsLeft)) & 31]);
        return builder.ToString();
    }

    public static bool TryFromBase32(string? text, out byte[] data)
    {
        data = [];
        var cleaned = text?.Replace(" ", string.Empty).TrimEnd('=').ToUpperInvariant();
        if (string.IsNullOrEmpty(cleaned)) return false;

        var output = new List<byte>(cleaned.Length * 5 / 8);
        int buffer = 0, bitsLeft = 0;
        foreach (var character in cleaned)
        {
            var index = Base32Alphabet.IndexOf(character);
            if (index < 0) return false;
            buffer = (buffer << 5) | index;
            bitsLeft += 5;
            if (bitsLeft >= 8)
            {
                output.Add((byte)((buffer >> (bitsLeft - 8)) & 0xFF));
                bitsLeft -= 8;
            }
        }
        data = [.. output];
        return true;
    }
}
