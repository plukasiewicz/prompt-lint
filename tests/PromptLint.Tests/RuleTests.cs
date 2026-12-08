using PromptLint.Rules;

namespace PromptLint.Tests;

public sealed class FileSizeRuleTests
{
    [Theory]
    [InlineData(32767, 0)]
    [InlineData(32768, 0)]
    [InlineData(32769, 1)]
    public void HonorsDefaultByteBoundary(int bytes, int expected)
    {
        using var temp = new TemporaryDirectory();
        temp.Write("AGENTS.md", new string('a', bytes));
        var results = new FileSizeRule().Analyze(temp.Context()).ToArray();
        Assert.Equal(expected, results.Length);
        Assert.All(results, d => { Assert.Equal("PL001", d.Id); Assert.Equal(1, d.Line); });
    }
    [Fact]
    public void CountsUtf8BytesWithCustomLimit()
    {
        using var temp = new TemporaryDirectory();
        temp.Write("AGENTS.md", "ąą");
        Assert.Single(new FileSizeRule().Analyze(temp.Context(3)));
        Assert.Empty(new FileSizeRule().Analyze(temp.Context(4)));
    }
}

public sealed class EmptySectionRuleTests
{
    [Theory]
    [InlineData("# Empty", 1)]
    [InlineData("text\n## Empty\n\n", 2)]
    [InlineData("# Empty\n# Full\ncontent", 1)]
    [InlineData("# Parent\n## Empty", 2)]
    [InlineData("Title\n=====\n", 1)]
    [InlineData("Title\n-----\n", 1)]
    public void ReportsEmptySectionAtHeading(string content, int line)
    {
        using var temp = new TemporaryDirectory();
        temp.Write("AGENTS.md", content);
        var diagnostic = Assert.Single(new EmptySectionRule().Analyze(temp.Context()));
        Assert.Equal(line, diagnostic.Line);
        Assert.Equal("PL002", diagnostic.Id);
    }
    [Theory]
    [InlineData("# Full\ncontent")]
    [InlineData("# Parent\n## Child\ncontent")]
    [InlineData("# Full\n```md\n# Example\n```")]
    [InlineData("~~~\n# Example\n~~~")]
    [InlineData("    # Indented code")]
    [InlineData("# Full\nhttps://example.com/a\n`src/**/*.cs`")]
    [InlineData("Title\n=====\ncontent")]
    [InlineData("#Not a heading")]
    [InlineData("")]
    public void AcceptsContentAndIgnoresCodeHeadings(string content)
    {
        using var temp = new TemporaryDirectory();
        temp.Write("AGENTS.md", content);
        Assert.Empty(new EmptySectionRule().Analyze(temp.Context()));
    }
}

