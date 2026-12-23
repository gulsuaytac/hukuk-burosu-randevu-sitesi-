using Microsoft.Data.Sqlite;

namespace MizanHukuk.Infrastructure.Persistence;

/// <summary>
/// Ayarlardaki göreli yolları (ör. "App_Data/mizanhukuk.db") sitenin kendi klasörüne göre çözer.
/// IIS'te uygulamanın "çalışma klasörü" site klasörü olmayabilir; göreli bir yol başka bir yere yazılmasın diye.
/// </summary>
public static class SqlitePaths
{
    /// <summary>Veritabanı dosyasının yolunu mutlak yapar ve klasörü yoksa oluşturur.</summary>
    public static string ResolveConnectionString(string connectionString, string contentRoot)
    {
        var builder = new SqliteConnectionStringBuilder(connectionString);
        if (string.IsNullOrWhiteSpace(builder.DataSource) || builder.DataSource == ":memory:") return connectionString;

        builder.DataSource = ResolveDirectoryPath(builder.DataSource, contentRoot, isFile: true);
        return builder.ToString();
    }

    /// <summary>Göreli bir yolu site klasörüne göre mutlak yapar ve (dosyaysa üst) klasörü oluşturur.</summary>
    public static string ResolveDirectoryPath(string path, string contentRoot, bool isFile = false)
    {
        var fullPath = Path.GetFullPath(Path.IsPathRooted(path) ? path : Path.Combine(contentRoot, path));
        Directory.CreateDirectory(isFile ? Path.GetDirectoryName(fullPath)! : fullPath);
        return fullPath;
    }
}
