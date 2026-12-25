using System.Diagnostics;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Ensemble;

public sealed partial class Tool
{
    private ToolResultPart ReadFile(ToolCallPart call, int maximum)
    {
        var args = call.Args;
        var start = Integer(args, "start_line", 1);
        var end = Integer(args, "end_line", int.MaxValue);
        if (start == 0)
        {
            start = 1;
        }
        if (end == 0)
        {
            end = int.MaxValue;
        }
        if (start < 1 || end < start)
        {
            throw new ArgumentException("Line numbers must be positive, with end_line >= start_line.");
        }
        using var input = Parent().Sandbox().OpenFile(String(args, "path"), FileMode.Open, FileAccess.Read);
        using var reader = new StreamReader(input);
        var text = reader.ReadToEnd();
        // Include each line's original terminator. Splitting on '\n' and joining
        // would silently normalize CRLF or add a newline to an unterminated file.
        var result = new StringBuilder();
        int offset = 0;
        int line = 1;
        while (offset < text.Length && line <= end)
        {
            var newline = text.IndexOf('\n', offset);
            var limit = newline < 0 ? text.Length : newline + 1;
            if (line >= start)
            {
                result.Append(text, offset, limit - offset);
            }
            offset = limit;
            line++;
        }
        // An empty selection needs an explanation, not an invented source line.
        // If start is beyond EOF the loop traversed the whole file, so line - 1
        // is its actual line count (a terminal newline does not add an empty line).
        if (result.Length == 0)
        {
            string notice = text.Length == 0
                ? "[empty file; 0 lines]\n"
                : $"[end of file: requested start_line={start}; file has {line - 1} lines]\n";
            if (Encoding.UTF8.GetByteCount(notice) > maximum)
                throw new ArgumentException("max_output_bytes too small for read_file notice; increase it.");
            return new ToolResultPart(call.CallID, [new TextPart(notice)],
                fileEvidence: new FileEvidence(FileOperation.Read, String(args, "path"), start, 1,
                    FileExcerpt.Capture(string.Empty)));
        }
        string source = result.ToString();
        string numbered = NumberReadLines(source, start);
        if (Encoding.UTF8.GetByteCount(numbered) <= maximum)
        {
            return ReadResult(numbered, source);
        }

        // Keep complete consecutive lines. Reserve the actual next-line notice
        // before accepting each line, so the outer Job cap never cuts the read.
        var display = new StringBuilder();
        int captured = 0;
        int used = 0;
        long nextLine = start;
        while (captured < source.Length)
        {
            int newline = source.IndexOf('\n', captured);
            int limit = newline < 0 ? source.Length : newline + 1;
            string numberedLine = nextLine.ToString(System.Globalization.CultureInfo.InvariantCulture)
                + ": " + source[captured..limit];
            int lineBytes = Encoding.UTF8.GetByteCount(numberedLine);
            string notice = limit < source.Length ? Continuation(nextLine + 1) : "";
            long required = (long)used + lineBytes + Encoding.UTF8.GetByteCount(notice);
            if (required > maximum)
            {
                string stop = captured == 0
                    ? $"[read limited: line {nextLine} needs max_output_bytes >= {required}; no source returned]\n"
                    : Continuation(nextLine);
                display.Append(stop);
                return ReadResult(display.ToString(), source[..captured]);
            }
            display.Append(numberedLine);
            used += lineBytes;
            captured = limit;
            nextLine++;
        }
        return ReadResult(display.ToString(), source);

        static string Continuation(long next) => $"[read limited; continue with start_line={next}]\n";

        ToolResultPart ReadResult(string presentation, string capturedSource)
        {
            if (Encoding.UTF8.GetByteCount(presentation) > maximum)
                throw new ArgumentException("max_output_bytes too small for read_file notice; increase it.");
            // Evidence contains only unnumbered source, never our diagnostics.
            var excerpt = FileExcerpt.Capture(capturedSource);
            return new ToolResultPart(call.CallID, [new TextPart(presentation)],
                fileEvidence: new FileEvidence(FileOperation.Read, String(args, "path"), start, 1,
                    new FileExcerpt(excerpt.Text, Encoding.UTF8.GetByteCount(source))));
        }
    }

