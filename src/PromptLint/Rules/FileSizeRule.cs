namespace PromptLint.Rules;
public sealed class FileSizeRule : IRule
{
    public string Id => "PL001";
    public IEnumerable<Diagnostic> Analyze(LintContext context) => context.Documents
        .Where(d => d.SizeBytes > context.Options.MaxBytes)
        .Select(d => new Diagnostic(d.Path, 1, DiagnosticSeverity.Error, Id,
            $"Rozmiar pliku ({d.SizeBytes} bajtów) przekracza limit {context.Options.MaxBytes} bajtów."));
}
