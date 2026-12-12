using System.Collections.Immutable;

namespace Ensemble;

public sealed partial class Agent
{
    internal partial bool HasPendingHint() => hintPending;

    public partial Task<string> SubmitAsync(IEnumerable<Part> parts)
    {
        var reply = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        ImmutableArray<Part> frozen;
        try
        {
            ArgumentNullException.ThrowIfNull(parts);
            frozen = parts.ToImmutableArray();
        }
        catch
        {
            // Enumeration belongs to the caller boundary. Even a failed copy
            // gets an outcome, but no mutable enumerable enters the mailbox.
            ObserveInput(new Mail(MailKind.Submit), false);
            throw;
        }
        Enqueue(new Mail(MailKind.Submit, Parts: frozen, Reply: reply));
        return reply.Task;
    }

    public partial Task<string> PostAsync(AgentInput input)
    {
        var reply = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        Enqueue(new Mail(MailKind.Input, Input: input, Reply: reply));
        return reply.Task;
    }

    public partial async IAsyncEnumerable<string> RunAsync(System.Threading.Channels.ChannelReader<string> input,
        [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellation)
    {
        await foreach (string text in input.ReadAllAsync(cancellation))
        {
            yield return await SubmitAsync([new TextPart(text)]).WaitAsync(cancellation);
        }
    }

    private partial void Enqueue(Mail message)
    {
        lock (ingress)
        {
            if (admissionClosed || destroyed)
            {
                ObserveInput(message, false);
                throw new ObjectDisposedException(nameof(Agent));
            }
            actorTask ??= Task.Run(ActorLoop);
            if (!mailbox.Writer.TryWrite(message))
            {
                ObserveInput(message, false);
                throw new ObjectDisposedException(nameof(Agent));
            }
        }
    }

    public partial Task FlushAsync(CancellationToken cancellation)
    {
        var reply = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        Enqueue(new Mail(MailKind.Flush, Reply: reply));
        return reply.Task.WaitAsync(cancellation);
    }

    public partial Task ShutdownAsync()
    {
        lock (ingress)
        {
            if (!admissionClosed)
            {
                admissionClosed = true;
                SignalSubmissionChange();
                CloseQuestions();
                actorTask ??= Task.Run(ActorLoop);
                mailbox.Writer.TryWrite(new Mail(MailKind.Shutdown));
            }
            // Failed construction can close admission before an actor exists.
            // There is then no asynchronous work to join.
            // Start every shutdown before awaiting any of them. A parent tool
            // can be waiting on a child, and a child can be asking its parent.
            // Closing both admissions breaks that dependency without polling.
            shutdownTask ??= Task.WhenAll(children.Select(child => child.ShutdownAsync())
                .Prepend(actorTask ?? Task.CompletedTask));
            return shutdownTask;
        }
    }

    public partial async Task<Observation> WaitAsync(Func<Observation, bool> predicate,
        CancellationToken cancellation)
    {
        await foreach (var value in observations.Reader.ReadAllAsync(cancellation))
        {
            if (predicate(value))
            {
                return value;
            }
        }
        throw new ObjectDisposedException(nameof(Agent));
    }

    internal partial void Publish(Observation value)
    {
        if (value.Kind == ObservationKind.PartDelta)
        {
            Interlocked.Increment(ref streamProgress);
        }
        // TryWrite with DropOldest never waits for a GUI or a forgotten waiter.
        observations.Writer.TryWrite(value);
        // Shutdown keeps observation open for admission refusals. Logical
        // destruction closes it and removes the root relationship as well.
        parent?.Observe(this, value);
    }

    private partial void ObserveInput(Mail message, bool accepted)
    {
        if (message.Kind is not (MailKind.Submit or MailKind.DirectTool or MailKind.ReverseTool or MailKind.Input))
        {
            return;
        }
        string label = message.Input?.Kind.ToString() ?? message.Call?.Name ?? message.Kind.ToString();
        Publish(new Observation(ObservationKind.Input, Text: label, Accepted: accepted));
    }

    private partial void ValidateInput(Mail message)
    {
        if (memoryCompressor && (message.Kind is MailKind.Submit or MailKind.Input)
            && admittedWorkGeneration != 0)
        {
            throw new InvalidOperationException("A compressor accepts exactly one task.");
        }
        if (message.Kind == MailKind.Input)
        {
            ArgumentNullException.ThrowIfNull(message.Input);
            if (!Enum.IsDefined(message.Input.Kind))
            {
                throw new ArgumentException("Unknown input kind.");
            }
            ArgumentNullException.ThrowIfNull(message.Input.Text);
            if (message.Input.Kind == InputKind.Ephemeral &&
                !Configuration().Features.Ephemera)
                throw new InvalidOperationException("The selected model does not support ephemera.");
            ValidateInputImages(message.Input);
            if (!message.Input.Images.IsDefaultOrEmpty)
                ValidateAdditionalImages(message.Input.Parts());
        }
        else if (message.Kind == MailKind.Submit)
        {
            ValidateAdditionalImages(message.Parts);
            foreach (var part in message.Parts)
            {
                if (part is not (TextPart or BlobPart))
                {
                    throw new ArgumentException("A user message contains only text or media parts.");
                }
                if (part is TextPart text)
                {
                    ArgumentNullException.ThrowIfNull(text.Text);
                }
            }
        }
        else if (message.Kind is MailKind.DirectTool or MailKind.ReverseTool)
        {
            ArgumentNullException.ThrowIfNull(message.Call);
        }
    }

    private partial void Record(Event fact, ImmutableArray<int> partIDs)
    {
        var before = History().View().Phase;
        if (fact.Kind == EventKind.ResponseEnded && !partIDs.IsDefault)
        {
            fact = fact.WithDisplay(responseID, partIDs);
        }
        var saved = History().Append(fact);
        // Only durable work/progress resets recovery. Request starts, errors,
        // timers and status observations cannot reset their own failure streak.
        if ((fact.Kind == EventKind.MessageReceived && fact.Actor == Actor.Human
                && active?.AutomaticGoal != true)
            || fact.Kind is EventKind.HintReceived or EventKind.ResponseEnded
                or EventKind.ToolReturned)
        {
            ClearProviderRetry();
            if (goalFailureCount != 0)
            {
                StopGoalTimer();
                goalFailureCount = 0;
                goalProviderRetryDelay = null;
                goalRetryError = "";
            }
        }
        var after = History().View().Phase;
        if (before != after)
        {
            Publish(new Observation(ObservationKind.StateChanged, saved.Seq, From: before, To: after));
        }
        if (fact.Kind is EventKind.MessageReceived or EventKind.HintReceived or EventKind.ResponseEnded)
        {
            for (int index = 0; index < fact.Parts.Length; index++)
            {
                int? id = partIDs.IsDefaultOrEmpty ? null : partIDs[index];
                Publish(new Observation(ObservationKind.PartFinal, saved.Seq, fact.Parts[index],
                    PartID: id, ResponseID: id.HasValue ? responseID : 0));
            }
        }
        if (fact.Kind is EventKind.ToolReturned or EventKind.ToolObserved)
        {
            var part = new ToolResultPart(fact.CallID, fact.Parts, fact.IsError, fact.Job, fact.ToolReferences, fact.WorkProduct, fact.DirectoryListing, fact.FileEvidence, fact.SearchEvidence);
            Publish(new Observation(ObservationKind.PartFinal, saved.Seq, part));
        }
    }

    private partial async Task ActorLoop()
    {
        try
        {
            while (await mailbox.Reader.WaitToReadAsync())
            {
                // Controls already waiting in the mailbox take precedence over
                // launching the next effect. No worker enters this loop.
                while (mailbox.Reader.TryRead(out var message))
                {
                    try
                    {
                        // Joining a compressor never depends on this parent's
                        // mailbox. Its child has an independent actor lifetime.
                        if (message.Kind == MailKind.MemorySettings)
                        {
                            if (message.PersistMemorySettings && !SaveMemorySettingsBeforeApply(message))
                            {
                                continue;
                            }
                            await InvalidateMemoryPolicy(message.MemorySettings!);
                        }
                        else if (message.Kind == MailKind.Shutdown)
                        {
                            await StopMemoryCompression(CompressionState.Canceled, "Owner shutdown");
                        }
                        else if (message.Kind == MailKind.MemoryDone && memoryTask is not null
                            && message.MemoryCompletion!.TaskID == memoryCapture!.Launch.TaskID)
                        {
                            // The runner posts its immutable result immediately
                            // before returning. Join even that final wrapper step.
                            await memoryTask;
                        }
                        if (message.Kind == MailKind.RecallDone && recallTask is not null)
                        {
                            // Publication precedes wrapper return. Join that last
                            // step before releasing its foreground ownership.
                            await recallTask;
                            recallTask = null;
                        }
                        Receive(message);
                    }
                    catch (Exception error)
                    {
                        // A startup or recording failure can occur before Receive
                        // attaches this message to active work. Settle that caller
                        // here; the outer fault path drains every other owner.
                        message.Reply?.TrySetException(error);
                        message.ToolReply?.TrySetException(error);
                        message.SkillReply?.TrySetException(error);
                        message.GoalReply?.TrySetException(error);
                        message.StatusReply?.TrySetException(error);
                        throw;
                    }
                    PublishWorkActivity();
                }
                if (stopping && !workerPending && controlReplies.Count == 0 && startupReplies.Count == 0)
                {
                    Finish(new ObjectDisposedException(nameof(Agent)));
                    while (requests.TryDequeue(out var queued))
                    {
                        queued.Reply?.TrySetException(new ObjectDisposedException(nameof(Agent)));
                        queued.ToolReply?.TrySetException(new ObjectDisposedException(nameof(Agent)));
                    }
                    if (mcp is not null)
                    {
                        await mcp.DestroyAsync();
                    }
                    Jobs().Destroy();
                    // Completion, not mere admission: owned work has drained,
                    // while History is still available to record that fact.
                    Record(new Event(EventKind.AgentShutdown, reason: "shutdown"));
                    if (persistence is not null && (skills is null || skills.Ready()))
                    {
                        History().Save(persistence);
                    }
                    break;
                }
                Advance();
                PublishWorkActivity();
                RefreshGoalTimer();
                if (active is null && requests.Count == 0 && !workerPending && controlReplies.Count == 0 && startupReplies.Count == 0)
                {
                    foreach (var reply in flushReplies)
                    {
                        reply.TrySetResult("");
                    }
                    flushReplies.Clear();
                }
            }
        }
        catch (Exception error)
        {
            // Close admission before draining. Worker wrappers always post one
            // outcome and perform no parent access after that publication.
            lock (ingress)
            {
                admissionClosed = true;
                FailChildWork(error);
                SignalSubmissionChange();
                CloseQuestions();
            }
            observationCancellation?.Cancel();
            controlCancellation.Cancel();
            if (recallTask is not null)
            {
                await recallTask;
                recallTask = null;
            }
            while (workerPending || controlReplies.Count != 0 || startupReplies.Count != 0)
            {
                var outcome = await mailbox.Reader.ReadAsync();
                if (outcome.Kind is MailKind.HttpDone or MailKind.ToolDone or MailKind.AutomaticDone or MailKind.RecallDone)
                {
                    workerPending = false;
                }
                else if (outcome.Kind == MailKind.ControlDone)
                {
                    if (outcome.ToolReply is not null)
                    {
                        controlReplies.Remove(outcome.ToolReply);
                    }
                    startupReplies.Remove(outcome.Reply!);
                }
                ObserveInput(outcome, false);
                outcome.Reply?.TrySetException(error);
                outcome.ToolReply?.TrySetException(error);
                outcome.SkillReply?.TrySetException(error);
                outcome.GoalReply?.TrySetException(error);
                outcome.StatusReply?.TrySetException(error);
            }
            foreach (var reply in flushReplies)
            {
                reply.TrySetException(error);
            }
            // Faults are delivered to the host, not converted into model text.
            active?.Reply?.TrySetException(error);
            active?.ToolReply?.TrySetException(error);
            foreach (var reply in startupReplies)
            {
                reply.TrySetException(error);
            }
            foreach (var reply in controlReplies.Keys)
            {
                reply.TrySetException(error);
            }
            while (requests.TryDequeue(out var queued))
            {
                queued.Reply?.TrySetException(error);
                queued.ToolReply?.TrySetException(error);
            }
            try
            {
                jobs?.Destroy();
            }
            catch (Exception cleanupError)
            {
                throw new AggregateException("Actor and cleanup both failed", error, cleanupError);
            }
            throw;
        }
        finally
        {
            ClearProviderRetry();
            DisableGoal(persist: false);
            // The fault path may have bypassed Shutdown mail. Join before any
            // owner can destroy History, Memory or Sandbox; do not try to append
            // to a journal that may be the original source of the actor failure.
            await StopMemoryCompression(CompressionState.Canceled, "Owner stopped", record: false);
            lock (ingress)
            {
                admissionClosed = true;
                mailbox.Writer.TryComplete();
            }
            while (mailbox.Reader.TryRead(out var rejected))
            {
                ObserveInput(rejected, false);
                rejected.Reply?.TrySetException(new ObjectDisposedException(nameof(Agent)));
                rejected.ToolReply?.TrySetException(new ObjectDisposedException(nameof(Agent)));
                rejected.SkillReply?.TrySetException(new ObjectDisposedException(nameof(Agent)));
                        rejected.GoalReply?.TrySetException(new ObjectDisposedException(nameof(Agent)));
                rejected.StatusReply?.TrySetException(new ObjectDisposedException(nameof(Agent)));
            }
            foreach (var reply in flushReplies)
            {
                reply.TrySetException(new ObjectDisposedException(nameof(Agent)));
            }
            flushReplies.Clear();
            workerPending = false;
            transportPending = false;
            automaticPending = false;
            controlReplies.Clear();
            startupReplies.Clear();
            PublishWorkActivity();
            observationCancellation?.Dispose();
            controlCancellation.Dispose();
        }
    }

    private partial void Receive(Mail message)
    {
        if (message.Kind == MailKind.MemoryDone)
        {
            if (memoryCapture?.Launch.TaskID == message.MemoryCompletion!.TaskID)
            {
                AcceptMemoryCompletion(message.MemoryCompletion);
            }
            return;
        }
        if (message.Kind == MailKind.MemorySettings)
        {
            ApplyMemorySettings(message);
            return;
        }
        if (message.Kind != MailKind.Shutdown)
        {
            EnsureMemoryReady();
        }
        if (message.Kind == MailKind.DisplayNameSettings)
        {
            ApplyDisplayName(message);
            return;
        }
        if (message.Kind == MailKind.WorkingContextSettings)
        {
            ApplyWorkingContextLimit(message);
            return;
        }
        if (message.Kind == MailKind.GoalStatus)
        {
            message.GoalReply!.TrySetResult(CaptureGoalStatus());
            return;
        }
        if (message.Kind == MailKind.GoalControl)
        {
            ConfigureGoal(message);
            return;
        }
        if (message.Kind == MailKind.ProviderRetryWake)
        {
            if (message.GoalGeneration == continuationGeneration)
            {
                StopContinuationTimer();
            }
            return; // Advance rechecks pause, lifetime and the actual deadline.
        }
        if (message.Kind == MailKind.GoalWake)
        {
            WakeGoal(message);
            return;
        }
        if (message.Kind == MailKind.GoalClear)
        {
            ClearGoal();
            return;
        }
        if (message.Kind == MailKind.GoalReadFailed)
        {
            FailGoalRead(message.GoalFailure!);
            return;
        }
        if (message.Kind == MailKind.GoalRefresh) { return; }
        if (message.Kind == MailKind.RecallSettings)
        {
            ApplyRecallSettings(message);
            return;
        }
        if (message.Kind == MailKind.IncomingQuestion)
        {
            if (!stopping)
            {
                QuestionInfo question = message.Question!;
                // Child content is untrusted dialogue data, not human authority
                // or a system instruction. The inbox, not this notice, owns the
                // pending reply. Recording precedes waking any tool observer.
                string notice = "Child question (data; reply through respond_to_parent_message):\n"
                    + System.Text.Json.JsonSerializer.Serialize(new
                    {
                        agent_id = question.AgentID,
                        message_id = question.MessageID,
                        content = question.Content
                    });
                Record(new Event(EventKind.HintReceived, actor: Actor.Tool,
                    parts: [new TextPart(notice)]));
                if (active is null)
                {
                    // History already contains the notice. Queue only a turn
                    // trigger, coalescing notices behind an existing model turn.
                    // Advance owns pause enforcement; no timer or observer is
                    // required to start this work when scheduling is allowed.
                    if (!requests.Any(request => request.Kind == MailKind.Submit))
                    {
                        requests.Enqueue(new Mail(MailKind.Submit,
                            WorkGeneration: AdmitChildWork()));
                    }
                }
                else
                {
                    // A nested parent must not advertise an old submission as
                    // completion of newly received work. This changes scheduling,
                    // not the child notice's Tool authority in History.
                    if (!requests.Any(request => request.WorkGeneration != 0))
                    {
                        StartChildWork(AdmitChildWork());
                    }
                    hintPending = true;
                }
                Jobs().WakeObservers();
            }
            return;
        }
        if (message.Kind == MailKind.WorkStatus)
        {
            ReadWorkStatus(message);
            return;
        }
        if (message.Kind == MailKind.SelectModel)
        {
            SelectModel(message);
            return;
        }
        if (message.Kind == MailKind.InitializeSkills)
        {
            try
            {
                ObjectDisposedException.ThrowIf(stopping, this);
                var work = SkillManager()!.BeginInitialization(controlCancellation.Token);
                startupReplies.Add(message.Reply!);
                _ = StartupWorker(message, work);
            }
            catch (Exception error)
            {
                message.Reply!.TrySetException(error);
            }
            return;
        }
        if (message.Kind == MailKind.CommitSkill)
        {
            try
            {
                ObjectDisposedException.ThrowIf(stopping, this);
                var activation = message.Activation!;
                activation.Cancellation.ThrowIfCancellationRequested();
                if (activation.Owner != SkillManager())
                {
                    throw new InvalidOperationException("Skill manager is no longer attached.");
                }
                message.SkillReply!.TrySetResult(activation.Owner.Commit(activation));
            }
            catch (Exception error)
            {
                message.SkillReply!.TrySetException(error);
                if (error is not (ArgumentException or InvalidOperationException or InvalidDataException
                    or OperationCanceledException))
                {
                    throw;
                }
            }
            return;
        }
        if (message.Kind == MailKind.RegisterMcpTools)
        {
            try
            {
                ObjectDisposedException.ThrowIf(stopping, this);
                if (message.Client!.Parent().Parent() != this)
                {
                    throw new InvalidOperationException("MCP client belongs to another Agent.");
                }
                message.Client.InstallTools();
                message.Reply!.TrySetResult("");
            }
            catch (Exception error) when (error is ArgumentException or InvalidOperationException)
            {
                message.Reply!.TrySetException(error);
            }
            return;
        }
        if (message.Kind == MailKind.Delta)
        {
            // The transport emits into this same ordered inbox. It never touches
            // History. Cancellation closes publication authority, not just HTTP.
            if (transportPending && !discardResponse && !stopping)
            {
                Publish(new Observation(ObservationKind.PartDelta, Delta: message.Chunk,
                    PartID: message.Chunk!.PartID, ResponseID: responseID));
            }
            return;
        }
        if (message.Kind == MailKind.Flush)
        {
            flushReplies.Add(message.Reply!);
            return;
        }
        if (message.Kind == MailKind.Wake)
        {
            return;
        }
        if (message.Kind is MailKind.Input or MailKind.Submit or MailKind.DirectTool or MailKind.ReverseTool)
        {
            Exception? refusal = null;
            try
            {
                ObjectDisposedException.ThrowIf(stopping, this);
                ValidateInput(message);
                bool needsPrimary = message.Kind is MailKind.Submit or MailKind.DirectTool
                    || (message.Kind == MailKind.Input && message.Input!.Kind is InputKind.Message or InputKind.Hint);
                if (needsPrimary && skills is not null && !skills.Ready())
                {
                    throw new InvalidOperationException("Primary skills have not finished initialization.");
                }
            }
            catch (Exception error) when (error is ArgumentException or InvalidOperationException)
            {
                refusal = error;
            }
            if (refusal is not null)
            {
                ObserveInput(message, false);
                message.Reply?.TrySetException(refusal);
                message.ToolReply?.TrySetException(refusal);
                return;
            }
        }
        if (message.Kind == MailKind.ReverseTool || (message.Kind == MailKind.DirectTool
            && Tools().Any(tool => tool.Name() == message.Call!.Name && tool.IsControl())))
        {
            ObserveInput(message, true);
            controlReplies.Add(message.ToolReply!, message.Call!);
            // Dispatch's synchronous prefix runs on the actor. Only observation
            // runs outside and posts its immutable outcome back to this inbox.
            var work = Jobs().DispatchAsync(message.Call!, controlCancellation.Token);
            _ = ControlWorker(message, work);
            return;
        }
        if (message.Kind == MailKind.ControlDone)
        {
            if (message.Reply is not null)
            {
                startupReplies.Remove(message.Reply);
                if (message.Error is not null)
                {
                    message.Reply.TrySetException(message.Error);
                }
                else
                {
                    message.Reply.TrySetResult("");
                }
                return;
            }
            if (message.Error is not null)
            {
                message.ToolReply!.TrySetException(message.Error);
            }
            else
            {
                var result = AdmitToolImages(message.Result!);
                try
                {
                    Record(new Event(EventKind.ToolObserved, callID: result.CallID, parts: result.Parts,
                        isError: result.IsError, job: result.Job, toolReferences: result.ToolReferences,
                        observationDuration: message.ObservationDuration, workProduct: result.WorkProduct, directoryListing: result.DirectoryListing, fileEvidence: result.FileEvidence, searchEvidence: result.SearchEvidence));
                    StageHandoff(message.Call!, result);
                    message.ToolReply!.TrySetResult(result);
                }
                catch (Exception error)
                {
                    message.ToolReply!.TrySetException(error);
                    throw;
                }
                finally
                {
                    controlReplies.Remove(message.ToolReply!);
                }
            }
            controlReplies.Remove(message.ToolReply!);
            return;
        }
        if (message.Kind is MailKind.Submit or MailKind.DirectTool)
        {
            if (message.Kind == MailKind.Submit)
            {
                message = message with { WorkGeneration = AdmitChildWork() };
            }
            requests.Enqueue(message);
            ObserveInput(message, true);
            return;
        }
        if (message.Kind == MailKind.Shutdown)
        {
            DisableGoal(persist: false);
            stopping = true;
            interruptPending = true;
            observationCancellation?.Cancel();
            controlCancellation.Cancel();
            return;
        }
        if (message.Kind == MailKind.Input)
        {
            var input = message.Input!;
            bool replyWithTurn = false;
            try
            {
                switch (input.Kind)
                {
                    case InputKind.Pause:
                        SaveChildRestart(pause: true);
                        StopGoalTimer();
                        if (!paused)
                        {
                            paused = true;
                            Record(new Event(EventKind.AgentPaused, reason: "pause"));
                        }
                        break;
                    case InputKind.Resume:
                        SaveChildRestart(pause: false);
                        if (paused)
                        {
                            paused = false;
                            Record(new Event(EventKind.AgentResumed, reason: "resume"));
                        }
                        break;
                    case InputKind.InterruptNow:
                    case InputKind.InterruptAfterTool:
                        DisableGoal();
                        if (active is not null)
                        {
                            Record(new Event(EventKind.TurnInterrupted, reason: input.Kind.ToString()));
                            interruptPending = true;
                            discardResponse = input.Kind == InputKind.InterruptNow;
                            if (input.Kind == InputKind.InterruptNow || automaticPending || recallTask is not null)
                            {
                                observationCancellation?.Cancel();
                            }
                        }
                        break;
                    case InputKind.ClearTools:
                        pendingToolClear = true;
                        break;
                    case InputKind.Ephemeral:
                        Record(new Event(EventKind.MessageReceived, actor: Actor.System,
                            parts: [new TextPart(input.Text)]));
                        break;
                    case InputKind.Chat:
                    case InputKind.Hint:
                    case InputKind.Message:
                        if (active is null)
                        {
                            Record(new Event(EventKind.HintReceived, actor: Actor.Human,
                                parts: input.Parts()));
                            // The fact is already recorded. This empty request
                            // merely triggers work once scheduling is allowed.
                            replyWithTurn = input.Kind == InputKind.Chat;
                            requests.Enqueue(new Mail(MailKind.Submit,
                                Reply: replyWithTurn ? message.Reply : null,
                                WorkGeneration: AdmitChildWork(), RecallQuery: input.Text));
                        }
                        else
                        {
                            Record(new Event(EventKind.HintReceived, actor: Actor.Human,
                                parts: input.Parts()));
                            // A queued task already invalidated the previous
                            // completion. Do not advance beyond its generation:
                            // this hint will be in its History too. Without a
                            // queued task, the live turn owns the new work.
                            if (!requests.Any(request => request.WorkGeneration != 0))
                            {
                                StartChildWork(AdmitChildWork());
                            }
                            hintPending = true;
                        }
                        Jobs().WakeObservers();
                        break;
                    default:
                        throw new ArgumentException("Unknown input kind.");
                }
                ObserveInput(message, true);
                if (!replyWithTurn)
                {
                    message.Reply!.TrySetResult("");
                }
            }
            catch (Exception error)
            {
                ObserveInput(message, false);
                message.Reply!.TrySetException(error);
            }
            return;
        }

        // There is at most one outstanding transport/observation. A new turn
        // cannot start until this completion is consumed, including cancellation.
        workerPending = false;
        observationCancellation?.Dispose();
        observationCancellation = null;
        if (message.Kind == MailKind.RecallDone)
        {
            ReceiveRecall(message);
            return;
        }
        if (message.Kind == MailKind.AutomaticDone)
        {
            ReceiveAutomatic(message);
            return;
        }
        if (message.Kind == MailKind.HttpDone)
        {
            transportPending = false;
            if ((interruptPending && discardResponse) || stopping)
            {
                return; // A cancelled/late response has no authority to dispatch.
            }
            if (message.Error is not null)
            {
                if (message.Error is PlanAuthorizationException or CodexAuthorizationException)
                {
                    // One durable error feeds replay, GUI and speech. Record
                    // before ending the turn; a failed append still faults the
                    // actor and cannot publish a success or a fabricated fact.
                    Record(new Event(EventKind.ErrorOccurred, error: message.Error.Message));
                }
                Finish(message.Error);
                return;
            }
            var parsed = message.Parsed!;
            toolBeforeText = parsed.ToolBeforeText;
            // Capture before the consuming response becomes the new once-only
            // boundary. Workers never select cuts or mutate History.
            int byteTarget = ContextByteBudget();
            pendingResultStubs = configuration.StubsToolResults && byteTarget > 0
                && !parsed.Events.Any(fact => fact.Kind == EventKind.ErrorOccurred)
                ? SelectImmediateCuts(History().View(), responseID, ImmediateResultStubThresholdBytes)
                : [];
            foreach (var fact in parsed.Events)
            {
                // One durable error serves the card and model continuation.
                // The label is runtime data, never a new system instruction.
                var recorded = parsed.ProviderFailure && fact.Kind == EventKind.ErrorOccurred
                    ? new Event(EventKind.ErrorOccurred, error: fact.Error, reason: "provider_failure",
                        parts: [new TextPart("Provider failure (runtime data): " + fact.Error)])
                    : fact;
                Record(recorded, fact.Kind == EventKind.ResponseEnded ? parsed.PartIDs : default);
            }
            var failure = parsed.Events.FirstOrDefault(e => e.Kind == EventKind.ErrorOccurred);
            if (failure is not null)
            {
                if (ScheduleProviderRetry(parsed))
                {
                    return;
                }
                goalProviderRetryDelay = parsed.ProviderFailure ? parsed.RetryAfter : null;
                Finish(new InvalidOperationException(failure.Error));
                return;
            }
            ClearProviderRetry();
            var response = parsed.Events.Last(e => e.Kind == EventKind.ResponseEnded);
            ObserveMemoryPressure(response);
            calls = response.Parts.OfType<ToolCallPart>().ToImmutableArray();
            nextCall = 0;
            responseText = JsonCodec.Text(response.Parts);
            if (interruptPending)
            {
                return; // Advance pairs the entire retained boundary without effects.
            }
            if (calls.Select(call => call.CallID).Distinct(StringComparer.Ordinal).Count() != calls.Length)
            {
                // Repeated IDs across responses are valid; ambiguous IDs within
                // this response must be refused before even its first effect.
                Finish(new InvalidDataException("Duplicate tool-call IDs in one response."));
                return;
            }
            if (memoryCompressor && (calls.Length != 1 || calls[0].Name != "submit"))
            {
                // Refuse the entire batch before any effect, including the
                // first of two submits. No-call prose is terminal failure.
                SkipRemaining("Compressor requires exactly one submit call; not executed.");
                if (calls.IsEmpty)
                {
                    Finish(new InvalidOperationException("Compressor ended without submit."));
                }
                else
                {
                    batches++;
                }
                return;
            }
            if (calls.IsEmpty)
            {
                if (!hintPending)
                {
                    Finish();
                }
            }
            else
            {
                batches++;
                int limit = capturedToolLimit;
                if (limit > 0 && batches > limit)
                {
                    SkipRemaining("Tool batch limit reached; not executed.");
                    Finish(new InvalidOperationException("Tool batch limit reached."));
                }
            }
        }
        else if (message.Kind == MailKind.ToolDone)
        {
            if (message.Error is not null)
            {
                Finish(message.Error);
                return;
            }
            var result = AdmitToolImages(message.Result!);
            var completedCall = active?.Call ?? calls[nextCall - 1];
            // A host-invoked tool has no preceding assistant call. Preserve its
            // audit outcome without inventing a call or poisoning model dialogue.
            var resultKind = active?.Kind == MailKind.DirectTool
                ? EventKind.ToolObserved : EventKind.ToolReturned;
            // Controls allocate no wrapper Job, but may observe an existing one.
            Record(new Event(resultKind, callID: result.CallID, parts: result.Parts,
                isError: result.IsError, job: result.Job, toolReferences: result.ToolReferences,
                observationDuration: message.ObservationDuration, workProduct: result.WorkProduct, directoryListing: result.DirectoryListing, fileEvidence: result.FileEvidence, searchEvidence: result.SearchEvidence));
            StageHandoff(completedCall, result);
            if (active?.Kind != MailKind.DirectTool)
            {
                StageKeepResults(completedCall, result);
            }
            if (memoryCompressor && !result.IsError && Submission() is not null)
            {
                // A valid durable submission and its paired result finish this
                // worker. Do not spend a fourth request on closing prose.
                Finish();
                return;
            }
            if (active?.Kind == MailKind.DirectTool)
            {
                if (hintPending && !interruptPending && !stopping)
                {
                    // The hint is already a History fact. Continue it as a
                    // live turn after settling this independent direct reply.
                    requests.Enqueue(new Mail(MailKind.Submit));
                }
                var reply = active.ToolReply!;
                Finish();
                reply.TrySetResult(result);
            }
        }
    }

    private partial void Advance()
    {
        if (workerPending)
        {
            return;
        }
        if (interruptPending)
        {
            SkipRemaining("Interrupted before dispatch; not executed.");
            Finish(new OperationCanceledException("Turn interrupted."));
        }
        if (nextCall >= calls.Length)
        {
            CompleteMemoryCompression();
            ApplyResultStubs();
            ApplyHandoff();
            ApplyToolClear();
        }
        if (paused || stopping)
        {
            return;
        }
        if (AwaitProviderRetry())
        {
            return;
        }
        if (active is null)
        {
            if (!requests.TryDequeue(out active))
            {
                return;
            }
            StopGoalTimer();
            goalProviderRetryDelay = null;
            if (active.Kind == MailKind.Submit)
            {
                StartChildWork(active.WorkGeneration);
            }
            batches = 0;
            int policy = MaxToolRounds();
            capturedToolLimit = policy == 0 ? 200 : policy;
            if (active.Kind == MailKind.Submit && !active.Parts.IsDefaultOrEmpty)
            {
                Record(new Event(EventKind.MessageReceived, actor: Actor.Human, parts: active.Parts));
            }
            if (BeginRecall(active))
            {
                return;
            }
        }
        try
        {
            observationCancellation = new CancellationTokenSource();
            if (active.Kind == MailKind.DirectTool || nextCall < calls.Length)
            {
                var call = active.Call ?? calls[nextCall++];
                string? refusal = configuration.RequireToolExplanation && active.Kind != MailKind.DirectTool
                    && (toolBeforeText || string.IsNullOrWhiteSpace(responseText))
                    ? "Tool not executed: first explain to the user what you will do and why, then retry."
                    : null;
                if (!string.IsNullOrWhiteSpace(responseText))
                {
                    Log("Agent before tools: " + responseText);
                }
                // Dispatch's synchronous prefix records ToolCalled before Start.
                // Only its observation wait continues outside the actor.
                var work = Jobs().DispatchAsync(call, observationCancellation.Token, refusal);
                workerPending = true;
                transportPending = false;
                _ = ToolWorker(work);
            }
            else
            {
                // A compressor has a lifetime budget, not a fresh allowance
                // for another delegated turn or framework correction.
                if (memoryCompressor && compressorSends == 3)
                {
                    throw new InvalidOperationException("Compressor exhausted three Engine sends.");
                }
                if (memoryCompressor)
                {
                    compressorSends++;
                }
                if (BeginAutomaticCollection())
                {
                    return;
                }
                // This instruction belongs to this request only. It neither changes
                // canonical History nor any opaque provider replay material.
                string budgetInstruction = capturedToolLimit > 0 && batches >= capturedToolLimit
                    ? "Tool batch limit reached. Do not call more tools; answer using the results already received."
                    : "";
                string pressureInstruction = MemoryPressureInstruction();
                if (pressureInstruction.Length != 0)
                {
                    budgetInstruction = pressureInstruction + "\n" + budgetInstruction;
                }
                if (!turnSnapshots.IsEmpty || !roundSnapshots.IsEmpty)
                {
                    // Combine with the caller's current slot immediately before
                    // freezing the request, never with an earlier manual value.
                    var parts = History().View().Ephemeral.AddRange(turnSnapshots).AddRange(roundSnapshots);
                    Record(new Event(EventKind.MessageReceived, actor: Actor.System, parts: parts));
                }
                var requestContext = History().View();
                string body;
                try
                {
                    string discovery = SkillManager()?.DiscoveryInstruction() ?? "";
                    if (discovery.Length != 0) budgetInstruction += "\n\n" + discovery;
                    body = Engine().Render(requestContext, budgetInstruction, active.AutomaticGoal).ToJsonString();
                }
                catch
                {
                    // Rendering refusal is not a transport attempt. Still clear
                    // its one-shot slot so a later turn cannot inherit snapshots.
                    if (!requestContext.Ephemeral.IsEmpty)
                    {
                        Record(new Event(EventKind.MessageReceived, actor: Actor.System));
                    }
                    throw;
                }
                Record(new Event(EventKind.RequestSent, from: configuration.Target()));
                // A render/record refusal must not consume the once-only hint.
                if (pressureInstruction.Length != 0) memoryPressureReminderSent = true;
                responseID = History().Events()[^1].Seq;
                hintPending = false;
                calls = [];
                nextCall = 0;
                workerPending = true;
                transportPending = true;
                roundSnapshotsCollected = false;
                roundSnapshots = [];
                _ = TransportWorker(body, observationCancellation.Token);
            }
        }
        catch (Exception error)
        {
            if (error is ImageBudgetExceededException)
                Record(new Event(EventKind.ErrorOccurred, error: error.Message));
            Finish(error);
        }
    }

    private partial async Task ControlWorker(Mail request, Task<ToolObservation> work)
    {
        Mail completion;
        try
        {
            var observed = await work;
            completion = request with { Kind = MailKind.ControlDone, Result = observed.Result, ObservationDuration = observed.Duration };
        }
        catch (Exception error)
        {
            completion = request with { Kind = MailKind.ControlDone, Error = error };
        }
        mailbox.Writer.TryWrite(completion);
    }

    private partial void SkipRemaining(string reason)
    {
        while (nextCall < calls.Length)
        {
            var call = calls[nextCall++];
            Record(new Event(EventKind.ToolReturned, callID: call.CallID,
                parts: [new TextPart(reason)], isError: true));
        }
    }

    private partial void Finish(Exception? error)
    {
        ClearProviderRetry();
        if (active is not null)
        {
            // Direct host tool calls are not delegated model tasks. A correction
            // retains the same active request/reply and resumes through Advance;
            // it does not create another queue, actor or work generation.
            if (error is null && active.Kind == MailKind.Submit)
            {
                if (CorrectChildCompletion())
                {
                    return;
                }
                string? failure = ChildFailure();
                if (failure is not null)
                {
                    error = new InvalidOperationException(failure);
                }
            }
            if (error is not null)
            {
                if (active.Kind == MailKind.Submit)
                {
                    FailChildWork(error);
                }
                SkipRemaining("Turn failed before dispatch; not executed.");
            }
            ApplyResultStubs();
            ApplyHandoff();
            ApplyToolClear();
            Record(new Event(EventKind.TurnEnded, reason: error?.Message ?? "completed"));
            if (active.Kind == MailKind.Submit) ObserveGoalTurn(error);
            Publish(new Observation(ObservationKind.TurnEnded, Text: error?.Message ?? responseText,
                Succeeded: error is null, HasReply: active.Reply is not null || active.ToolReply is not null));
            if (error is null)
            {
                active.Reply?.TrySetResult(responseText);
            }
            else
            {
                active.Reply?.TrySetException(error);
                active.ToolReply?.TrySetException(error);
            }
        }
        ApplyToolClear();
        active = null;
        automaticPending = false;
        turnSnapshotsCollected = false;
        roundSnapshotsCollected = false;
        turnSnapshots = [];
        roundSnapshots = [];
        calls = [];
        nextCall = 0;
        responseText = "";
        interruptPending = false;
        discardResponse = false;
        hintPending = false;
        mailbox.Writer.TryWrite(new Mail(MailKind.Wake));
    }

    private partial async Task TransportWorker(string body, CancellationToken cancellation)
    {
        Mail completion;
        try
        {
            var parsed = await Engine().SendAsync(body, cancellation,
                chunk => mailbox.Writer.TryWrite(new Mail(MailKind.Delta, Chunk: chunk)));
            completion = new Mail(MailKind.HttpDone, Parsed: parsed);
        }
        catch (Exception error)
        {
            completion = new Mail(MailKind.HttpDone, Error: error);
        }
        mailbox.Writer.TryWrite(completion);
    }

    private partial async Task ToolWorker(Task<ToolObservation> work)
    {
        Mail completion;
        try
        {
            var observed = await work;
            completion = new Mail(MailKind.ToolDone, Result: observed.Result, ObservationDuration: observed.Duration);
        }
        catch (Exception error)
        {
            completion = new Mail(MailKind.ToolDone, Error: error);
        }
        mailbox.Writer.TryWrite(completion);
    }
}
