using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;

namespace Ensemble;

public sealed partial class Job
{
    internal partial Job(Jobs parent, int handle, ToolCallPart call)
    {
        Handle = handle;
        this.call = call;
        OutputPath = Path.Combine(parent.OutputDirectory, handle.ToString(System.Globalization.CultureInfo.InvariantCulture));
        // The actual open, not just directory selection, enforces confinement.
        // The stream remains owned by this Job until completion/destruction.
        output = parent.Parent().Sandbox().OpenFile(OutputPath, FileMode.Create, FileAccess.Write);
        try
        {
            parent.AddJob(this);
        }
        catch
        {
            output.Dispose();
            cancellation.Dispose();
            throw;
        }
    }

    public partial Jobs Parent() => parent ?? throw new ObjectDisposedException(nameof(Job));

    public partial JobInfo Snapshot()
    {
        lock (gate)
        {
            string cwd = "";
            if (call.Name == "run_command" && call.Args.ValueKind == System.Text.Json.JsonValueKind.Object
                && call.Args.TryGetProperty("cwd", out var value) && value.ValueKind == System.Text.Json.JsonValueKind.String)
            {
                cwd = value.GetString()!;
                if (cwd.Length > 0)
                {
                    try
                    {
                        cwd = Parent().Parent().Sandbox().Resolve(cwd);
                    }
                    catch (Exception ex) when (ex is ArgumentException or IOException)
                    {
                        // Keep malformed input visible in the admitted call.
                        // Execution validation returns its paired error.
                    }
                }
            }
            return new JobInfo(Handle, StatusName(status), OutputPath, bytes,
                ExitCode: exitCode, Cwd: cwd, OriginCallID: call.CallID, OriginTool: call.Name);
        }
    }

    private static string StatusName(JobStatus value) => value.ToString().ToLowerInvariant();

    // All notification replacements occur under gate. Observers capture the
    // current task with their state snapshot, so a wake cannot be lost between
    // checking the file length and beginning to wait.
    private void Notify()
    {
        var previous = changed;
        changed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        previous.TrySetResult();
    }

    internal partial void Start(Tool? tool, ToolCallPart sanitized, Exception? admissionError,
        McpClient? automaticClient, JobLimits? limits)
    {
        lock (gate)
        {
            if (worker is not null || destroyed)
            {
                throw new InvalidOperationException("Job already started or destroyed");
            }
            InitialReportBytes = (limits ?? new JobLimits()).MaxBytes;
            commandJob = tool?.Name() == "run_command";
            worker = Task.Run(async () =>
            {
                try
                {
                    if (admissionError is not null)
                    {
                        throw admissionError;
                    }
                    cancellation.Token.ThrowIfCancellationRequested();
                    ToolResultPart result;
                    bool structured;
                    if (automaticClient is not null)
                    {
                        result = await automaticClient.CallAsync(sanitized, cancellation.Token);
                        structured = true;
                    }
                    else
                    {
                        if (tool is null)
                        {
                            throw new ArgumentException("Unknown tool: " + call.Name);
                        }
                        result = await tool.ExecuteJobAsync(this, sanitized, cancellation.Token);
                        structured = tool.HasStructuredResult();
                    }
                    string diagnostic = structured
                        ? JsonCodec.WritePart(result).ToJsonString()
                        : JsonCodec.Text(result.Parts);
                    // Completion and its file become visible together. A
                    // running observer cannot consume half a JSON diagnostic.
                    lock (gate)
                    {
                        AppendOutput(diagnostic);
                        if (status == JobStatus.Running)
                        {
                            if (structured)
                            {
                                structuredResult = result;
                                status = JobStatus.Done;
                                output.Flush();
                                Notify();
                            }
                            directoryListing = result.DirectoryListing;
                            fileEvidence = result.FileEvidence;
                            searchEvidence = result.SearchEvidence;
                            isError = result.IsError;
                        }
                    }
                }
                catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
                {
                    // KillAsync records the reason. A cancellation exception
                    // does not supply a new lifecycle outcome.
                }
                catch (Exception ex) when (ex is ArgumentException or IOException
                    or InvalidDataException or UnauthorizedAccessException
                    or System.Text.Json.JsonException or System.ComponentModel.Win32Exception)
                {
                    AppendOutput("Tool failed: " + ex.Message);
                    lock (gate)
                    {
                        if (status == JobStatus.Running)
                        {
                            isError = true;
                        }
                    }
                }
                finally
                {
                    lock (gate)
                    {
                        if (status == JobStatus.Running)
                        {
                            status = JobStatus.Done;
                            output.Flush();
                            Notify();
                        }
                        // Readers reopen the durable file; a settled job does
                        // not need to retain an OS writer handle.
                        output.Dispose();
                    }
                    lock (gate)
                    {
                        if (!destroyed)
                        {
                            Parent().Parent().Log($"job {Handle} {StatusName(status)} ({bytes} bytes)");
                        }
                    }
                }
            });
        }
    }

