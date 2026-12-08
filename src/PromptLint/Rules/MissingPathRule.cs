namespace PromptLint.Rules;
public sealed class MissingPathRule : IRule
{
    public string Id => "PL003";
    public IEnumerable<Diagnostic> Analyze(LintContext context)
    {
        foreach (var document in context.Documents)
        foreach (var reference in new MarkdownScanner().References(document).Distinct())
        {
            string target = reference.Target;
            // Bare instruction-file names describe supported inputs, not required files.
            // Explicit Markdown links still promise a reachable target.
            if (!reference.IsLink && IsInstructionFileName(target)) continue;
            if (target.Length == 0 || target.StartsWith('#') || target.StartsWith("//", StringComparison.Ordinal) ||
                target.IndexOfAny(['*', '?', '[', ']', '{', '}']) >= 0) continue;
            bool drive = target.Length >= 3 && char.IsAsciiLetter(target[0]) && target[1] == ':' && target[2] is '/' or '\\';
            if (!drive && Uri.TryCreate(target, UriKind.Absolute, out var uri) &&
                (!uri.IsFile || target.StartsWith("file:", StringComparison.OrdinalIgnoreCase))) continue;
            if (!reference.IsLink && (target.Any(char.IsWhiteSpace) ||
                !(target.Contains('/') || target.Contains('\\') || Path.HasExtension(target)))) continue;
            if (reference.IsLink)
            {
                int fragment = target.IndexOf('#');
                if (fragment >= 0) target = target[..fragment];
                target = Uri.UnescapeDataString(target);
            }
            target = target.Replace('\\', Path.DirectorySeparatorChar).Replace('/', Path.DirectorySeparatorChar);
            string fullPath = Path.GetFullPath(target, Path.GetDirectoryName(document.Path)!);
            if (!File.Exists(fullPath) && !Directory.Exists(fullPath))
                yield return new(document.Path, reference.Line, DiagnosticSeverity.Error, Id, $"Ścieżka nie istnieje: {reference.Target}.");
        }
    }
    private static bool IsInstructionFileName(string target) =>
        new[] { "AGENTS.md", "CLAUDE.md", ".github/copilot-instructions.md" }
            .Contains(target.Replace('\\', '/'), StringComparer.OrdinalIgnoreCase);
}
