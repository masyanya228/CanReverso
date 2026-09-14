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

            var content = JsonSerializer.Serialize(parameters, options);
            File.WriteAllText(path, content, Encoding.UTF8);
        }

        public static T ReadFromFile<T>(string path = "ParameterDefinitions.json") where T : class, new()
        {
            if (!File.Exists(path))
            {
                Console.WriteLine("No parameter file. Empty BD");
                return new T();
            }
            string json = File.ReadAllText(path);
            var options = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true,
                Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
            };

            return JsonSerializer.Deserialize<T>(json, options);
        }
    }
}