    public partial void AppendOutput(string text)
    {
        if (text.Length != 0)
        {
            AppendBytes(Encoding.UTF8.GetBytes(text));
        }
    }

    internal partial void AppendAttention(string text)
    {
        lock (gate)
        {
            AppendOutput(text);
            attentionEnd = bytes;
        }
    }

    internal partial void AppendBytes(ReadOnlySpan<byte> data)
    {
        lock (gate)
        {
            // A late managed callback may finish after cancellation. It cannot
            // resurrect the job or reopen the retained output artifact.
            if (destroyed || (status != JobStatus.Running && !(commandJob && status == JobStatus.Killed)))
            {
                return;
            }
            output.Write(data);
            output.Flush();
            bytes += data.Length;
            Notify();
        }
    }

    public partial async Task KillAsync(string reason)
    {
        Task? running;
        bool drain;
        bool stop = false;
        Exception? recordFailure = null;
        lock (gate)
        {
            running = worker;
            // Completed work is joined too: a faulted task must never disappear
            // merely because its status publication preceded its exception.
            drain = commandJob || status == JobStatus.Done || running?.IsCompleted == true;
            if (status == JobStatus.Running)
            {
                stop = true;
                if (worker is not null)
                {
                    var notice = commandJob ? "Job killed: " + reason + "\n"
                        : "Job killed: " + reason + "; .NET cannot forcibly stop an uncooperative managed handler. Cancellation requested; late output is ignored.\n";
                    AppendOutput(notice);
                    var info = new JobInfo(Handle, "killed", OutputPath, bytes, ExitCode: exitCode,
                        OriginCallID: call.CallID, OriginTool: call.Name);
                    try
                    {
                        Parent().Parent().History().Append(new Event(EventKind.JobKilled, reason: reason, job: info));
                    }
                    catch (Exception error)
                    {
                        recordFailure = error;
                    }
                }
                status = JobStatus.Killed;
                structuredResult = null;
                isError = false;
                if (!commandJob)
                {
                    // Late managed output is ignored. A killed process keeps
                    // its writer only until the PTY reader has drained.
                    output.Dispose();
                }
                Notify();
            }
        }
        try
        {
            if (stop)
            {
                cancellation.Cancel();
            }
            if ((drain || reason == "shutdown") && running is not null)
            {
                await running;
            }
        }
        finally
        {
            if (recordFailure is not null)
            {
                throw new IOException("Job stopped, but its kill event could not be recorded", recordFailure);
            }
        }
    }

    internal partial void WakeObservation()
    {
        lock (gate)
        {
            TaskCompletionSource previous = observationWake;
            observationWake = new(TaskCreationOptions.RunContinuationsAsynchronously);
            previous.TrySetResult();
        }
    }

