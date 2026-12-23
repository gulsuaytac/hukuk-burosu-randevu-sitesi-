namespace MizanHukuk.Application.Booking;

/// <summary>Randevu formunda seçilebilecek konular.</summary>
public sealed class PracticeAreaCatalog(IEnumerable<string> names)
{
    public const string Other = "Diğer";

    private readonly IReadOnlyList<string> _names = [.. names, Other];

    public IReadOnlyList<string> Names => _names;

    public bool Contains(string? name) => name is not null && _names.Contains(name);
}
