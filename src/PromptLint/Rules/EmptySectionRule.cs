namespace PromptLint.Rules;
public sealed class EmptySectionRule : IRule
{
    public string Id => "PL002";
    public IEnumerable<Diagnostic> Analyze(LintContext context)
    {
        foreach (var document in context.Documents)
        {
            var lines = new MarkdownScanner().Scan(document);
            for (int i = 0; i < lines.Count; i++)
            {
                if (lines[i].HeadingLevel == 0) continue;
                int next = i + 1;
                while (next < lines.Count && string.IsNullOrWhiteSpace(lines[next].Text)) next++;
                if (next == lines.Count || lines[next].HeadingLevel > 0 && lines[next].HeadingLevel <= lines[i].HeadingLevel)
                    yield return new(document.Path, lines[i].Number, DiagnosticSeverity.Error, Id, "Sekcja nie zawiera treści ani podsekcji.");
            }
        }
    }
}
