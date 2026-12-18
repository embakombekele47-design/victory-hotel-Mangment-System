using System.Text.Json;

namespace VictoryHotelManagementSystem.Helpers
{
    public static class AppConfig
    {
        public static string ConnectionString { get; }

        static AppConfig()
        {
            string path = Path.Combine(AppContext.BaseDirectory, "appsettings.json");

            if (!File.Exists(path))
                throw new FileNotFoundException(
                    "appsettings.json was not found. Set 'Copy to Output Directory' to 'Copy if newer'.",
                    path);

            using JsonDocument doc = JsonDocument.Parse(File.ReadAllText(path));

            string? cs = doc.RootElement
                            .GetProperty("ConnectionStrings")
                            .GetProperty("VictoryHotelDB")
                            .GetString();

            if (string.IsNullOrWhiteSpace(cs))
                throw new InvalidOperationException("Connection string 'VictoryHotelDB' is empty.");

            ConnectionString = cs;
        }
    }
}