using System.Text.Json;

namespace VyshBuild.Contracts;

// Каждый процесс создаёт экземпляр только для собственного тома.
public sealed class LocalRecords<T> where T : class
{
    private readonly string directory;
    public LocalRecords(string directory)
    {
        this.directory = Directory.CreateDirectory(directory).FullName;
    }

    public T? Find(Guid id)
    {
        var path = Path.Combine(directory, id.ToString("N") + ".json");
        return File.Exists(path) ? Read(path) : null;
    }

    public T Add(Guid id, T value)
    {
        var target = Path.Combine(directory, id.ToString("N") + ".json");
        var temp = Path.Combine(directory, Guid.NewGuid().ToString("N") + ".tmp");
        try
        {
            File.WriteAllText(temp, JsonSerializer.Serialize(value));
            try { File.Move(temp, target); }
            catch (IOException) when (File.Exists(target)) { return Read(target); }
            return value;
        }
        finally { File.Delete(temp); }
    }

    public IEnumerable<T> All() => Directory.EnumerateFiles(directory, "*.json").Select(Read);
    private static T Read(string path) =>
        JsonSerializer.Deserialize<T>(File.ReadAllText(path)) ?? throw new InvalidDataException(path);
}
