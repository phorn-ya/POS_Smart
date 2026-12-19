using System.Text.Json;

namespace SmartPOS.Infrastructure.Data;

internal sealed class JsonStateFile<T>(string path, Func<T> createDefault)
{
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };
    private readonly object _gate = new();

    public T Load()
    {
        lock (_gate)
        {
            if (!File.Exists(path)) return createDefault();
            try { return JsonSerializer.Deserialize<T>(File.ReadAllText(path)) ?? createDefault(); }
            catch (JsonException) { return createDefault(); }
        }
    }

    public void Save(T value)
    {
        lock (_gate)
        {
            var directory = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
            var temporaryPath = $"{path}.tmp";
            File.WriteAllText(temporaryPath, JsonSerializer.Serialize(value, Options));
            File.Move(temporaryPath, path, true);
        }
    }
}
