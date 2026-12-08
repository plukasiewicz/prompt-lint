namespace PromptLint.Rules;
public sealed class ConflictingTestFrameworksRule : IRule
{
    public string Id => "PL004";
    private static readonly string[] Frameworks = ["xUnit", "NUnit", "MSTest", "TUnit"];
    public IEnumerable<Diagnostic> Analyze(LintContext context)
    {
        var mentions = new List<(string File, int Line, string Framework)>();
        foreach (var document in context.Documents)
        for (int i = 0; i < document.Lines.Length; i++)
        foreach (string framework in Frameworks)
        {
            string line = document.Lines[i];
            int start = 0;
            while (start < line.Length)
            {
                int index = line.IndexOf(framework, start, StringComparison.OrdinalIgnoreCase);
                if (index < 0) break;
                int end = index + framework.Length;
                if ((index == 0 || !IsWord(line[index - 1])) && (end == line.Length || !IsWord(line[end])))
                {
                    mentions.Add((document.Path, i + 1, framework));
                    break;
                }
                start = end;
            }
        }
        foreach (var mention in mentions)
        {
            var other = mentions.FirstOrDefault(m => m.File != mention.File && m.Framework != mention.Framework);
            if (other != default)
                yield return new(mention.File, mention.Line, DiagnosticSeverity.Error, Id,
                    $"Framework {mention.Framework} jest sprzeczny z {other.Framework} w pliku {other.File}:{other.Line}.");
        }
    }
    private static bool IsWord(char c) => char.IsLetterOrDigit(c) || c == '_';
}
