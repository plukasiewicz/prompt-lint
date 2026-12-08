namespace PromptLint.Tests;

public sealed class ApplicationTests
{
    [Fact]
    public void FindsOnlyInstructionFilesIncludingHiddenGithubDirectory()
    {
        using var temp = new TemporaryDirectory();
        string[] wanted = ["AGENTS.md", "nested/CLAUDE.md", ".github/copilot-instructions.md", "nested/.github/copilot-instructions.md"];
        foreach (string file in wanted) temp.Write(file, "content");
        foreach (string file in new[] { "README.md", "copilot-instructions.md", "other/copilot-instructions.md", "CLAUDE.md.bak" }) temp.Write(file, "content");
        Assert.Equal(wanted.Select(p => Path.GetFullPath(Path.Combine(temp.Root, p))).Order(StringComparer.Ordinal),
            new InstructionFileFinder().Find(temp.Root));
    }
    [Fact]
    public void ParsesDirectoryAndLimitInEitherOrder()
    {
        using var temp = new TemporaryDirectory();
        Assert.Equal(32768, CliParser.Parse([temp.Root]).MaxBytes);
        Assert.Equal(new CliOptions(temp.Root, 123), CliParser.Parse([temp.Root, "--max-bytes", "123"]));
        Assert.Equal(new CliOptions(temp.Root, 123), CliParser.Parse(["--max-bytes", "123", temp.Root]));
    }
    [Theory]
    [InlineData("0")]
    [InlineData("-1")]
    [InlineData("abc")]
    [InlineData("1.5")]
    [InlineData("9223372036854775808")]
    public void RejectsInvalidLimits(string value)
    {
        using var temp = new TemporaryDirectory();
        Assert.Throws<ArgumentException>(() => CliParser.Parse([temp.Root, "--max-bytes", value]));
    }
    [Fact]
    public void RejectsMissingDuplicateAndUnknownArguments()
    {
        using var temp = new TemporaryDirectory();
        string[][] cases = [[], [temp.Root, "--max-bytes"], [temp.Root, "--unknown"],
            [temp.Root, temp.Root], [temp.Root, "--max-bytes", "1", "--max-bytes", "2"],
            [Path.Combine(temp.Root, "missing")]];
        foreach (var args in cases) Assert.Throws<ArgumentException>(() => CliParser.Parse(args));
    }
    [Fact]
    public void FormatsDiagnosticWithoutChangingContract()
    {
        Assert.Equal("AGENTS.md:3: błąd PL002 Pusta sekcja.",
            DiagnosticFormatter.Format(new("AGENTS.md", 3, DiagnosticSeverity.Error, "PL002", "Pusta sekcja.")));
    }
    [Fact]
    public void ReturnsOneWithOrderedDiagnosticsAndEmptyStderr()
    {
        using var temp = new TemporaryDirectory();
        string file = temp.Write("AGENTS.md", "# Empty\n# Next\n`missing.cs`\nxUnit");
        temp.Write("CLAUDE.md", "NUnit");
        using var output = new StringWriter();
        using var error = new StringWriter();
        Assert.Equal(1, CliApplication.Run([temp.Root, "--max-bytes", "1"], output, error));
        Assert.Equal("", error.ToString());
        string[] lines = output.ToString().Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(6, lines.Length);
        Assert.StartsWith($"{file}:1: błąd PL001 ", lines[0]);
        Assert.StartsWith($"{file}:1: błąd PL002 ", lines[1]);
        Assert.StartsWith($"{file}:3: błąd PL003 ", lines[2]);
        Assert.StartsWith($"{file}:4: błąd PL004 ", lines[3]);
    }
    [Fact]
    public void CleanAndEmptyDirectoriesReturnZero()
    {
        using var temp = new TemporaryDirectory();
        using var output = new StringWriter();
        using var error = new StringWriter();
        Assert.Equal(0, CliApplication.Run([temp.Root], output, error));
        temp.Write("AGENTS.md", "# Tests\nUse xUnit.\n[Self](AGENTS.md)");
        Assert.Equal(0, CliApplication.Run([temp.Root], output, error));
        Assert.Equal("", output.ToString());
        Assert.Equal("", error.ToString());
    }
    [Fact]
    public void InvalidInvocationReturnsTwoAndWritesOnlyStderr()
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        Assert.Equal(2, CliApplication.Run([], output, error));
        Assert.Equal("", output.ToString());
        Assert.Contains("Podaj katalog", error.ToString());
    }
    [Fact]
    public void HelpReturnsZero()
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        Assert.Equal(0, CliApplication.Run(["--help"], output, error));
        Assert.Contains("32768", output.ToString());
        Assert.Equal("", error.ToString());
    }
    [Fact]
    public void ReadFailureReturnsTwo()
    {
        using var temp = new TemporaryDirectory();
        string file = temp.Write("AGENTS.md", "content");
        using var locked = new FileStream(file, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
        using var output = new StringWriter();
        using var error = new StringWriter();
        Assert.Equal(2, CliApplication.Run([temp.Root], output, error));
        Assert.Equal("", output.ToString());
        Assert.Contains("Błąd uruchomienia", error.ToString());
    }
}