    // Number the model-facing presentation, not the captured source evidence.
    // Preserve indentation, terminators and an unterminated final line exactly.
    private static string NumberReadLines(string text, int startLine)
    {
        var numbered = new StringBuilder();
        int offset = 0;
        long line = startLine;
        while (offset < text.Length)
        {
            var newline = text.IndexOf('\n', offset);
            var limit = newline < 0 ? text.Length : newline + 1;
            numbered.Append(line.ToString(System.Globalization.CultureInfo.InvariantCulture)).Append(": ");
            numbered.Append(text, offset, limit - offset);
            offset = limit;
            line++;
        }
        return numbered.ToString();
    }

    private ToolResultPart ListDirectory(ToolCallPart call)
    {
        var directory = String(call.Args, "path", ".");
        var files = Parent().Sandbox();
        var result = new StringBuilder();
        var entries = new List<DirectoryEntry>();
        int total = 0, nameBytes = 0;
        bool displayFull = false;
        foreach (string name in files.ReadDirectory(directory))
        {
            total++;
            var entryKind = DirectoryEntryKind.Unknown;
            result.Append(name);
            try
            {
                if (files.IsDirectory(Path.Combine(directory, name)))
                {
                    result.Append('/');
                    entryKind = DirectoryEntryKind.Directory;
                }
            }
            catch (IOException)
            {
                // A vanished entry or an inaccessible/outward symlink remains
                // a visible name. Decoration must not bypass the boundary.
            }
            result.Append('\n');
            int size = Encoding.UTF8.GetByteCount(name);
            if (!displayFull && entries.Count < DirectoryListing.MaximumEntries
                && size <= DirectoryListing.MaximumNameBytes - nameBytes)
            {
                entries.Add(new DirectoryEntry(name, entryKind));
                nameBytes += size;
            }
            else displayFull = true;
        }
        return new ToolResultPart(call.CallID, [new TextPart(result.ToString())],
            directoryListing: new DirectoryListing(entries, total));
    }

