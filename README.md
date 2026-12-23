# Hukuk Bürosu Tanıtım ve Online Randevu Sistemi

Hukuk büroları için tanıtım sitesi, online randevu formu ve iki aşamalı doğrulamalı yönetim paneli.
**ASP.NET Core Razor Pages (.NET 10 LTS, C#)**, **Entity Framework Core + SQLite** ve **Clean Architecture** ile yazıldı.

> Bu depo bir **portfolyo/demo sürümüdür**. Büro adı, avukat adı, telefon ve e-posta örnektir. KVKK ve kullanım koşulları metinleri taslaktır, hukuki danışmanlık değildir. Türkiye'de kullanacak avukatların TBB Reklam Yasağı Yönetmeliği'ne uygunluğu ayrıca değerlendirmesi gerekir.

![Ana sayfa](docs/ana-sayfa.png)

<details>
<summary>Randevu formunun ekran görüntüsü</summary>

![Randevu formu](docs/randevu-formu.png)

</details>

## Öne çıkanlar

- Resmî tatilleri, arifeleri ve çalışma saatlerini bilen randevu takvimi; aynı saate iki randevu alınamaz
- Onay, iptal ve yeni talep e-postaları (MailKit)
- Yönetim paneli: PBKDF2 şifre özeti, TOTP iki aşamalı doğrulama, deneme sınırı
- KVKK: süresi dolan kayıtların otomatik silinmesi, loglarda maskeleme, çerezsiz istatistik desteği
- İçerik Güvenliği Politikası, CSRF koruması, bot tuzağı, günlük veritabanı yedeği
- xUnit testleri

## Kullanılan teknolojiler

| Alan | Teknoloji |
|---|---|
| Web | ASP.NET Core Razor Pages, .NET 10, C# |
| Veri | Entity Framework Core, SQLite, migration'lar |
| Arayüz | Kütüphanesiz CSS ve JavaScript, mobil uyumlu |
| Güvenlik | PBKDF2, TOTP (RFC 6238), CSP, istek sınırı |
| E-posta | MailKit (SMTP) |
| Test | xUnit, 74 test |

## Çalıştırma

### Visual Studio
1. `MizanHukuk.sln` dosyasını açın.
2. Başlangıç projesi olarak **MizanHukuk.Web**'i seçin (sağ tık → *Set as Startup Project*).
3. **F5**. Site `https://localhost:7180` adresinde açılır. Veritabanı (`mizanhukuk.db`) ilk açılışta otomatik oluşturulur.

### Komut satırı
```
dotnet run --project src/MizanHukuk.Web
```

### Testler
```
dotnet test
```
Visual Studio'da: *Test → Test Explorer → Run All*.

### Paneli deneme
`/Admin` adresinde kullanıcı adı `admin`, şifre `demo-sifre-12345`. Bu bilgiler yalnızca yerel geliştirme ortamında geçerlidir; yayında ayrı şifre ve iki aşamalı doğrulama zorunludur.

## Mimari

Bağımlılıklar yalnızca içe doğru akar. İç katmanlar dış katmanları tanımaz.

```
Web  ──►  Application  ──►  Domain
 │              ▲
 └──►  Infrastructure (Application'daki arayüzleri uygular)
```

| Proje | Sorumluluk | Bağımlılık |
|---|---|---|
| **MizanHukuk.Domain** | İş kuralları: `Appointment` varlığı, `SlotCalendar` (hangi gün hangi saat açık), `BookingRules` | Hiçbiri |
| **MizanHukuk.Application** | Kullanım senaryoları: `BookingService` (randevu al), `AvailabilityService` (boş saatler), `AppointmentAdminService` (panel). `IAppointmentRepository` ve `IClock` arayüzlerini tanımlar | Domain |
| **MizanHukuk.Infrastructure** | EF Core + SQLite ile depolama, Türkiye saatine göre `IClock` | Application |
| **MizanHukuk.Web** | Razor Pages, büro paneli girişi, `GET /api/availability`, ayarların okunması | Application, Infrastructure |
| **MizanHukuk.Tests** | xUnit: takvim kuralları, randevu senaryoları, gerçek SQLite ile veritabanı testleri, güvenlik testleri | Application, Infrastructure, Web |

Öne çıkan kararlar:

- **Çift rezervasyon iki katmanda engellenir:** servis önce kontrol eder; aynı anda gelen iki istek için veritabanındaki benzersiz indeks (`Date + Time`, iptal edilenler hariç) ikincisini reddeder.
- **Hatalar istisna değil sonuçtur:** `BookingService` bir `Result<Appointment, BookingError>` döner. Türkçe hata mesajları yalnızca Web katmanındaki `Labels` sınıfındadır.
- **Aşamalı geliştirme:** randevu formu JavaScript kapalıyken de çalışır. `wwwroot/js/booking.js` gün seçimini, anlık özeti ve başkasının aldığı saatlerin dakikada bir kapatılmasını ekler.
- **Kişisel veri adres çubuğuna yazılmaz:** onay sayfası bilgileri TempData ile taşır.
- **"Bugün" Türkiye saatine göredir:** sunucu yurt dışında olsa da randevu günleri kaymaz.

## Ayrıntılı belgeler

Panel şifresi, iki aşamalı doğrulama, e-posta ayarları, KVKK ve yayına alma listesi: [docs/KURULUM.md](docs/KURULUM.md)
