using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace CanAnalizer.Extentions
{
    public static class DBExtentions
    {
        public static void SaveToFile<T>(this T parameters, string path = "ParameterDefinitions.json")
        {
            var options = new JsonSerializerOptions
            {
                WriteIndented = true,
                Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
                DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
            };

            var content = JsonSerializer.Serialize(parameters);
            File.WriteAllText(path, content, Encoding.UTF8);
        }

        public static void ReadFromFile<T>(this T parameters, string path = "ParameterDefinitions.json") where T : class, new()
        {
            if (!File.Exists(path))
            {
                Console.WriteLine("No parameter file. Empty BD");
                parameters = new T();
                return;
            }
            string json = File.ReadAllText(path);
            var options = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true,
                Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
            };

            parameters = JsonSerializer.Deserialize<T>(json, options)
                   ?? new T();
        }
    }
}
