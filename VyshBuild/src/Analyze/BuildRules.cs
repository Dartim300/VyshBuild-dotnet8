using System.IO.Compression;
using VyshBuild.Contracts;

namespace VyshBuild.Analysis;

public static class BuildRules
{
    public static List<Check> Inspect(string fileName, byte[] bytes)
    {
        var checks = new List<Check> { new("Размер", bytes.Length > 0, $"{bytes.Length} байт") };
        if (bytes.Length == 0) return checks;
        var extension = Path.GetExtension(fileName).ToLowerInvariant();
        if (extension != ".zip")
        {
            checks.Add(new("Исходный файл", extension is ".cs" or ".py" or ".java" or ".go",
                $"Расширение файла: {extension}"));
            return checks;
        }
        try
        {
            using var archive = new ZipArchive(new MemoryStream(bytes));
            var names = archive.Entries.Where(e => e.Length > 0 && e.Name.Length > 0)
                .Select(e => e.Name.ToLowerInvariant()).ToHashSet();
            var extensions = names.Select(n => Path.GetExtension(n)).ToHashSet();
            var languages = new List<string>();
            if (extensions.Contains(".csproj") && extensions.Contains(".cs")) languages.Add(".NET");
            if (names.Overlaps(["main.py", "app.py", "__main__.py"])) languages.Add("Python");
            if (names.Contains("go.mod") && names.Contains("main.go")) languages.Add("Go");
            if (extensions.Contains(".java") && names.Overlaps(["pom.xml", "build.gradle", "build.gradle.kts"]))
                languages.Add("Java");
            checks.Add(new("Структура проекта", languages.Count > 0,
                languages.Count > 0 ? string.Join(", ", languages) : "Признаки поддерживаемого проекта отсутствуют"));
        }
        catch (InvalidDataException)
        {
            checks.Add(new("Каталог ZIP", false, "Не удалось прочитать структуру архива"));
        }
        return checks;
    }
}
