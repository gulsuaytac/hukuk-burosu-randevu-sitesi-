namespace MizanHukuk.Application.Abstractions;

/// <summary>Şimdiki zaman. Testlerde sabit bir saat verilebilsin diye arayüz olarak tanımlıdır.</summary>
public interface IClock
{
    DateTimeOffset Now { get; }

    /// <summary>Büronun bulunduğu saat dilimine göre bugünün tarihi.</summary>
    DateOnly Today { get; }
}
