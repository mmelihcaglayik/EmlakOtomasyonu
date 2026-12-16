using Microsoft.Extensions.Configuration;

namespace EmlakOtomasyonu.Services
{
    /// <summary>
    /// appsettings.json dosyasından uygulama ayarlarını güvenli şekilde okuyan yardımcı sınıf.
    /// </summary>
    public static class AppConfig
    {
        public const string DefaultSqliteConnection = "Data Source=emlak_otomasyonu.db";

        private static readonly Lazy<IConfigurationRoot> _configuration = new(BuildConfiguration);

        private static IConfigurationRoot BuildConfiguration()
        {
            return new ConfigurationBuilder()
                .SetBasePath(AppContext.BaseDirectory)
                .AddJsonFile("appsettings.json", optional: true, reloadOnChange: true)
                .Build();
        }

        /// <summary>
        /// Veritabanı bağlantı dizesini döndürür. Ayar dosyası yoksa veya boşsa varsayılan yerel SQLite bağlantısını kullanır.
        /// </summary>
        public static string GetConnectionString(string name = "DefaultConnection")
        {
            try
            {
                string? connectionString = _configuration.Value.GetConnectionString(name);
                return string.IsNullOrWhiteSpace(connectionString)
                    ? DefaultSqliteConnection
                    : connectionString.Trim();
            }
            catch
            {
                return DefaultSqliteConnection;
            }
        }

        /// <summary>
        /// Gemini API anahtarını döndürür. Tanımlı değilse boş metin döner.
        /// </summary>
        public static string GetGeminiApiKey()
        {
            try
            {
                return _configuration.Value["GeminiApiKey"]?.Trim() ?? string.Empty;
            }
            catch
            {
                return string.Empty;
            }
        }
    }
}
