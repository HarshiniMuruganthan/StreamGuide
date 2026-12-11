using System.Text.Json;

namespace StreamGuide.Util
{
    public static class PropertyUtil
    {
        public static string GetConnectionString()
        {
            string filePath = Path.Combine(
                Directory.GetCurrentDirectory(),
                "appsettings.json"
            );

            if (!File.Exists(filePath))
            {
                throw new FileNotFoundException(
                    "appsettings.json file not found."
                );
            }

            string json = File.ReadAllText(filePath);

            using JsonDocument document = JsonDocument.Parse(json);

            return document.RootElement
                .GetProperty("ConnectionStrings")
                .GetProperty("DefaultConnection")
                .GetString()!;
        }
    }
}