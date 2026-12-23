using System.Diagnostics;
using System.Text;
using QRCoder;

namespace MizanHukuk.Web.Security;

/// <summary>
/// İki aşamalı doğrulamayı kurar; site başlatılmaz.
/// Kullanım:  dotnet run --project src/MizanHukuk.Web -- setup-2fa
///
/// 1) Yeni bir gizli anahtar üretir ve QR kod resmi olarak açar (resim komut bitince silinir).
/// 2) Telefondaki doğrulama uygulamasıyla okutulduktan sonra uygulamadaki kodu ister; kurulumun doğru olduğunu doğrular.
/// 3) Ayar dosyasına (veya hosting'e) yazılacak Admin:TotpSecret değerini verir.
/// </summary>
public static class SetupTwoFactorCommand
{
    public const string Name = "setup-2fa";
    private const string Issuer = "Büro Paneli";
    private const int MaxAttempts = 3;

    public static bool IsRequested(string[] args) => args.Length > 0 && args[0] == Name;

    public static int Run(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;
        var account = args.Length > 1 ? args[1] : "admin";
        var secret = Totp.GenerateSecret();
        var base32 = Totp.ToBase32(secret);

        // QR kod geçici bir resim dosyası olarak açılır (terminal renklerinden bağımsız, her uygulama okur).
        // İçinde gizli anahtar olduğu için komut biterken dosya silinir.
        var qrImagePath = WriteQrImage(Totp.ProvisioningUri(secret, Issuer, account));
        try
        {
            Console.WriteLine();
            Console.WriteLine("1) Telefonunuzda Google Authenticator veya Microsoft Authenticator uygulamasını açın,");
            Console.WriteLine("   \"+\" / \"Hesap ekle\" deyip ekranda açılan QR kodu okutun.");
            Console.WriteLine(TryOpen(qrImagePath)
                ? "   (QR kod resmi açıldı.)"
                : $"   (QR kod resmini şu dosyadan açın: {qrImagePath})");
            Console.WriteLine();
            Console.WriteLine("   QR kod okunmazsa uygulamada \"Kurulum anahtarı gir\" seçeneğini kullanıp şunu yazın:");
            Console.WriteLine($"   {GroupInFours(base32)}");
            Console.WriteLine();
            return VerifyAndPrintSecret(secret, base32);
        }
        finally
        {
            File.Delete(qrImagePath);
        }
    }

    private static int VerifyAndPrintSecret(byte[] secret, string base32)
    {
        for (var attempt = 1; attempt <= MaxAttempts; attempt++)
        {
            Console.Write("2) Uygulamada görünen 6 haneli kodu yazın: ");
            var code = Console.ReadLine()?.TrimStart('﻿');
            if (Totp.TryVerify(secret, code, DateTimeOffset.UtcNow, out _))
            {
                Console.WriteLine();
                Console.WriteLine("   ✓ Kod doğru, kurulum tamam.");
                Console.WriteLine();
                Console.WriteLine("3) Aşağıdaki değeri Admin:TotpSecret olarak kaydedin");
                Console.WriteLine("   (bilgisayarınızda appsettings.Development.json, yayında Admin__TotpSecret ortam değişkeni):");
                Console.WriteLine();
                Console.WriteLine(base32);
                Console.WriteLine();
                Console.WriteLine("   Bu değeri kimseyle paylaşmayın; bilen herkes sizin kodlarınızı üretebilir.");
                return 0;
            }
            Console.WriteLine(attempt < MaxAttempts
                ? "   Kod eşleşmedi. Telefonun saatinin otomatik ayarlı olduğundan emin olup yeni kodu deneyin."
                : "   Kod eşleşmedi. Kurulum iptal edildi; uygulamaya eklediğiniz bu hesabı silip komutu yeniden çalıştırın.");
        }
        return 1;
    }

    private static string WriteQrImage(string text)
    {
        using var generator = new QRCodeGenerator();
        using var data = generator.CreateQrCode(text, QRCodeGenerator.ECCLevel.M);
        var path = Path.Combine(Path.GetTempPath(), $"buro-paneli-2fa-{Guid.NewGuid():N}.png");
        File.WriteAllBytes(path, new PngByteQRCode(data).GetGraphic(pixelsPerModule: 10));
        return path;
    }

    private static bool TryOpen(string path)
    {
        try
        {
            Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
            return true;
        }
        catch (Exception exception) when (exception is System.ComponentModel.Win32Exception or InvalidOperationException or PlatformNotSupportedException)
        {
            return false;
        }
    }

    private static string GroupInFours(string value) =>
        string.Join(' ', Enumerable.Range(0, (value.Length + 3) / 4).Select(i => value.Substring(i * 4, Math.Min(4, value.Length - i * 4))));
}