public sealed class MissingPathRuleTests
{
    [Theory]
    [InlineData("AGENTS.md")]
    [InlineData("CLAUDE.md")]
    [InlineData(".github/copilot-instructions.md")]
    [InlineData(".github\\copilot-instructions.md")]
    public void IgnoresBareNamesOfOptionalInstructionFiles(string target)
    {
        using var temp = new TemporaryDirectory();
        temp.Write("nested/AGENTS.md", $"Obsługiwany plik: `{target}`.");
        Assert.Empty(new MissingPathRule().Analyze(temp.Context()));
    }
    [Theory]
    [InlineData("[Instrukcje](CLAUDE.md)")]
    [InlineData("[Instrukcje](.github/copilot-instructions.md)")]
    [InlineData("`subdirectory/AGENTS.md`")]
    public void StillChecksExplicitInstructionLinksAndConcretePaths(string content)
    {
        using var temp = new TemporaryDirectory();
        temp.Write("AGENTS.md", content);
        Assert.Single(new MissingPathRule().Analyze(temp.Context()));
    }
    [Theory]
    [InlineData("`src/missing.cs`")]
    [InlineData("`README.md`")]
    [InlineData("`src\\missing.cs`")]
    [InlineData("[missing](src/missing.cs)")]
    [InlineData("[missing](LICENSE)")]
    [InlineData("![image](missing.png)")]
    [InlineData("[missing](<missing file.md>)")]
    [InlineData("[missing](missing(file).md)")]
    [InlineData("[missing](missing.md \"Title\")")]
    public void ReportsMissingLocalTargets(string content)
    {
        using var temp = new TemporaryDirectory();
        string file = temp.Write("AGENTS.md", "Intro\n" + content);
        var diagnostic = Assert.Single(new MissingPathRule().Analyze(temp.Context()));
        Assert.Equal("PL003", diagnostic.Id);
        Assert.Equal(2, diagnostic.Line);
        Assert.Equal(file, diagnostic.File);
    }
    [Theory]
    [InlineData("`https://example.com/file.md`")]
    [InlineData("[web](https://example.com/file.md)")]
    [InlineData("[mail](mailto:user@example.com)")]
    [InlineData("[web](//example.com/file.md)")]
    [InlineData("`src/**/*.cs`")]
    [InlineData("[glob](src/*.cs)")]
    [InlineData("`src/file?.cs`")]
    [InlineData("`src/[ab].cs`")]
    [InlineData("`src/{a,b}.cs`")]
    [InlineData("[section](#heading)")]
    [InlineData("`LintRunner`")]
    [InlineData("`dotnet build src/app.csproj`")]
    [InlineData("```md\n`missing.md`\n[missing](missing.md)\n```")]
    [InlineData("    `missing.md`")]
    [InlineData("\\`missing.md\\`")]
    public void IgnoresNonPathsAndExamples(string content)
    {
        using var temp = new TemporaryDirectory();
        temp.Write("AGENTS.md", content);
        Assert.Empty(new MissingPathRule().Analyze(temp.Context()));
    }
    [Fact]
    public void ResolvesRelativeToDocumentAndAcceptsDirectoriesEncodedLinksAndAnchors()
    {
        using var temp = new TemporaryDirectory();
        temp.Write("docs/file name.md", "content");
        temp.Write("docs/file.md", "content");
        temp.Write("docs/AGENTS.md", "`file.md`\n[ok](file.md#section)\n[ok](file%20name.md)\n[ok](<file name.md>)\n`../docs`\n[ok](../docs)");
        Assert.Empty(new MissingPathRule().Analyze(temp.Context()));
    }
    [Fact]
    public void RecognizesReferenceLinksAndReportsSourceLines()
    {
        using var temp = new TemporaryDirectory();
        temp.Write("AGENTS.md", "[example][target]\n\n[target]: missing.md");
        Assert.Equal(new[] { 1, 3 }, new MissingPathRule().Analyze(temp.Context()).Select(d => d.Line));
    }
    [Fact]
    public void AcceptsExistingReferenceLink()
    {
        using var temp = new TemporaryDirectory();
        temp.Write("file.md", "content");
        temp.Write("AGENTS.md", "[target][]\n[target]\n[target]: file.md");
        Assert.Empty(new MissingPathRule().Analyze(temp.Context()));
    }
    [Fact]
    public void ChecksAbsolutePaths()
    {
        using var temp = new TemporaryDirectory();
        string existing = temp.Write("file.md", "content");
        temp.Write("AGENTS.md", $"`{existing}`\n`{Path.Combine(temp.Root, "missing.md")}`");
        Assert.Equal(2, Assert.Single(new MissingPathRule().Analyze(temp.Context())).Line);
    }
}

public sealed class ConflictingTestFrameworksRuleTests
{
    [Theory]
    [InlineData("xUnit", "NUnit")]
    [InlineData("NUnit", "MSTest")]
    [InlineData("MSTest", "TUnit")]
    [InlineData("TUnit", "xUnit")]
    public void ReportsConflictsAcrossFiles(string first, string second)
    {
        using var temp = new TemporaryDirectory();
        temp.Write("AGENTS.md", "Intro\nUse " + first);
        temp.Write("CLAUDE.md", "Use " + second);
        var diagnostics = new ConflictingTestFrameworksRule().Analyze(temp.Context()).ToArray();
        Assert.Equal(2, diagnostics.Length);
        Assert.All(diagnostics, d => Assert.Equal("PL004", d.Id));
        Assert.Equal(2, diagnostics[0].Line);
        Assert.Contains("CLAUDE.md:1", diagnostics[0].Message);
    }
    [Theory]
    [InlineData("xUnit", "XUNIT")]
    [InlineData("plain text", "plain text")]
    [InlineData("xUnit NUnit MSTest TUnit", "plain text")]
    [InlineData("MyxUnitAdapter", "NUnit")]
    [InlineData("https://example.com/a", "src/**/*.cs")]
    public void AcceptsNonConflictingFiles(string first, string second)
    {
        using var temp = new TemporaryDirectory();
        temp.Write("AGENTS.md", first);
        temp.Write("CLAUDE.md", second);
        Assert.Empty(new ConflictingTestFrameworksRule().Analyze(temp.Context()));
    }
}
