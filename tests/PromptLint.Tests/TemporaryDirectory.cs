using System.Text;

namespace PromptLint.Tests;

public sealed class TemporaryDirectory : IDisposable
{
    public string Root { get; } = Path.Combine(Path.GetTempPath(), "prompt-lint-tests", Guid.NewGuid().ToString("N"));
    public TemporaryDirectory() => Directory.CreateDirectory(Root);
    public string Write(string relativePath, string content)
    {
        string path = Path.Combine(Root, relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, content, new UTF8Encoding(false));
        return path;
    }
    public LintContext Context(long maxBytes = 32768) => new(new(Root, maxBytes),
        new InstructionFileFinder().Find(Root).Select(InstructionDocument.Load).ToArray());
    public void Dispose() => Directory.Delete(Root, true);
}
