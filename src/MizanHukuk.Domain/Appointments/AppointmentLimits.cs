namespace MizanHukuk.Domain.Appointments;

/// <summary>
/// Randevu alanlarının en fazla uzunlukları. Hem doğrulamada hem veritabanı şemasında kullanılır;
/// SQLite uzunluk sınırını kendisi uygulamadığı için kontrol uygulama tarafında yapılır.
/// </summary>
public static class AppointmentLimits
{
    public const int FullName = 150;
    public const int Phone = 30;
    public const int Email = 200;
    public const int Note = 1200;
    public const int PracticeArea = 100;
}
