using System.Text.Json;

namespace PharmacyApp.Services
{
    public class JsonFileRepository<T>
    {
        private readonly string _filePath;
        private readonly object _lock = new();
        private static readonly JsonSerializerOptions SerializerOptions = new()
        {
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };

        public JsonFileRepository(string filePath)
        {
            _filePath = filePath;

            var dir = Path.GetDirectoryName(_filePath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            if (!File.Exists(_filePath))
            {
                File.WriteAllText(_filePath, "[]");
            }
        }

        public List<T> GetAll()
        {
            lock (_lock)
            {
                var json = File.ReadAllText(_filePath);
                if (string.IsNullOrWhiteSpace(json))
                {
                    return new List<T>();
                }
                return JsonSerializer.Deserialize<List<T>>(json, SerializerOptions) ?? new List<T>();
            }

        }

        public void SaveAll(List<T> items)
        {
            lock (_lock)
            {
                var json = JsonSerializer.Serialize(items, SerializerOptions);
                File.WriteAllText(_filePath, json);
            }
        }

        
        /// Loads the list, lets the caller mutate it, then persists the result.
        /// Keeps every read-modify-write inside a single lock to avoid race conditions.       
        public TResult Update<TResult>(Func<List<T>, TResult> mutate)
        {
            lock (_lock)
            {
                var json = File.ReadAllText(_filePath);
                var items = string.IsNullOrWhiteSpace(json)
                    ? new List<T>()
                    : JsonSerializer.Deserialize<List<T>>(json, SerializerOptions) ?? new List<T>();

                var result = mutate(items);

                var newJson = JsonSerializer.Serialize(items, SerializerOptions);
                File.WriteAllText(_filePath, newJson);

                return result;
            }
        }
    }
}
