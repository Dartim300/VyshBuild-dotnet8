using System.IO.Compression;
using VyshBuild.Analysis;
using Xunit;

namespace VyshBuild.Tests;

public sealed class BuildRulesTests
{
    [Theory]
    [InlineData("main.cs", "class A {}", true)]
    [InlineData("main.cs", "", false)]
    [InlineData("README.md", "описание", false)]
    [InlineData("broken.zip", "ошибка", false)]
    public void InspectsSingleFile(string name, string content, bool expected)
    {
        var checks = BuildRules.Inspect(name, System.Text.Encoding.UTF8.GetBytes(content));
        Assert.Equal(expected, checks.All(check => check.Passed));
    }

    [Theory]
    [InlineData("src/App.csproj", "src/Program.cs", true)]
    [InlineData("App.csproj", "README.md", false)]
    [InlineData("go.mod", "main.go", true)]
    [InlineData("src/main.py", "README.md", true)]
    [InlineData("pom.xml", "Main.java", true)]
    public void RecognizesArchiveStructure(string first, string second, bool expected)
    {
        using var stream = new MemoryStream();
        using (var archive = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
            foreach (var name in new[] {first, second})
            {
                using var writer = new StreamWriter(archive.CreateEntry(name).Open());
                writer.Write("example");
            }
        Assert.Equal(expected, BuildRules.Inspect("submission.ZIP", stream.ToArray()).All(c => c.Passed));
    }
}
