namespace PromptLint;

public sealed record CliOptions(string Directory, long MaxBytes = 32768);
public enum DiagnosticSeverity { Error }
public sealed record Diagnostic(string File, int Line, DiagnosticSeverity Severity, string Id, string Message);
public static class DiagnosticFormatter
{
    public static string Format(Diagnostic d) => $"{d.File}:{d.Line}: błąd {d.Id} {d.Message}";
}
public sealed record InstructionDocument(string Path, long SizeBytes, string[] Lines)
{
    public static InstructionDocument Load(string path) => new(path, new FileInfo(path).Length, File.ReadAllLines(path));
}
public sealed record LintContext(CliOptions Options, IReadOnlyList<InstructionDocument> Documents);
public interface IRule
{
    string Id { get; }
    IEnumerable<Diagnostic> Analyze(LintContext context);
}
public static class CliParser
{
    public static CliOptions Parse(string[] args)
    {
        string? directory = null;
        long maxBytes = 32768;
        bool seenLimit = false;
        for (int i = 0; i < args.Length; i++)
        {
            if (args[i] == "--max-bytes")
            {
                if (seenLimit || ++i == args.Length || !long.TryParse(args[i],
                    System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture,
                    out maxBytes) || maxBytes <= 0)
                    throw new ArgumentException("Opcja --max-bytes wymaga jednej dodatniej liczby całkowitej.");
                seenLimit = true;
            }
            else if (args[i].StartsWith('-')) throw new ArgumentException($"Nieznana opcja: {args[i]}.");
            else if (directory is null) directory = args[i];
            else throw new ArgumentException("Podaj tylko jeden katalog.");
        }
        if (directory is null) throw new ArgumentException("Podaj katalog do sprawdzenia.");
        directory = Path.GetFullPath(directory);
        if (!Directory.Exists(directory)) throw new ArgumentException($"Katalog nie istnieje: {directory}.");
        return new(directory, maxBytes);
    }
}
public sealed class InstructionFileFinder
{
    public IEnumerable<string> Find(string directory)
    {
        // Avoid directory-link cycles and traversing outside the requested tree.
        var options = new EnumerationOptions { RecurseSubdirectories = true,
            IgnoreInaccessible = false, AttributesToSkip = FileAttributes.ReparsePoint };
        return Directory.EnumerateFiles(directory, "*", options).Where(path =>
            Path.GetFileName(path) is "AGENTS.md" or "CLAUDE.md" ||
            (Path.GetFileName(path) == "copilot-instructions.md" &&
             Path.GetFileName(Path.GetDirectoryName(path)) == ".github"))
            .Order(StringComparer.Ordinal);
    }
}
public sealed class LintRunner
{
    private readonly IRule[] rules = [new Rules.FileSizeRule(), new Rules.EmptySectionRule(),
        new Rules.MissingPathRule(), new Rules.ConflictingTestFrameworksRule()];
    public IReadOnlyList<Diagnostic> Run(CliOptions options)
    {
        var documents = new InstructionFileFinder().Find(options.Directory).Select(InstructionDocument.Load).ToArray();
        var context = new LintContext(options, documents);
        return rules.SelectMany(rule => rule.Analyze(context)).OrderBy(d => d.File, StringComparer.Ordinal)
            .ThenBy(d => d.Line).ThenBy(d => d.Id, StringComparer.Ordinal).ToArray();
    }
}
public static class CliApplication
{
    public static int Run(string[] args, TextWriter output, TextWriter error)
    {
        if (args is ["--help"] or ["-h"])
        {
            output.WriteLine("Użycie: prompt-lint <katalog> [--max-bytes <liczba>]\nDomyślny limit: 32768 bajtów.");
            return 0;
        }
        try
        {
            var diagnostics = new LintRunner().Run(CliParser.Parse(args));
            foreach (var diagnostic in diagnostics) output.WriteLine(DiagnosticFormatter.Format(diagnostic));
            return diagnostics.Count > 0 ? 1 : 0;
        }
        catch (Exception ex) when (ex is ArgumentException or IOException or UnauthorizedAccessException or NotSupportedException)
        {
            error.WriteLine($"Błąd uruchomienia: {ex.Message}");
            return 2;
        }
    }
}
