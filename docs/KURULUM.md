# Kurulum ve yayına alma

[← Ana sayfa](../README.md)

## Büro paneli

Adres: `/Admin` (örn. `https://localhost:7180/Admin`).

- **Geliştirme ortamında** kullanıcı adı `admin`, şifre `demo-sifre-12345` (`appsettings.Development.json` yalnızca bu şifrenin özetini içerir). Bu şifre herkese açıktır ve **yalnızca yerel deneme içindir**; geliştirmede iki aşamalı doğrulama kapalıdır, yayında zorunludur.
- **Şifrenin kendisi hiçbir yerde saklanmaz**; yalnızca PBKDF2 ile üretilmiş özeti (hash) saklanır. Dosyalar ele geçse bile şifre okunamaz.
- Şifre özeti ayarlanmamışsa panele kimse giriş yapamaz (güvenli varsayılan).

### Büro paneli şifresi belirleme (yayından önce)

1. Güçlü bir şifre seçin (en az 12 karakter; bir parola cümlesi önerilir).
2. Özetini üretin; şifre yazılırken ekranda görünmez:
   ```
   dotnet run --project src/MizanHukuk.Web -- hash-password
   ```
3. Çıkan `AQAAAA...` ile başlayan metni sunucuda **ortam değişkeni** olarak girin:
   `Admin__PasswordHash=AQAAAA...`
   (İsterseniz kullanıcı adını da değiştirin: `Admin__Username=buro`)
4. Şifreyi unutursanız 2. adımı tekrarlayıp yeni özeti girmeniz yeterlidir.

Panel güvenliği: oturum çerezi JavaScript'e kapalı (HttpOnly), yalnızca HTTPS'te gönderilir, başka sitelerden gelen isteklerde kullanılmaz (SameSite=Strict); 2 saat işlem yapılmazsa, işlem yapılsa bile en geç 12 saatte oturum kapanır; şifre veya 2FA anahtarı değiştirildiğinde açık oturumların tümü (çalınmış bir çerez dahil) geçersiz olur; IP başına 15 dakikada 5 giriş ve 5 doğrulama kodu denemesi, ayrıca IP'den bağımsız olarak 15 dakikada 10 hatalı kodda doğrulama kilitlenir; tüm giriş denemeleri ve durum değişiklikleri loga yazılır; panel sayfaları önbelleğe alınmaz ve arama motorlarına kapalıdır.

### İki aşamalı doğrulama (önerilir)

Açıkken girişte şifreden sonra telefondaki doğrulama uygulamasının (Google Authenticator, Microsoft Authenticator vb.) 6 haneli kodu istenir. Şifre ele geçse bile telefon olmadan panele girilemez. Her kod 30 saniye geçerlidir ve yalnızca bir kez kullanılabilir.

**Kurulum:**

1. Telefona Google Authenticator veya Microsoft Authenticator uygulamasını kurun.
2. Visual Studio'da *Görünüm → Terminal* açıp çalıştırın:
   ```
   dotnet run --project src/MizanHukuk.Web -- setup-2fa admin
   ```
3. Açılan QR kodu uygulamayla okutun (uygulamada **+** → *QR kodu tara*). Okunmazsa terminaldeki 32 harfli anahtarı *Kurulum anahtarı gir* ile yazın.
4. Uygulamada beliren 6 haneli kodu terminale yazın. Kod doğruysa komut size `Admin:TotpSecret` değerini verir; QR kod resmi otomatik silinir.
5. Bu değeri bilgisayarınızda `appsettings.Development.json` → `Admin` → `TotpSecret` alanına, yayında **`Admin__TotpSecret`** ortam değişkenine yazın. Site yeniden başlatıldığında iki aşamalı doğrulama açılır.

`TotpSecret` boşsa yalnızca şifre sorulur; yayında bu durumda açılışta uyarı loglanır. Hatalı bir değer yazılırsa güvenlik için panele giriş tamamen kapanır ve sebebi loglanır.

**Telefonu kaybettim / değiştirdim:** Sunucuya (hosting paneline) erişimi olan kişi `setup-2fa` komutunu yeniden çalıştırıp yeni telefona kurar ve `Admin__TotpSecret` değerini yenisiyle değiştirir. Eski telefondaki kodlar o anda geçersiz olur. Yeni telefona geçmeden önce eski telefondaki hesabı silmeyin.

## E-posta bildirimleri

