namespace PromptLint;

public sealed record MarkdownLine(int Number, string Text, int HeadingLevel, bool IsCode);
public sealed record MarkdownReference(int Line, string Target, bool IsLink);

// Small Markdown scanner preserving source lines; deliberately avoids regular expressions.
public sealed class MarkdownScanner
{
    public IReadOnlyList<MarkdownLine> Scan(InstructionDocument document)
    {
        var result = new List<MarkdownLine>();
        char fence = '\0';
        int fenceLength = 0;
        for (int i = 0; i < document.Lines.Length; i++)
        {
            string text = document.Lines[i];
            string trimmed = text.TrimStart();
            int indent = text.Length - trimmed.Length;
            int run = trimmed.Length == 0 ? 0 : trimmed.TakeWhile(c => c == trimmed[0]).Count();
            bool marker = indent <= 3 && run >= 3 && trimmed[0] is '`' or '~';
            if (fence != '\0')
            {
                result.Add(new(i + 1, text, 0, true));
                if (marker && trimmed[0] == fence && run >= fenceLength && string.IsNullOrWhiteSpace(trimmed[run..])) fence = '\0';
                continue;
            }
            if (marker)
            {
                fence = trimmed[0]; fenceLength = run;
                result.Add(new(i + 1, text, 0, true));
                continue;
            }
            int level = 0;
            bool code = indent >= 4 || text.StartsWith('\t');
            if (!code && trimmed.StartsWith('#') && run <= 6 && (run == trimmed.Length || char.IsWhiteSpace(trimmed[run]))) level = run;
            if (!code && level == 0 && !string.IsNullOrWhiteSpace(text) && i + 1 < document.Lines.Length)
            {
                string underline = document.Lines[i + 1].Trim();
                int underlineIndent = document.Lines[i + 1].Length - document.Lines[i + 1].TrimStart().Length;
                if (underlineIndent <= 3 && underline.Length > 0 && underline[0] is '=' or '-' && underline.All(c => c == underline[0]))
                {
                    result.Add(new(i + 1, text, underline[0] == '=' ? 1 : 2, false));
                    i++;
                    continue;
                }
            }
            result.Add(new(i + 1, text, level, code));
        }
        return result;
    }
    public IEnumerable<MarkdownReference> References(InstructionDocument document)
    {
        var lines = Scan(document).Where(l => !l.IsCode).ToArray();
        var definitions = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var line in lines)
        {
            string text = line.Text.Trim();
            int end = text.IndexOf("]:", StringComparison.Ordinal);
            if (text.StartsWith('[') && end > 1) definitions[text[1..end]] = Destination(text[(end + 2)..].Trim());
        }
        foreach (var line in lines)
        {
            string text = line.Text;
            for (int i = 0; i < text.Length; i++)
            {
                if (text[i] == '\\') { i++; continue; }
                if (text[i] == '`')
                {
                    int count = 1;
                    while (i + count < text.Length && text[i + count] == '`') count++;
                    string delimiter = new('`', count);
                    int end = text.IndexOf(delimiter, i + count, StringComparison.Ordinal);
                    if (end < 0) continue;
                    yield return new(line.Number, text[(i + count)..end].Trim(), false);
                    i = end + count - 1;
                }
                else if (text[i] == '[')
                {
                    int close = text.IndexOf(']', i + 1);
                    if (close < 0) continue;
                    string label = text[(i + 1)..close];
                    int next = close + 1;
                    if (next < text.Length && text[next] == '(')
                    {
                        int end = next + 1, depth = 1;
                        for (; end < text.Length; end++)
                        {
                            if (text[end] == '\\') { end++; continue; }
                            if (text[end] == '(') depth++;
                            if (text[end] == ')' && --depth == 0) break;
                        }
                        if (end < text.Length)
                        {
                            yield return new(line.Number, Destination(text[(next + 1)..end].Trim()), true);
                            i = end;
                        }
                    }
                    else if (next < text.Length && text[next] == ':')
                    {
                        yield return new(line.Number, Destination(text[(next + 1)..].Trim()), true);
                        break;
                    }
                    else
                    {
                        int end = next < text.Length && text[next] == '[' ? text.IndexOf(']', next + 1) : -1;
                        string key = end > next + 1 ? text[(next + 1)..end] : label;
                        if (definitions.TryGetValue(key, out string? target)) yield return new(line.Number, target, true);
                        i = end >= 0 ? end : close;
                    }
                }
            }
        }
    }
    private static string Destination(string text)
    {
        if (text.StartsWith('<'))
        {
            int end = text.IndexOf('>');
            return end < 0 ? text : text[1..end];
        }
        int whitespace = text.IndexOfAny([' ', '\t']);
        return whitespace < 0 ? text : text[..whitespace];
    }
}
