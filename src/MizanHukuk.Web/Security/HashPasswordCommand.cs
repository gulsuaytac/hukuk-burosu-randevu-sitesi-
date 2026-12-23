using System.Text;

namespace MizanHukuk.Web.Security;

/// <summary>
/// Büro paneli şifresinin özetini (hash) üretir; site başlatılmaz.
/// Kullanım:  dotnet run --project src/MizanHukuk.Web -- hash-password
/// </summary>
public static class HashPasswordCommand
{
    public const string Name = "hash-password";
    private const int MinLength = 12;

    public static bool IsRequested(string[] args) => args.Length > 0 && args[0] == Name;

    public static int Run()
    {
        var password = ReadSecret("Yeni şifre (en az 12 karakter): ");
        if (password.Length < MinLength)
        {
            Console.Error.WriteLine($"Şifre en az {MinLength} karakter olmalı.");
            return 1;
        }
        if (!Console.IsInputRedirected && ReadSecret("Şifreyi tekrar yazın: ") != password)
        {
            Console.Error.WriteLine("Şifreler eşleşmiyor.");
            return 1;
        }

        Console.WriteLine();
        Console.WriteLine("Şifre özeti (Admin:PasswordHash olarak kaydedin):");
        Console.WriteLine(AdminAuthenticator.HashPassword(password));
        return 0;
    }

    /// <summary>Yazılan karakterleri ekranda göstermeden okur.</summary>
    private static string ReadSecret(string prompt)
    {
        Console.Write(prompt);
        // PowerShell, yönlendirilen metnin başına görünmez bir BOM (﻿) ekleyebilir; şifreye karışmasın.
        if (Console.IsInputRedirected) return (Console.ReadLine() ?? string.Empty).TrimStart('﻿');

        var buffer = new StringBuilder();
        while (true)
        {
            var key = Console.ReadKey(intercept: true);
            if (key.Key == ConsoleKey.Enter) break;
            if (key.Key == ConsoleKey.Backspace) { if (buffer.Length > 0) buffer.Length--; continue; }
            if (!char.IsControl(key.KeyChar)) buffer.Append(key.KeyChar);
        }
        Console.WriteLine();
        return buffer.ToString();
    }
}