| Ne zaman | Kime | İçerik |
|---|---|---|
| Yeni randevu talebi | Büroya | Talep ayrıntıları ("Yanıtla" doğrudan danışana gider) |
| Yeni randevu talebi | Danışana | "Talebiniz alındı", referans kodu |
| Panelde **Onaylandı** seçilince | Danışana | Tarih/saat ve görüşme şekline göre bilgi: büro adresi (yoksa "ayrıca bildirilecek"), video bağlantısının ayrıca geleceği ya da hangi numaradan aranacağı; hazırlanacak belgeler |
| Panelde **İptal edildi** seçilince | Danışana | İptal bildirimi ve yeni randevu için iletişim bilgisi |

Aynı durum ikinci kez kaydedilirse e-posta tekrar gitmez; "Onay bekliyor"a geri almak e-posta göndermez. E-posta gönderilemezse durum yine kaydedilir ve panel, danışanın telefonla bilgilendirilmesi için uyarı gösterir. Metinler: `Notifications/AppointmentEmailNotifier.cs`.

`appsettings.json` → `Smtp` bölümünü doldurun; şifreyi yine ortam değişkeni (`Smtp__Password`) veya user-secrets ile verin.

| Ayar | Örnek |
|---|---|
| `Host` / `Port` | Gmail: `smtp.gmail.com` / `587` · Yandex: `smtp.yandex.com.tr` / `465` · Outlook.com: `smtp-mail.outlook.com` / `587` · Microsoft 365: `smtp.office365.com` / `587` |
| `Username` / `Password` | E-posta adresi ve **uygulama şifresi** (Gmail'de normal şifre çalışmaz) |
| `FromAddress` / `FromName` | `bilgi@buronuz.com` / `Örnek Hukuk Bürosu` |

> **Outlook.com notu:** Microsoft, kişisel Outlook.com hesaplarında SMTP için kullanıcı adı + şifreyle girişi kaldırma sürecinde. Bu hesapla gönderim çalışmazsa Brevo, SendGrid gibi bir e-posta gönderim servisi ya da alan adınıza ait bir e-posta hesabı (ör. `bilgi@alanadiniz.com`) kullanın.

Bildirimlerin gideceği adres `Firm:NotificationEmail`'dir; boşsa `Firm:Email` kullanılır.
`Host` boşken e-posta gönderilmez, yalnızca loglanır. Gönderim hatası randevuyu bozmaz, loga yazılır.

## Ziyaret istatistikleri (Plausible veya Umami)

Çerez kullanmayan, kişisel veri saklamayan bir istatistik hizmeti desteklenir; bu yüzden çerez onay banner'ı gerekmez. `appsettings.json` → `Analytics`:

| Hizmet | Ayar | Not |
|---|---|---|
| **Umami Cloud** | `"Provider": "Umami"`, `"SiteId": "<Website ID>"` | Ücretsiz planı var. [cloud.umami.is](https://cloud.umami.is) → *Add website* → çıkan **Website ID**. |
| **Plausible** | `"Provider": "Plausible"`, `"SiteId": "example.com"` | Ücretli, sunucuları AB'de. [plausible.io](https://plausible.io) → siteyi ekleyin; SiteId alan adınızdır. |
| **Kendi sunucunuzdaki Umami** | `"Provider": "Umami"`, `"SiteId": "..."`, `"ScriptUrl": "https://istatistik.alanadiniz.com/script.js"` | Veriler yurt dışına hiç çıkmaz. |

- `SiteId` boşken (veya `"Provider": "None"`) sayfaya hiçbir dış betik eklenmez.
- Açıldığında İçerik Güvenliği Politikası yalnızca seçilen hizmetin adreslerine izin verecek şekilde kendiliğinden güncellenir; KVKK metnine de "Ziyaret istatistikleri" paragrafı kendiliğinden eklenir.
- Büro paneli sayfaları hiçbir zaman ölçülmez.
- **Randevu dönüşümünü** görmek için hizmetin panelinde `/Randevu/Onay` sayfasını hedef (goal) olarak tanımlayın: bu sayfayı görenler randevu talebini tamamlamış kişilerdir.

## Kötüye kullanıma karşı koruma

- **İstek sınırı:** aynı IP adresinden randevu formu 10 dakikada en fazla 5, panel girişi 15 dakikada en fazla 5 kez, müsaitlik API'si dakikada 60 kez çağrılabilir (`Security/FormRateLimiting.cs`). Sınır adrese değil hedef sayfaya göre uygulanır; `/Index` gibi farklı yazımlarla aşılamaz.
  Site Cloudflare, IIS ARR veya nginx gibi bir vekil sunucunun arkasındaysa gerçek IP'yi görmek için `app.UseForwardedHeaders()` eklenmeli ve **yalnızca o vekil sunucunun IP'si** güvenilir (`KnownProxies`) olarak tanımlanmalıdır; aksi hâlde sınır sahte başlıklarla aşılabilir.
- **Bot tuzağı:** formda gerçek kullanıcıların görmediği bir alan vardır; dolu gelirse gönderim sessizce yok sayılır.
- **CSRF koruması:** tüm formlarda ASP.NET Core'un anti-forgery jetonu otomatik olarak kullanılır.
- **Girdi doğrulama:** tüm alanlar sunucuda kontrol edilir (izin verilen konu ve görüşme şekli, en fazla uzunluklar). Ziyaretçi metni sayfada her zaman kodlanarak gösterilir (XSS'e karşı).
- **Güvenlik başlıkları** (`Security/SecurityHeaders.cs`): İçerik Güvenliği Politikası (yalnızca kendi dosyalarımız; satır içi betik yasak), `X-Frame-Options: DENY` (site başka sitelerde çerçeve içine alınamaz), `nosniff`, `Referrer-Policy`, `Permissions-Policy`. Sunucu yazılımı `Server` başlığında ilan edilmez.
- **Loglarda kişisel veri yok:** e-posta adresleri maskelenir (`a***@example.com`).

## KVKK aydınlatma metni

`/kvkk-aydinlatma-metni` adresinde (`Pages/Kvkk.cshtml`). Veri sorumlusu (`Firm:DataControllerName`), e-posta ve saklama süresi (`Booking:RetentionMonths`, varsayılan 12 ay) ayar dosyasından gelir.

- **Saklama süresi gerçekten uygulanır:** `AppointmentRetentionWorker` site açıldığında ve her gün bir kez, randevu tarihinin üzerinden bu süre geçen kayıtları kalıcı olarak siler.
- Hosting firması veya e-posta servisi değişirse metindeki "5. Aktarım" bölümü güncellenmelidir.

## Sık yapılan değişiklikler

| Ne değişecek | Nerede |
|---|---|
| Büro adı (sayfa başlıkları, logo: `BrandName`/`BrandTagline`), telefon, e-posta, adres | `src/MizanHukuk.Web/appsettings.json` → `Firm` |
| Görüşme süresi, çalışma saatleri, öğle arası, tatiller | `appsettings.json` → `Booking` |
| Çalışma alanları (kartlar ve formdaki konular) | `appsettings.json` → `PracticeAreas` |
| Renkler, yazı tipleri | `src/MizanHukuk.Web/wwwroot/css/tokens.css` |
| Sayfa metinleri | `src/MizanHukuk.Web/Pages/Shared/_Home*.cshtml` |
| Görüşme şekli ve durum adları | `src/MizanHukuk.Web/Presentation/Labels.cs` |
| Favicon, ana ekran simgesi, paylaşım görseli | `powershell -ExecutionPolicy Bypass -File tools\generate-brand-images.ps1` (favicon.svg elle) |
| Sayfa başlığı ve açıklaması (SEO) | Her sayfada `ViewData.SetMetadata(...)`; varsayılanlar `Presentation/PageMetadata.cs` |
| Arama motoru haritası | `Endpoints/SeoEndpoints.cs` (yeni bir herkese açık sayfa eklenince listeye ekleyin) |

Örnek: öğle arası eklemek için `"Breaks": [ { "From": "12:30", "To": "13:30" } ]`.

## Yayına alma kontrol listesi

| | Ne | Nasıl |
|---|---|---|
| ☐ | Panel şifresi | `Admin__PasswordHash` ortam değişkeni (yukarıdaki adımlar) |
| ☐ | İki aşamalı doğrulama | `Admin__TotpSecret` ortam değişkeni (`setup-2fa` komutu). **Zorunludur** (`Admin:RequireTwoFactor=true`): anahtar yoksa panele hiç giriş yapılamaz |
| ☐ | Sitenin adresi | `Firm__WebsiteUrl=https://alanadiniz.com` (sitemap, canonical ve paylaşım görseli bağlantıları için) |
| ☐ | Google'a bildir | Yayından sonra Google Search Console'a siteyi ekleyip `/sitemap.xml` adresini gönderin |
| ☐ | Alan adını kısıtla | `AllowedHosts` = `alanadiniz.com;www.alanadiniz.com` (ortam değişkeni: `AllowedHosts=...`) |
| ☐ | HTTPS | Hosting'de SSL sertifikası açık olmalı; site HTTP'yi otomatik HTTPS'e yönlendirir ve HSTS gönderir |
| ☐ | Şifreleme anahtarları | `DataProtection__KeysPath` = sitenin dışında, yazılabilir bir klasör (ör. `C:\MizanHukuk\keys`). Ayarlanmazsa bazı hosting'lerde sunucu her yeniden başladığında panel oturumları ve açık formlar geçersiz olur |
| ☐ | Veritabanı yeri | `ConnectionStrings__Default` = `Data Source=C:\MizanHukuk\data\mizanhukuk.db` gibi web kökü dışında bir yol; bu klasör düzenli yedeklenmeli |
| ☐ | Yedekleme | Site her 24 saatte veritabanının yedeğini veritabanının yanındaki `backups` klasörüne alır, 14 günden eskileri siler (`Backup__KeepDays`). Hosting yedek almadığı için **ayda bir** en son yedeği Plesk dosya yöneticisinden indirip şifreli bir klasörde saklayın |
| ☐ | Ortam | `ASPNETCORE_ENVIRONMENT=Production` (varsayılan). `appsettings.Development.json` ve yerel `.db` dosyaları yayın paketine hiç kopyalanmaz |
| ☐ | Vekil sunucu (yalnızca varsa) | Site nginx/Cloudflare gibi bir vekilin arkasındaysa vekilin IP'si: `ForwardedHeaders__KnownProxies__0=10.0.0.1`. IIS/Plesk'te gerekmez. Yanlış ayar hız sınırlarını bozar |
| ☐ | .NET güncellemeleri | Hosting'deki .NET 10 çalışma ortamı aylık güvenlik yamalarıyla güncel tutulmalı (self-contained yayında siteyi her ay yeniden derleyip yükleyin) |
| ☐ | SMTP | `Smtp__Host`, `Smtp__Username`, `Smtp__Password`, `Smtp__FromAddress` |
| ☐ | KVKK metni | Hukuki kontrol yapıldı mı? |
| ☐ | Paket taraması | `dotnet list package --vulnerable --include-transitive` temiz mi? |

## Veritabanı şeması (migration'lar)

Site açılırken veritabanı yoksa oluşturulur, varsa bekleyen şema değişiklikleri **kayıtlara dokunmadan** uygulanır (`Infrastructure/Persistence/DatabaseInitializer.cs`). Migration dosyaları `src/MizanHukuk.Infrastructure/Persistence/Migrations` klasöründedir.

Bir varlığa yeni alan ekledikten sonra yeni bir migration oluşturun (EF aracı projeye yerel olarak kuruludur, `dotnet-tools.json`):

```
dotnet tool restore
dotnet ef migrations add AlanAdiEklendi --project src/MizanHukuk.Infrastructure --startup-project src/MizanHukuk.Web --output-dir Persistence/Migrations
```

Site bir sonraki açılışta değişikliği kendisi uygular.

## Yayına alma notları

- Proje .NET 10 (uzun süreli destek, Kasım 2028'e kadar) hedefler. Sunucuda **ASP.NET Core 10 Runtime** (veya Hosting Bundle) kurulu olmalıdır.
- Paketlerde bilinen güvenlik açığı olup olmadığını düzenli kontrol edin: `dotnet list package --vulnerable --include-transitive`
- Yazı tipleri (Marcellus, Figtree) `wwwroot/fonts` klasöründen yüklenir; Google'a istek gitmez. Lisansları (SIL OFL 1.1) aynı klasördedir.
- **Resmî tatiller** `appsettings.json` → `Booking:ClosedDays` / `HalfDays` içinde 2027 sonuna kadar tanımlıdır. Dini bayram tarihleri her yıl değiştiği için her yılın sonunda bir sonraki yılın tarihleri Diyanet takvimine göre eklenmelidir. İdari izin (bayram tatilinin uzatılması) kararı çıkarsa o günler de eklenmelidir.
- Çok sayıda eşzamanlı kullanıcı beklerseniz SQLite yerine SQL Server veya PostgreSQL kullanın; yalnızca `Infrastructure/DependencyInjection.cs` ve bağlantı dizesi değişir.