    public partial async Task<ToolResultPart> ObserveAsync(string callID, double delay, string pattern,
        int maxBytes, CancellationToken cancellation, bool wakeOnOutput)
    {
        if (!double.IsFinite(delay) || delay < 0 || maxBytes <= 0)
        {
            throw new ArgumentException("Invalid observation options");
        }
        var regex = pattern == "" ? null : new Regex(pattern, RegexOptions.None, TimeSpan.FromSeconds(1));
        await observation.WaitAsync(cancellation);
        try
        {
            return await ObserveLocked(callID, delay, regex, maxBytes, cancellation, wakeOnOutput);
        }
        finally
        {
            observation.Release();
        }
    }

    private async Task<ToolResultPart> ObserveLocked(string callID, double delay, Regex? pattern,
        int maxBytes, CancellationToken token, bool wakeOnOutput)
    {
        Task wake;
        lock (gate)
        {
            // Capture only after acquiring the observation semaphore. Queued
            // callers must not inherit a message aimed at the current waiter.
            wake = observationWake.Task;
        }
        // Capture the pulse before reading Agent state: a hint arriving on
        // either side of that read is seen here or through the captured pulse.
        bool capped = Parent().Parent().HasPendingHint();
        if (capped)
        {
            delay = Math.Min(delay, new JobLimits().Delay);
        }
        long started = Stopwatch.GetTimestamp();
        using var timer = new CancellationTokenSource();
        var expires = Task.Delay(Timeout.InfiniteTimeSpan, timer.Token);
        timer.CancelAfter(TimeSpan.FromSeconds(delay));
        while (true)
        {
            if (wake.IsCompleted)
            {
                lock (gate)
                {
                    wake = observationWake.Task;
                }
                if (!capped)
                {
                    capped = true;
                    double ceiling = Math.Min(delay, new JobLimits().Delay);
                    TimeSpan remaining = TimeSpan.FromSeconds(ceiling) - Stopwatch.GetElapsedTime(started);
                    if (remaining <= TimeSpan.Zero)
                    {
                        timer.Cancel();
                    }
                    else
                    {
                        timer.CancelAfter(remaining);
                    }
                }
            }
            Task signal;
            Task? finished;
            JobInfo info;
            byte[] fresh;
            bool error;
            bool attention;
            lock (gate)
            {
                signal = changed.Task;
                info = Snapshot();
                finished = status == JobStatus.Done ? worker : null;
                error = isError;
                attention = cursor < attentionEnd;
                // Retained output is untrusted: a command may have replaced its
                // name since creation. Reopen through the same Agent boundary.
                using var reader = Parent().Parent().Sandbox().OpenFile(OutputPath, FileMode.Open, FileAccess.Read);
                reader.Position = cursor;
                using var buffer = new MemoryStream();
                reader.CopyTo(buffer);
                fresh = buffer.ToArray();
            }
            if (finished is not null)
            {
                // Await outside gate: the worker's final diagnostic may still
                // be completing. Unexpected exceptions belong to the host.
                await finished.WaitAsync(token);
            }
            var text = Encoding.UTF8.GetString(fresh);
            bool ready = attention || info.Status != "running" || expires.IsCompleted
                || (pattern is not null ? pattern.IsMatch(text) : wakeOnOutput && fresh.Length > 0);
            if (ready)
            {
                token.ThrowIfCancellationRequested();
                lock (gate)
                {
                    if (info.Status == "done" && cursor < bytes && structuredResult is { } completed)
                    {
                        cursor = bytes;
                        presentationObserved = true;
                        return new ToolResultPart(callID, completed.Parts, completed.IsError,
                            info, completed.ToolReferences, completed.WorkProduct, completed.DirectoryListing, completed.FileEvidence, completed.SearchEvidence);
                    }
                }
                // Presentation is command-only; patterns and cursor offsets stay
                // raw. Filter before clipping so ANSI does not spend the budget.
                byte[] report = commandJob ? PlainCommandReport(fresh) : fresh;
                text = Encoding.UTF8.GetString(report);
                bool truncated = report.Length > maxBytes;
                if (truncated)
                {
                    // Keep the most useful ends; the full bytes stay on disk.
                    int head = maxBytes / 2;
                    int tail = maxBytes - head;
                    while (head > 0 && head < report.Length && (report[head] & 0xc0) == 0x80)
                    {
                        head--;
                    }
                    int tailStart = report.Length - tail;
                    while (tailStart < report.Length && (report[tailStart] & 0xc0) == 0x80)
                    {
                        tailStart++;
                    }
                    text = Encoding.UTF8.GetString(report.AsSpan(0, head))
                        + "\n[output truncated; full output on disk]\n"
                        + Encoding.UTF8.GetString(report.AsSpan(tailStart));
                }
                DirectoryListing? listing = null;
                FileEvidence? evidence = null;
                SearchEvidence? search = null;
                bool firstReport;
                lock (gate)
                {
                    if (info.Status == "done" && !error && !presentationObserved)
                    {
                        listing = directoryListing;
                        evidence = fileEvidence;
                        search = searchEvidence;
                        presentationObserved = true;
                    }
                    firstReport = cursor == 0;
                    cursor += fresh.Length;
                }
                bool bareResult = firstReport && info.Status == "done" && !truncated && info.Cwd.Length == 0;
                var exit = info.Status != "killed" && info.ExitCode.HasValue ? $", exit_code: {info.ExitCode}" : "";
                var cwdNotice = info.Cwd.Length == 0 ? "" : $"cwd: {info.Cwd}\n";
                // Host metadata keeps the actual retained-file path. Model-facing
                // text needs only a rooted-relative name, usable by read_file;
                // a refused relative cwd must not reveal the host workspace via
                // this otherwise incidental report header.
                string reportedOutput = OutputPath;
                string sandboxRoot = Parent().Parent().Sandbox().Root();
                if (sandboxRoot.Length != 0)
                {
                    reportedOutput = Path.GetRelativePath(sandboxRoot, OutputPath);
                }
                var header = cwdNotice + $"job {Handle}, status: {info.Status}, bytes: {info.Bytes}{exit}, truncated: {truncated.ToString().ToLowerInvariant()}, output_path: {reportedOutput}\n";
                return new ToolResultPart(callID, [new TextPart(bareResult ? text : header + text)], error, info with
                {
                    Truncated = truncated
                }, directoryListing: listing, fileEvidence: evidence, searchEvidence: search);
            }
            await Task.WhenAny(signal, expires, wake).WaitAsync(token);
        }
    }

