using System.Text.Json;
using Ensemble;

internal static class TerminalReportTests
{
    private static void Check(bool value, string message)
    {
        if (!value) throw new Exception(message);
    }

    internal static async Task Run(string directory)
    {
        var app = new Ensemble.Ensemble(TextWriter.Null);
        var agent = new Agent(app, new Configuration(Vendor.Anthropic, "offline", "http://127.0.0.1"),
            outputDirectory: Path.Combine(directory, "terminal-reports"));
        agent.InstallTools();
        int sequence = 0;
        Task<ToolResultPart> Call(string name, object args) => agent.DispatchAsync(new ToolCallPart(
            "terminal-" + ++sequence, agent.Configuration().Target(), name, JsonSerializer.SerializeToElement(args)));
        static string Text(ToolResultPart result) => JsonCodec.Text(result.Parts);
        try
        {
            var result = await Call("run_command", new {
                command = "printf '\\033[31mRED\\033[0m\\n'; printf '\\033]8;;https://invalid\\007label\\033]8;;\\033\\\\n'; printf '\\none\\rtwo\\n'; printf '\\033Pprivate-control\\033\\'; exit 7",
                cwd = directory, ai_callback_delay = 3
            });
            Check(result.Job is { Status: "done", ExitCode: 7 }, "terminal exit status preserved");
            string text = Text(result);
            Check(text.Contains("RED\n") && text.Contains("label") && text.Contains("two\n") && !text.Contains("one\n"), "readable text and replaced progress line: " + text);
            Check(!text.Contains('\x1b') && !text.Contains("private-control") && !text.Contains("https://invalid"), "terminal controls omitted from report");
            string raw = File.ReadAllText(result.Job!.OutputPath);
            Check(raw.Contains("\x1b[31mRED") && raw.Contains("private-control") && raw.Contains("one\rtwo"), "raw artifact retains terminal operations");

            var progress = await Call("run_command", new {
                command = "printf 'abcdef\\rxy\\nabcdef\\rxy\\033[K\\nabcdef\\rxy\\033[1K\\nabcdef\\rxy\\033[2Kz\\n界🙂Z\\rX\\n'; printf '\\r\\033[2KProgress 0%%\\r\\033[2KProgress 100%%\\nDONE\\n'",
                ai_callback_delay = 3
            });
            Check(Text(progress).Contains("xycdef\nxy\n   def\n  z\nX🙂Z\nProgress 100%\nDONE\n")
                && !Text(progress).Contains("Progress 0%"), "line overwrite, erase modes and Unicode characters");

            var noisy = await Call("run_command", new {
                command = "i=0; while [ $i -lt 1000 ]; do printf '\\033[?25l\\033[1F\\033[K'; i=$((i+1)); done; printf 'VISIBLE\\n'",
                max_output_bytes = 64, ai_callback_delay = 3
            });
            Check(noisy.Job is { Truncated: false } && Text(noisy).Contains("VISIBLE"), "clipping counts readable bytes, not controls");
            Check(noisy.Job!.Bytes > 10000, "raw byte count remains authoritative");

            var split = await Call("run_command", new {
                command = "stty -echo; printf 'READY\\033['; read first; printf '31mRED\\033[0m\\nNEXT>'; read second; printf '\\007AFTER\\n'",
                ai_callback_pattern = "READY\\x1b\\[", ai_callback_delay = 3
            });
            Check(split.Job is { Status: "running" } && Text(split).Contains("READY") && !Text(split).Contains('\x1b'), "partial CSI hidden with raw callback matching");
            int handle = split.Job!.Handle;
            var continued = await Call("send_input", new { handle, input = "first", ai_callback_pattern = "NEXT>", ai_callback_delay = 3 });
            Check(Text(continued).Contains("RED") && !Text(continued).Contains("31m"), "CSI state survives input observation");
            agent.Jobs().Find(handle).AppendOutput("\x1b[");
            var prefix = await Call("wait_for_job", new { handle, ai_callback_delay = 0 });
            Check(!Text(prefix).Contains('\x1b'), "wait hides partial control");
            agent.Jobs().Find(handle).AppendOutput("32mWAIT-CONTENT\x1b[0m");
            var suffix = await Call("wait_for_job", new { handle, ai_callback_delay = 0 });
            Check(Text(suffix).Contains("WAIT-CONTENT") && !Text(suffix).Contains("32m"), "parser state survives ordinary wait");
            agent.Jobs().Find(handle).AppendOutput("\r\x1b[");
            await Call("wait_for_job", new { handle, ai_callback_delay = 0 });
            agent.Jobs().Find(handle).AppendOutput("2KProgress 0%\r\x1b[2KProgress 100%\n");
            var replaced = await Call("wait_for_job", new { handle, ai_callback_delay = 0 });
            Check(Text(replaced).Contains("Progress 100%\n") && !Text(replaced).Contains("Progress 0%")
                && !Text(replaced).Contains("2K"), "split erase sequence and within-observation progress replacement");
            agent.Jobs().Find(handle).AppendOutput("\x1b[31mHEAD" + string.Concat(Enumerable.Repeat("界", 100)) + "TAIL\x1b[0m");
            var clipped = await Call("wait_for_job", new { handle, ai_callback_delay = 0, max_output_bytes = 40 });
            Check(clipped.Job!.Truncated && Text(clipped).Contains("HEAD") && Text(clipped).Contains("TAIL")
                && !Text(clipped).Contains('\ufffd') && !Text(clipped).Contains('\x1b'), "clipping preserves readable UTF-8 head and tail");
            // Bytes deliberately skipped by send_input still establish parser state.
            agent.Jobs().Find(handle).AppendOutput("\x1b]hidden");
            var last = await Call("send_input", new { handle, input = "second", ai_callback_delay = 3 });
            string finalText = Text(last);
            while (last.Job!.Status == "running")
            {
                last = await Call("wait_for_job", new { handle, ai_callback_delay = 3 });
                finalText += Text(last);
            }
            Check(finalText.Contains("AFTER") && !finalText.Contains('\a') && !finalText.Contains("hidden"),
                "skipped OSC state consumes its terminator without losing subsequent output");
            Check(File.ReadAllText(last.Job.OutputPath).Contains("AFTER"), "interactive process completed");

            _ = new Tool(agent, "literal_terminal_text", "Literal test output",
                JsonSerializer.SerializeToElement(new { type = "object", properties = new { } }),
                (_, _, _) => Task.FromResult("literal\x1b[31m\rbytes"));
            var literal = await Call("literal_terminal_text", new { });
            Check(Text(literal).Contains("literal\x1b[31m\rbytes"), "non-command output is unchanged");
        }
        finally { app.Destroy(); }
    }
}
