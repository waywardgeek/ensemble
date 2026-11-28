using System.Text.Json;
using System.Text;
using System.Text.RegularExpressions;
using Ensemble;

internal static class ReportLimitsTests
{
    internal static async Task Run(string directory)
    {
        var app = new Ensemble.Ensemble(TextWriter.Null);
        try
        {
            var agent = new Agent(app, new Configuration(Vendor.Anthropic, "offline", "http://127.0.0.1"),
                outputDirectory: Path.Combine(directory, "report-limits"));
            agent.InstallTools();
            int sequence = 0;
            Task<ToolResultPart> Call(string name, object args) => agent.DispatchAsync(new ToolCallPart(
                "cap-" + ++sequence, agent.Configuration().Target(), name, JsonSerializer.SerializeToElement(args)));
            static string Text(ToolResultPart result) => JsonCodec.Text(result.Parts);
            static void Check(bool ok, string message) { if (!ok) throw new Exception(message); }
            _ = new Tool(agent, "sized_output", "Deterministic report bytes",
                JsonSerializer.SerializeToElement(new { type = "object", properties = new { count = new { type = "integer" } }, required = new[] { "count" } }),
                (_, args, _) => Task.FromResult(new string('x', args.GetProperty("count").GetInt32())));

            var exact = await Call("sized_output", new { count = 16384 });
            Check(exact.Job is { Truncated: false } && Text(exact) == new string('x', 16384), "omitted cap accepts exact 16384-byte boundary");
            var above = await Call("sized_output", new { count = 16385 });
            Check(above.Job is { Truncated: true } && Text(above).Contains("output truncated"), "omitted cap clips above 16384 bytes");
            Check(File.ReadAllText(above.Job!.OutputPath) == new string('x', 16385), "raw output survives default clipping");
            var large = await Call("sized_output", new { count = 20000, max_output_bytes = 24000 });
            Check(large.Job is { Truncated: false } && Text(large).Length == 20000, "larger explicit cap is honored");
            var small = await Call("sized_output", new { count = 20000, max_output_bytes = 128 });
            Check(small.Job is { Truncated: true } && File.ReadAllText(small.Job.OutputPath).Length == 20000, "smaller explicit cap affects only presentation");
            var zero = await Call("sized_output", new { count = 1, max_output_bytes = 0 });
            Check(zero.IsError && Text(zero).Contains("must be positive"), "zero is invalid, not an omitted cap");

            string path = Path.Combine(directory, "default-read-report.txt");
            File.WriteAllText(path, string.Concat(Enumerable.Repeat(new string('x', 99) + "\n", 200)));
            var defaultRead = await Call("read_file", new { path });
            Check(defaultRead.Job is { Truncated: false } && Text(defaultRead).Contains("read limited")
                && Encoding.UTF8.GetByteCount(Text(defaultRead)) <= 16384 && !Text(defaultRead).Contains("200: "),
                "default read fits one budget and returns a contiguous prefix, not head and tail");
            int next = int.Parse(Regex.Match(Text(defaultRead), @"start_line=(\d+)").Groups[1].Value);
            Check(Text(defaultRead).Contains($"{next - 1}: ") && !Text(defaultRead).Contains($"\n{next}: "), "continuation is first unread line");
            var resumed = await Call("read_file", new { path, start_line = next });
            Check(Text(resumed).StartsWith($"{next}: ") && Text(resumed).Contains("200: "), "continuation recovers omitted suffix");
            var roomyRead = await Call("read_file", new { path, max_output_bytes = 24000 });
            Check(roomyRead.Job is { Truncated: false } && Text(roomyRead).StartsWith("1: ")
                && Text(roomyRead).Contains("200: ") && !Text(roomyRead).Contains("read limited"), "one larger cap delivers complete source");
            var rangeRead = await Call("read_file", new { path, start_line = 90, end_line = 110 });
            Check(rangeRead.Job is { Truncated: false } && Text(rangeRead).StartsWith("90: ")
                && Text(rangeRead).Contains("110: ") && !Text(rangeRead).Contains("111: "), "bounded range preserves actual line numbers");
            Check((await Call("read_file", new { path, max_bytes = 100 })).IsError, "removed source budget is refused");
            await Call("tool_limits", new { max_output_bytes = 500 });
            var boundedRead = await Call("read_file", new { path });
            Check(boundedRead.Job is { Truncated: false } && Text(boundedRead).Contains("read limited")
                && File.ReadAllBytes(boundedRead.Job.OutputPath).Length <= 500, "read uses resolved one-shot budget");
            await Call("tool_limits", new { max_output_bytes = 500 });
            var overrideRead = await Call("read_file", new { path, max_output_bytes = 24000 });
            Check(overrideRead.Job is { Truncated: false } && Text(overrideRead).Contains("200: "), "explicit read budget overrides one-shot limit");
            File.WriteAllText(path, new string('x', 102400));
            var bigLine = await Call("read_file", new { path });
            Check(bigLine.Job is { Truncated: false } && Text(bigLine).Contains("line 1")
                && Text(bigLine).Contains("102403") && !Text(bigLine).Contains("1: x"), "oversized line gives required budget, not partial source");
            var bigRead = await Call("read_file", new { path, max_output_bytes = 102403 });
            Check(bigRead.Job is { Truncated: false } && Text(bigRead) == "1: " + new string('x', 102400), "100 KiB read needs only one budget and fits exact boundary");
            File.WriteAllText(path, string.Concat(Enumerable.Repeat("😀\r\n", 1000)));
            var unicode = await Call("read_file", new { path, max_output_bytes = 200 });
            Check(unicode.Job is { Truncated: false } && Encoding.UTF8.GetByteCount(Text(unicode)) <= 200
                && Text(unicode).Contains("1: 😀\r\n") && !Text(unicode).Contains('\ufffd'), "numbering, CRLF, Unicode and notice all fit budget");
            Check((await Call("read_file", new { path, max_output_bytes = 1 })).IsError, "unusable notice budget refuses");

            await Call("tool_limits", new { max_output_bytes = 100 });
            var once = await Call("sized_output", new { count = 101 });
            Check(once.Job is { Truncated: true } && Text(once).Contains("tool_limits consumed"), "one-shot cap is applied");
            var reset = await Call("sized_output", new { count = 101 });
            Check(reset.Job is { Truncated: false } && Text(reset).Length == 101, "one-shot cap is not sticky");
            await Call("tool_limits", new { max_output_bytes = 100 });
            var explicitWins = await Call("sized_output", new { count = 101, max_output_bytes = 200 });
            Check(explicitWins.Job is { Truncated: false } && Text(explicitWins).Contains("tool_limits consumed"), "explicit per-call cap overrides pending default");
        }
        finally { app.Destroy(); }
    }
}