    public partial async Task<ToolResultPart> SendInputAsync(string callID, string text, double delay,
        string pattern, int maxBytes, CancellationToken cancellation)
    {
        var regex = pattern == "" ? null : new Regex(pattern, RegexOptions.None, TimeSpan.FromSeconds(1));
        await observation.WaitAsync(cancellation);
        try
        {
            lock (gate)
            {
                if (status != JobStatus.Running || process is null || process.HasExited || processGroup == 0)
                {
                    throw new ArgumentException("Job has no running PTY stdin");
                }
                // Start after the displayed prompt and submit one terminal line.
                // Exact raw-byte input is deliberately not part of this chapter.
                SkipCommandReportBytes();
                cursor = bytes;
                process.StandardInput.Write(text.EndsWith("\n", StringComparison.Ordinal) ? text : text + "\n");
                process.StandardInput.Flush();
            }
            return await ObserveLocked(callID, delay, regex, maxBytes, cancellation, wakeOnOutput: true);
        }
        finally
        {
            observation.Release();
        }
    }

    public partial void Destroy()
    {
        lock (gate)
        {
            if (destroyed)
            {
                return;
            }
            destroyed = true;
        }
        try
        {
            KillAsync("shutdown").GetAwaiter().GetResult();
        }
        finally
        {
            output.Dispose();
            process?.Dispose();
            // Shutdown has joined the worker; no callback can use this token or
            // parent after detachment. Kill alone does not make that promise.
            cancellation.Dispose();
            parent?.RemoveJob(this);
        }
        // Retain the output artifact: recorded reports still point to it.
    }
}