    // Search scope only: these matchers never grant filesystem authority.
    private static List<(Regex Pattern, bool DirectoryOnly, bool NameOnly)> SearchExclusions(JsonElement args)
    {
        var result = new List<(Regex, bool, bool)>();
        if (!args.TryGetProperty("exclude", out var exclusions)) return result;
        if (exclusions.ValueKind != JsonValueKind.Array || exclusions.GetArrayLength() > 64)
            throw new ArgumentException("exclude must be an array of at most 64 glob strings.");
        foreach (var item in exclusions.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.String)
                throw new ArgumentException("exclude entries must be glob strings.");
            string glob = item.GetString()!;
            if (glob.Length is < 1 or > 256 || glob.IndexOfAny(['\\', '[', ']', '{', '}', '!', ':']) >= 0 || glob.Any(char.IsControl))
                throw new ArgumentException("exclude supports relative /-separated globs with *, ? and whole-component ** only.");
            bool directoryOnly = glob.EndsWith('/');
            string body = directoryOnly ? glob[..^1] : glob;
            var components = body.Split('/');
            if (components.Any(part => part is "" or "." or ".." || (part.Contains("**", StringComparison.Ordinal) && part != "**")))
                throw new ArgumentException("exclude requires nonempty relative components; ** must be a whole component.");
            var expression = new StringBuilder("\\A");
            for (int i = 0; i < components.Length; i++)
            {
                string part = components[i];
                bool last = i == components.Length - 1;
                if (part == "**") expression.Append(last ? ".*" : "(?:[^/]+/)*");
                else
                {
                    foreach (char character in part)
                        expression.Append(character switch { '*' => "[^/]*", '?' => "[^/]", _ => Regex.Escape(character.ToString()) });
                    if (!last) expression.Append('/');
                }
            }
            expression.Append("\\z");
            result.Add((new Regex(expression.ToString(), RegexOptions.CultureInvariant | RegexOptions.NonBacktracking), directoryOnly, components.Length == 1));
        }
        return result;
    }

    private IEnumerable<string> SearchPaths(string path, HashSet<string> visited,
        List<(Regex Pattern, bool DirectoryOnly, bool NameOnly)> exclusions, string relative = "")
    {
        var files = Parent().Sandbox();
        if (!files.IsDirectory(path))
        {
            yield return path;
            yield break;
        }
        // Canonical identity prevents inward links from recursively revisiting
        // a directory. This is only a cycle check: each enumeration and open
        // still enforces the rooted boundary independently.
        if (!visited.Add(files.Resolve(path)))
        {
            yield break;
        }
        foreach (string name in files.ReadDirectory(path))
        {
            string entry = Path.Combine(path, name);
            bool directory;
            try
            {
                directory = files.IsDirectory(entry);
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException)
            {
                // A recursive scan may encounter an outward link or a vanished
                // entry. Skip it without opening outside or losing other matches.
                // The explicitly requested root was checked above and still
                // refuses; this catch applies only to discovered children.
                continue;
            }
            string childRelative = relative.Length == 0 ? name : relative + "/" + name;
            if (exclusions.Any(rule => (!rule.DirectoryOnly || directory)
                && rule.Pattern.IsMatch(rule.NameOnly ? name : childRelative))) continue;
            if (directory)
            {
                // Preserve full-access search's existing no-directory-links
                // behavior. Host metadata is consulted only in full access;
                // confined traversal never uses path-based host operations.
                if (files.Root().Length == 0 && (File.GetAttributes(entry) & FileAttributes.ReparsePoint) != 0)
                {
                    continue;
                }
                foreach (string file in SearchPaths(entry, visited, exclusions, childRelative))
                {
                    yield return file;
                }
            }
            else
            {
                yield return entry;
            }
        }
    }

    private ToolResultPart SearchFiles(ToolCallPart call)
    {
        var args = call.Args;
        var captured = new List<SearchLine>();
        long totalLines = 0;
        int displayBytes = 0;
        bool displayFull = false;
        var radius = Integer(args, "context_lines", 0);
        if (radius < 0)
        {
            throw new ArgumentException("context_lines must be nonnegative.");
        }
        var exclusions = SearchExclusions(args);
        var pattern = new Regex(String(args, "pattern"));
        var result = new StringBuilder();
        var visited = new HashSet<string>(StringComparer.Ordinal);
        string path = String(args, "path");
        bool recursive = Parent().Sandbox().IsDirectory(path);
        foreach (var file in SearchPaths(path, visited, exclusions))
        {
            var lineList = new List<string>();
            try
            {
                // A recursive search can encounter runtime diagnostic FIFOs.
                // Never wait for a pipe writer while holding the Sandbox gate:
                // that also prevents History writes and stalls the Agent.
                using var input = Parent().Sandbox().OpenRegularRead(file);
                using var reader = new StreamReader(input);
                while (reader.ReadLine() is { } line)
                {
                    lineList.Add(line);
                }
            }
            catch (Exception error) when (recursive && (error is IOException or UnauthorizedAccessException))
            {
                // Recursive discovery is best effort for inaccessible and
                // non-file entries; a direct file request remains a refusal.
                continue;
            }
            var lines = lineList.ToArray();
            var matches = lines.Select(line => pattern.IsMatch(line)).ToArray();
            var windows = new List<(int Start, int End)>();
            for (int i = 0; i < lines.Length; i++)
            {
                if (!matches[i])
                {
                    continue;
                }
                // Use long arithmetic so a legal large radius cannot overflow.
                var start = (int)Math.Max(0L, (long)i - radius);
                var end = (int)Math.Min(lines.Length - 1L, (long)i + radius);
                if (windows.Count > 0 && start <= windows[^1].End + 1)
                {
                    windows[^1] = (windows[^1].Start, end);
                }
                else
                {
                    windows.Add((start, end));
                }
            }
            for (int w = 0; w < windows.Count; w++)
            {
                if (w > 0 && radius > 0)
                {
                    result.Append("--\n");
                }
                for (int i = windows[w].Start; i <= windows[w].End; i++)
                {
                    totalLines++;
                    if (!displayFull)
                    {
                        long bytes = Encoding.UTF8.GetByteCount(file) + (long)Encoding.UTF8.GetByteCount(lines[i]);
                        if (captured.Count == SearchEvidence.MaximumLines || bytes + displayBytes > SearchEvidence.MaximumBytes)
                            displayFull = true;
                        else
                        {
                            var spans = pattern.Matches(lines[i]).Cast<Match>()
                                .Take(SearchEvidence.MaximumSpansPerLine + 1)
                                .Select(match => new SearchSpan(match.Index, match.Length)).ToArray();
                            if (spans.Length > SearchEvidence.MaximumSpansPerLine) displayFull = true;
                            else
                            {
                                captured.Add(new SearchLine(file, i + 1, lines[i], spans));
                                displayBytes += (int)bytes;
                            }
                        }
                    }
                    var separator = matches[i] ? ':' : '-';
                    result.Append(file).Append(separator).Append(i + 1)
                        .Append(separator).Append(lines[i]).Append('\n');
                }
            }
        }
        return new ToolResultPart(call.CallID, [new TextPart(result.ToString())],
            searchEvidence: new SearchEvidence(captured, totalLines));
    }

    private ToolResultPart WriteFile(ToolCallPart call)
    {
        var args = call.Args;
        var path = String(args, "path");
        var append = Boolean(args, "append");
        var overwrite = Boolean(args, "overwrite");
        var files = Parent().Sandbox();
        var directory = Path.GetDirectoryName(path);
        files.CreateDirectory(string.IsNullOrEmpty(directory) ? "." : directory);
        // CreateNew enforces no-overwrite at the actual open. A separate
        // existence/size probe would race, and must not reopen a host path.
        var content = String(args, "content");
        var excerpt = FileExcerpt.Capture(content);
        var evidence = new FileEvidence(append ? FileOperation.Append : FileOperation.Write,
            path, 1, 1, excerpt);
        var mode = append ? FileMode.OpenOrCreate : overwrite ? FileMode.Create : FileMode.CreateNew;
        using var stream = files.OpenFile(path, mode, append ? FileAccess.ReadWrite : FileAccess.Write);
        long startLine = 1, startColumn = 1;
        if (append)
        {
            // Count and write through the same opened file, not a second path
            // lookup. This is not a lock against unrelated concurrent writers.
            using (var reader = new StreamReader(stream, leaveOpen: true))
            {
                var buffer = new char[4096];
                int count;
                while ((count = reader.Read(buffer, 0, buffer.Length)) != 0)
                    foreach (char character in buffer.AsSpan(0, count))
                        if (character == '\n') { startLine++; startColumn = 1; }
                        else startColumn++;
            }
            stream.Seek(0, SeekOrigin.End);
        }
        if (append) evidence = new FileEvidence(FileOperation.Append, path, startLine, startColumn, excerpt);
        // Dispose before returning success: flushing can fail too.
        using (var writer = new StreamWriter(stream, new UTF8Encoding(false), leaveOpen: true))
            writer.Write(content);
        if (content.Length == 0) return new ToolResultPart(call.CallID,
            [new TextPart("File written; no content written (empty input).")], fileEvidence: evidence);
        long endLine = startLine;
        for (int index = 0; index < content.Length - 1; index++)
            if (content[index] == '\n') endLine++;
        return new ToolResultPart(call.CallID,
            [new TextPart($"File written. Lines {startLine}–{endLine}; starting column {startColumn} (UTF-16).")],
            fileEvidence: evidence);
    }

    // Diagnostic-only. Keep output bounded even for minified files and escape controls.
    private static string Preview(ReadOnlySpan<char> line)
    {
        int n = Math.Min(96, line.Length);
        if (n > 0 && char.IsHighSurrogate(line[n - 1])) n--;
        return JsonSerializer.Serialize(line[..n].ToString()) + (n < line.Length ? "…" : "");
    }

    private static string MatchHint(string text, string anchor, int position)
    {
        var result = new StringBuilder();
        for (int count = 0; position >= 0 && count < 4; count++)
        {
            int line = 1 + text.AsSpan(0, position).Count('\n');
            int start = position == 0 ? 0 : text.LastIndexOf('\n', position - 1) + 1;
            int left = Math.Max(0, position - 48);
            result.AppendLine($"line {line}, column {position - start + 1}: {Preview(text.AsSpan(left))}");
            position = text.IndexOf(anchor, position + 1, StringComparison.Ordinal);
        }
        if (position >= 0) result.AppendLine("Additional matches omitted.");
        return result.ToString();
    }

    // Use a distinctive shared line (ignoring surrounding whitespace) to align
    // a short comparison. No candidate position is returned to the edit planner.
    private static string CandidateHint(string text, string anchor)
    {
        if (anchor.Length > 8192 || anchor.AsSpan().Count('\n') >= 32) return "";
        var expected = anchor.Split('\n');
        int best = -1, score = 0;
        for (int i = 0; i < expected.Length; i++)
        {
            string key = expected[i].Trim();
            if (key.Length <= score) continue;
            int hit = text.IndexOf(key, StringComparison.Ordinal);
            if (hit < 0) continue;
            int start = hit == 0 ? 0 : text.LastIndexOf('\n', hit - 1) + 1;
            for (int back = 0; back < i && start > 0; back++)
                start = start == 1 ? 0 : text.LastIndexOf('\n', start - 2) + 1;
            best = start;
            score = key.Length;
        }
        if (best < 0) return "";
        int first = text.AsSpan(0, best).Count('\n') + 1;
        string difference = "";
        int last = first;
        for (int i = 0; i < expected.Length && best <= text.Length; i++)
        {
            int end = text.IndexOf('\n', best);
            if (end < 0) end = text.Length;
            var actual = text.AsSpan(best, end - best);
            var wanted = expected[i].AsSpan();
            last = first + i;
            if (difference.Length == 0 && !actual.SequenceEqual(wanted))
            {
                var a = wanted.TrimStart(' ');
                var b = actual.TrimStart(' ');
                string why = a.SequenceEqual(b)
                    ? $"indentation on line {last}: expected {wanted.Length - a.Length} spaces, found {actual.Length - b.Length}"
                    : $"difference on line {last}";
                difference = $"{why}\n- {Preview(wanted)}\n+ {Preview(actual)}";
            }
            best = end + 1;
        }
        string range = first == last ? $"line {first}" : $"lines {first}–{last}";
        return $"Possible candidate at {range}: {difference}";
    }

    private readonly record struct EditSite(int Number, int Start, int End, string Replacement);

    private ToolResultPart EditFile(ToolCallPart call)
    {
        var args = call.Args;
        var path = String(args, "path");
        bool batch = args.TryGetProperty("edits", out var edits);
        if (batch && (args.TryGetProperty("old_text", out _) || args.TryGetProperty("new_text", out _)
            || edits.GetArrayLength() is < 1 or > 64))
            throw new ArgumentException("Supply one old_text/new_text pair OR 1–64 edits. File unchanged.");
        JsonElement[] guards = batch ? edits.EnumerateArray().ToArray() : [args];
        var owner = Parent();
        bool showSource = owner.Tools().Any(tool => tool.kind == ToolKind.ReadFile) && owner.ToolEnabled("read_file");
        // Read and replace through one handle. A swapped directory entry must
        // not redirect the write after the anchor was checked in another file.
        using var stream = Parent().Sandbox().OpenFile(path, FileMode.Open, FileAccess.ReadWrite);
        string text;
        using (var reader = new StreamReader(stream, leaveOpen: true))
        {
            text = reader.ReadToEnd();
        }
        var sites = new List<EditSite>();
        var errors = new SortedDictionary<int, string>();
        var hints = new StringBuilder();
        for (int index = 0; index < guards.Length; index++)
        {
            var guard = guards[index];
            int number = index + 1;
            if (guard.ValueKind != JsonValueKind.Object || !guard.TryGetProperty("old_text", out var oldValue)
                || !guard.TryGetProperty("new_text", out var newValue) || oldValue.ValueKind != JsonValueKind.String
                || newValue.ValueKind != JsonValueKind.String || (batch && guard.EnumerateObject().Count() != 2))
            {
                errors[number] = "expected old_text and new_text strings only";
                continue;
            }
            string anchor = oldValue.GetString()!;
            if (anchor.Length == 0)
            {
                errors[number] = "old_text is empty";
                continue;
            }
            int first = text.IndexOf(anchor, StringComparison.Ordinal);
            // Advance one character, not one anchor: aa occurs twice in aaa.
            if (first < 0 || text.IndexOf(anchor, first + 1, StringComparison.Ordinal) >= 0)
            {
                errors[number] = first < 0 ? "no match" : "multiple matches";
                if (showSource && hints.Length < 2000)
                {
                    string hint = first < 0 ? CandidateHint(text, anchor) : MatchHint(text, anchor, first);
                    if (hint.Length > 0) hints.AppendLine($"#{number}: {hint}");
                }
                continue;
            }
            sites.Add(new EditSite(number, first, first + anchor.Length, newValue.GetString()!));
        }
        sites.Sort((a, b) => a.Start.CompareTo(b.Start));
        // Comparing only neighbours misses nested ranges under one long anchor.
        for (int i = 0; i < sites.Count; i++)
            for (int j = i + 1; j < sites.Count && sites[j].Start < sites[i].End; j++)
            {
                errors.TryAdd(sites[i].Number, $"overlap with #{sites[j].Number}");
                errors.TryAdd(sites[j].Number, $"overlap with #{sites[i].Number}");
            }
        if (errors.Count != 0)
        {
            string summary = string.Join("; ", errors.Select(e => $"#{e.Key}: {e.Value}"));
            throw new ArgumentException($"File unchanged: {path}. {summary}. Read and choose exact unique anchors.\n{hints}");
        }

        int start = sites[0].Start, cursor = start;
        var output = new StringBuilder().Append(text, 0, start);
        foreach (var site in sites)
        {
            output.Append(text, cursor, site.Start - cursor).Append(site.Replacement);
            cursor = site.End;
        }
        // A spanning excerpt can expose unedited gaps. Omit it without read authority.
        FileEvidence? evidence = null;
        if (sites.Count == 1 || showSource)
        {
            long startLine = 1, startColumn = 1;
            foreach (char character in text.AsSpan(0, start))
                if (character == '\n') { startLine++; startColumn = 1; }
                else startColumn++;
            evidence = new FileEvidence(FileOperation.Edit, path, startLine, startColumn,
                FileExcerpt.Capture(output.ToString(start, output.Length - start)), FileExcerpt.Capture(text[start..cursor]));
        }
        var edited = output.Append(text, cursor, text.Length - cursor).ToString();
        stream.Position = 0;
        stream.SetLength(0);
        using (var writer = new StreamWriter(stream, new UTF8Encoding(false), leaveOpen: true))
            writer.Write(edited);
        return new ToolResultPart(call.CallID, [new TextPart("File edited.")], fileEvidence: evidence);
    }

}
