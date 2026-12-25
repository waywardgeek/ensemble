# Chapter 14 — The world's best context engineering, before breakfast

A long session with a coding agent can degrade in a familiar way. The answers get vaguer. The agent reads a file it read an hour ago, then forgets a decision made before lunch. A fresh chat can help because a person decides what to carry over. This chapter moves tool-traffic cleanup inside the Agent and records every cut, so replay can explain what left the working context and reproduce the result.

I had started new chats myself, several times, on the day I designed this chapter.

The design had been in my head for a couple of months. On a Tuesday morning I typed it out for about twenty minutes while CodeRhapsody turned it into a design record and checked it against the code. Then I took a shower. The first commit landed at 7:42, before breakfast, and frankly it felt good to get it out.

The important idea is less grand and more useful: **the context window is a working set, not the archive**. Keep the decisions and their reasons. Remove tool bytes deliberately. Do not let a cleanup erase the manual that explains the tools still available.

The breakfast story, byte measurements, and compaction experiments described here come from my earlier work, not fresh measurements of this C# endpoint or a benchmark against every other system. The endpoint's local tests and loopback exercises are described in §14.14; at that chapter boundary, live-provider, native/audible speech, and human-accessibility verification remained incomplete.

## TL;DR: what you build

1. **One owner for each decision.** Agent selects reductions at safe actor boundaries; History applies recorded facts; Engine renders the resulting Context. A worker never trims History or decides when another model request may start.
2. **Retention is a decision, not a hidden size cap.** The default target is 400,000 bytes; opt-in immediate stubbing uses a separate 2,048-byte cutoff. There is no later T/8 result band or T/16 call/stub band that overrides a retained batch. A large result deliberately kept for discussion remains available until an explicit reduction such as handoff.
3. **An explicit keep-or-stub option.** For opted-in configurations, a large result is considered once after a successful request presents it. The model may call `keep_tool_results` in the consuming response. Ordinary models do not acquire this policy from a guessed name.
4. **A real checkpoint kind.** `micro_handoff` records an ordinary result and then `HandoffRecorded`. The reducer removes tool traffic and private replay material, replaces older active handoff notes, and preserves visible dialogue and manuals.
5. **Immediate revocation, retained instructions.** Pending skill unload removes authority, including deferred references and automatic snapshots. Its manual remains in SYSTEM. Retiring that manual is not this chapter's job.
6. **Recoverable facts.** Serialize writers, append journal records before publication, validate recovery candidates independently, and retain journal events beyond the validated backup—not merely beyond the current primary.
7. **Optional audit retention.** Audit keeps the recovery journal untruncated on disk, including original tool payloads and cuts. It creates no separate archive and cannot restore previously discarded records.
8. **Honest verification.** Component, separate-consumer, CLI, GUI, browser and executable-grader checks establish different things. Passing a loopback provider does not establish a real provider, audible speech or human accessibility.

The endpoint is still C# 14/.NET 10. Shared vocabulary and persistent state are declared in `Common`; functional partial implementations supply the bodies. The GUI remains a separate application, not another scheduler or transcript owner.

## In plain words

Keep the user's words and useful explanations. In an opted-in session, replace
a consumed large result with a stub unless the model keeps it for later use.
Do not silently override that decision because the retained result is large.
At a deliberate checkpoint, keep one new note and clear tool traffic without
summarizing away the conversation. Record every cut so replay knows exactly what
happened. Use the recovery journal for original events, with audit controlling
long-term retention. Crash recovery depends on validated files rather than
guesses about what was probably saved.

## 14.1 Why is this byte here?

Ask three questions of every byte sent again with a request:

- Why is it here?
- What put it here?
- What can remove it?

A user prompt has a reason to remain. A useful explanation of an edit does too. A large file result often answered a question once and is now occupying the window without another decision to support. In Chapter 2's measured sessions, result bytes made up about 42 percent of conversation history by volume and call arguments another 30 percent. That made tool traffic the obvious place to look.

A removed file result can often be obtained again by reading the file. That is not the same as recovering the original result: the file may have changed, and repeating a command may have effects. Enable audit before those facts are recorded when their long-term historical identity matters. A stub should say that bytes were removed, not fabricate a trustworthy locator.

One earlier bug was particularly instructive: a stub referred to an output path whose numeric handle was reused after restart. The next reader received plausible output from the wrong command. Wrong data was worse than no data. This endpoint does not turn a result stub into an unverified promise that some path still names its original bytes.

Tool clearing is not dialogue summarization. The automatic policy in this chapter never asks a model to replace the user's goal or a discussion with a compressed paraphrase. Existing reduction primitives can express other operations, but this chapter does not select automatic size-based cuts of retained tool batches. Historical recorded reductions still replay as recorded.

## 14.2 Keep the relationships simple

The real ownership paths remain:

```text
Ensemble → Agent → History
                 → Engine
                 → Jobs → Job
                 → Skills / MCP owners, when configured
```

History owns committed Context, the recent event window, sequence numbering and persistence coordination. Agent owns the target, the actor's temporary decisions and request admission. Immutable Context, entries and parts are value-like snapshots; they do not acquire holder back-pointers simply because several readers use them.

Common declares the new operations and values, including:

```csharp
public const int DefaultContextByteBudget = 400_000;
public partial int ContextByteBudget();
public partial void SetContextByteBudget(int bytes);
```

These declarations belong to the existing partial Agent. Their implementation belongs in `Agent/Compaction.cs`. There is no settings service copied into every object and no separate reduction scheduler.

Constructors establish the existing parent relationships. Explicit destruction joins owned work and removes both ends. History remains attached while terminal facts and shutdown persistence need it. A recording failure does not permit cleanup to abandon an Agent in its parent's collection; cleanup must still complete, while preserving the original failure.

## 14.3 Instructions are not disposable tool results

Chapter 9 already put loaded manuals in provider instruction context. Do not move them into dialogue merely because a historical implementation did so. Primary and loaded `SkillPart` bodies appear once in the provider's instruction field; ordinary transcript messages do not duplicate them.

A skill's recorded grants describe what was activated. Its pending marker changes what is authorized now. Derived Context queries compute active and revoked names from the immutable request snapshot:

- A pending-only grant is unavailable immediately.
- Another active skill may still grant the same name.
- Dispatch refuses an unavailable tool even if a caller guesses its name.
- Ordinary declarations, deferred catalogs and emitted discovery references follow the same rule.
- Historical discovery metadata stays in canonical events; request projection filters it without rewriting the record.

Automatic MCP operations remain outside callable model tools. A pending skill cannot continue collecting automatic snapshots. Unloading a server-backed skill also closes its owned connection/tools under the existing ownership rules.

Label pending manuals as granting no tools. For each captured `$TOOLS` range,
intersect its original bullets with the same request's enabled names. Don't
rebuild old lists from all current grants: that would insert unrelated tools
into earlier instructions. A shared grant survives. Leave literal examples,
other substitutions and the history itself unchanged. A request captured
before revocation must still render exactly as before.

Both tool clearing and handoff retain pending manuals in SYSTEM. **Removing permission and retiring an instruction body are different operations.** This chapter implements the former, not a new manual-retirement scheme.

The historical chapter discussed frozen inline declarations. This C# edition uses the Chapter 9 provider declaration mechanism instead. Stable primary instructions and infrequent cuts remain useful, but this endpoint makes no claim to implement that old inline protocol or to have measured a provider's cache benefit.

## 14.4 Retention must respect the decision

A tool's output limit controls how much its observation delivers. It is not a
promise that the provider has room for that output, but a later hidden size
check must not silently undo the choice to retain it. Reading an entire book
and keeping it for discussion is a legitimate use of a large tool result.

Earlier versions taught a two-band ladder: results used T/8, calls and stubs
T/16, and crossing twice a band budget caused automatic prefix cuts. Remove
that selector and its presentation watermark. It overrode explicit keep
requests, even after the requested material had reached the model successfully.
Increasing the fixture's target merely concealed this conflict.

Ordinary results remain intact. With immediate stubbing enabled, decide once
for the just-consumed batch as described below; a valid `keep_tool_results`
prevents that cut. Later requests and snapshot restoration must not reconsider
that decision merely because the retained tool traffic is large. Handoff is
still an explicit context cut; keeping a batch does not exempt it from handoff.

Keep the reducer and replay support for historical `Redacted` events. Removing
an automatic policy must not resurrect content that an earlier recorded cut
already removed. Calls and results remain paired, and canonical events are not
rewritten.

Actual provider context capacity remains a separate constraint. Retention is
not a promise of unlimited context. If the material does not fit, report that
limit and choose a deliberate reduction rather than silently discarding a
previously kept result under another threshold.

## 14.5 Keep or stub, once

Some sessions benefit from more aggressive treatment of a large result after its first use. `Configuration(stubsToolResults: true)` enables that explicit policy. The hosts expose `--stub-tool-results`, with `EN_STUB_TOOL_RESULTS=1` as their environment alternative. The default is false; no model-name prefix silently enables it.

The concrete `keep_tool_results` control is installed and granted for this option. It takes no policy arguments. A successful model-dispatched call vetoes the immediate cuts staged for that consuming response. A same-named custom tool is not the control. Invalid arguments, a failed call or an undispatched interrupted call do not count as keeping.

Selection occurs against the Context that was presented, before recording the consuming response. Results whose serialized UTF-8 representation exceeds 2,048 bytes are candidates; equality is retained. This cutoff is independent of the context budget, avoiding accumulation of small disposable results without replacing tiny receipts for negligible savings. The actor holds only temporary proposed cuts while that response's tool batch completes. Successful keep discards those proposals; otherwise the actor records the cuts after all companion outcomes are durable.

Every completed assistant response has a canonical entry, even an empty response. That entry closes the prior batch's once-only decision boundary. A later text-only turn or snapshot-only restart must not reconsider a batch that was kept. This uses the existing conversation structure rather than a persistent batch registry.

Keeping protects the batch from immediate stubbing and later size-based reconsideration. It does not make context capacity unlimited or survive an explicit handoff. Small results, ordinary-model sessions and a zero target retain their defined behavior.

## 14.6 Explain the work so useful reasons survive

Once a file result disappears, what remains about the edit? Whatever useful explanation the Agent recorded, plus any facts still available in their original sources.

Compare:

```text
read_file config.cs
edit_file config.cs
```

with:

```text
The port appears to be fixed in config.cs; I'll check it before changing settings.
read_file config.cs
The listener uses a literal port here. I'll move that choice to the existing settings owner.
edit_file config.cs
```

The second version preserves intent and a reason. It does not need private chain-of-thought or a verbose narration of every keystroke. A concise explanation before an action lets a person supervise it now and helps a future continuation understand it later.

Narration is evidence of what the Agent said, not proof the statement remains true. Record paths, relevant operations, observed outcomes and uncertainties. Re-read a changing source instead of treating an old sentence as a current fact. This is why the chapter keeps words without pretending that words are infallible memory.

## 14.7 A handoff is a fact, not a destructive summary

A handoff also releases media from active model context. Image, audio, video and
document parts no longer travel in subsequent requests, whether supplied by a
human or returned by a tool. Keep accompanying text; omit an entry if no parts
remain. The person can supply media again when it is needed. This is a context
reduction, not an instruction to erase the original event or delete its source
file. The GUI may continue showing earlier messages and images. Existing log
retention remains independent of what the model receives.

The earlier positional `compress_context` experiment let a model choose messages to replace with a summary. The September 2026 account described repeated loss of most of the conversation, including the goal near its beginning. Later whole-task handoffs started a fresh instance from a document, introducing a second path for durable state. Neither approach is the mechanism to reproduce here.

`micro_handoff` is smaller and more constrained. The model supplies a nonempty `text` note through the normal tool protocol. Admission validates it; the ordinary successful result is recorded before the note can take effect. If the response also contains another tool, its outcome must be recorded before the cut. Interruption pairs undispatched tails with their exact-ID refusals first. Independent Jobs are not cancelled merely because their observations no longer belong in context.

The actor then records `HandoffRecorded` carrying a value-like `HandoffPart`. History applies that fact by:

1. Removing tool calls and results from working Context.
2. Removing opaque reasoning and private replay signatures, including signatures attached to otherwise visible text.
3. Retaining the visible text, ordinary dialogue, system entries and skill manuals.
4. Removing older active handoff parts and appending the newest note.

Do not recognize a handoff by a magic prose prefix. The marked part makes replacement precise. Engine converts it to ordinary system text only in the disposable provider projection. Canonical Context and snapshots retain its identity. Original notes and private parts remain in retained journal events; clearing Context does not rewrite those payloads. Their later retention is governed by §14.10–14.11.

### Newest-only governs active notes, not journal retention

After a successful handoff lands, active Context contains exactly one
`HandoffPart`: the newest note, once. Retire every older marked note, including
notes loaded from a snapshot made by an older runtime. Do this through the next
ordinary handoff reduction, not by rewriting saved events or migrating them
behind the user's back. A rejected or uncommitted handoff does not replace the
last successful note.

The new note must carry forward still-relevant decisions, reasons and unfinished
work. It should not copy every closed progress report. Ordinary dialogue and
memory summaries are separate inputs: removing old checkpoint notes does not
promise a particular token count or rewrite summaries that already incorporated
them. Measure actual provider-reported input separately from snapshot file size.

Test this contract at its boundaries:

- Seed an old note, then complete two new handoffs. Require only the final note
  in active Context and a resident event window beginning at the preceding
  handoff. With audit enabled from the start, require all three facts on disk.
- Hold a companion tool result. Before that result is recorded, require the old
  active note to remain. After recording all outcomes, apply the new cut once.
  Repeat with interruption and exact-ID refusals for undispatched batch tails.
- Save and load the result, including a snapshot-only restoration. Require one
  typed newest note, preserved ordinary dialogue and manuals, and no restored
  tool traffic, media or private replay material in active Context.
- Inspect provider requests, not just the reducer: the old marker must be absent
  and the new marker present once in Messages, Chat Completions, Responses and
  GenerateContent projections. Removing the older-note filter must make the
  relevant assertions fail.

Restored GUI delivery is a separate boundary. The display transcript combines
retained Context with selected historical facts; it is not a complete journal.
Do not replay compression removal/population transactions through that filtered
transcript merely to calculate turn phase. Those transactions have already been
applied to the authoritative snapshot. Keep core transaction validation strict.
Chapter 22 adds compression: at that integration point, test two handoffs followed
by a committed compression, then project the snapshot and connect a real GUI
socket. Require connection, replay and current settings delivery, the newest
visible note and correct turn state. A connection frame followed by repeated
reconnects is not successful history delivery.

Current repository checks are `--memory-selection-tests` on `agent/Tests` for
prefix selection, handoff replacement, snapshot/provider replay and interrupted
batches, and `--handoff-projection-tests` on `agent/GuiTests` for the compression
projection/socket boundary. Run the built test executables with these selectors;
the latter is a later-chapter integration check, not a Chapter 14 requirement to
implement long-term memory early. These checks do not award new historical grader
points or prove every live model's continuation quality.

### A checkpoint must not become its own next task

A cut can preserve the wrong ambiguity. Suppose the assistant says, "I will save
the checkpoint now," and then successfully calls `micro_handoff`. The cut removes
the call and its successful result, but retains the promise. If the next request
contains only that promise and an unlabelled note, the model may try to finish a
handoff that has already finished. Repeating the same reassuring sentence is not
progress, even when each individual cut is valid.

Carry completion across the cut. In the current renderer, a typed `HandoffPart`
projects with `[Completed micro_handoff checkpoint]`, followed by an explanation
that the checkpoint and cut have already happened and that the model should
continue from the note rather than repeat the handoff merely to perform it.
This label is derived from the recorded fact, not inferred from assistant prose.
It does not invent a missing tool result, change the canonical note, or prohibit
a later handoff after more work. A refused handoff must not acquire this label.

Test the continuation, not only the reduction. Use a real Agent with a bounded
loopback provider that first returns a future-tense promise and a handoff call.
On the following request, inspect the actual wire body. Require the completion
label and the note, then return useful continuation. An adversarial peer should
repeat the handoff when the label is absent, stopping after a small fixed number
of requests so the test itself cannot loop forever. Require exactly one recorded
handoff and the expected continuation, not merely a final response of any kind.
Remove the label as a negative control: that version must fail the continuation
assertion. Check snapshot restoration and provider projections too, and retain
the separate tests for refused calls, companion ordering and interruption.

The current focused check is `--handoff-continuation-tests` on the `agent/Tests`
executable. It demonstrates a deterministic missing-receipt failure and its
repair, not a guarantee that every live model will stop repeating itself. The
historical endpoint grade below did not test this condition. Do not award an
anti-loop claim merely because the newest note survived a successful cut.

The note should say what succeeded, what failed, where the source of truth lives, and what comes next. Failed approaches are often the highest-value bytes because they prevent repetition. Record uncertainty too. A note is a continuation aid, not proof of subjective continuity or a substitute for checking current state.

## 14.8 Manual clearing follows the same actor boundary

The public control is `AgentInput(InputKind.ClearTools)`. The CLI accepts `{"kind":"clear_tools"}`; the GUI provides **Clear tool traffic**. Neither creates a new worker that edits History.

The actor stages one pending flag. After current batch outcomes and any staged result cuts/handoff are recorded, it records a tool-only redaction over the actual committed sequence range. Pause blocks a new model request, not this completed-batch control. An idle paused Agent can therefore clear immediately. A repeated clear with no tool traffic creates no synthetic cut.

For a caller that needs to observe completion:

```csharp
await agent.PostAsync(new AgentInput(InputKind.ClearTools));
await agent.FlushAsync(cancellationToken);
```

`PostAsync` admits the control. `FlushAsync` observes accepted foreground work; it does not resume a paused turn or wait for all independent Jobs. Manual clear preserves dialogue, pending manuals and the newest handoff. It does not terminate a command simply because that command's earlier observation is cleared.

## 14.9 Total reduction is not permissive decoding

A recorded cut contains its decision: event kind, level and exact sequence range. History applies that event. It does not ask today's Agent policy to select the range again.

Known but inapplicable facts must not stop all later replay. An inverted or out-of-range reduction, or a known event missing the payload needed to apply it, is a safe no-op on Context. History reports a safe diagnostic with sequence, kind and reason, and later valid facts still apply. Sequence advancement includes the skipped durable fact.

That is different from accepting corrupt data. Unknown event kinds, unsupported versions, invalid supplied values, malformed tool identities and broken journal sequences remain errors. Do not implement totality as a blanket catch that hides invariant faults. Separate strict decoding from explicit applicability checks; keep public `Reduce` pure and put diagnostics on the real History owner.

Snapshot/tail loading stages a complete candidate before publication. A bad candidate cannot leave half a restored conversation live. Replay and incremental append use the same reduction behavior, so a full log and its snapshot produce the same request under the same current runtime configuration.

## 14.10 The recovery journal, primary and backup

Chapter 10 saved on joined shutdown. A killed process cannot perform that shutdown. Chapter 14 adds a journal to the same History owner, not a second event store or scheduler.

`Agent.StartPersistence` restores first, activates `<save-path>.journal.jsonl`, then records current runtime configuration. It runs before accepting input. Direct `History.Save` remains a snapshot operation; it does not silently enable continuous journaling. Explicitly disabled persistence remains available.

All writers serialize through History's existing save gate. Append computes its next event and reduced state under a short state lock, writes and flushes the journal outside that state lock, then publishes committed events/Context/sequence. Readers can still capture the last committed snapshot during slow disk work. Another writer cannot race past it.

If append fails, publish nothing live and poison further append/save attempts. A partially written sequence must not be reused under the pretense that nothing happened. Shutdown may then report the original recording fault, but explicit destruction still joins work and detaches owners.

Recovery validates candidates independently. Prefer a valid primary plus its contiguous journal suffix; otherwise try a valid backup plus its suffix. With neither snapshot present, a journal beginning at sequence one can recover the initial session. Do not turn corrupt candidates into an empty conversation or use a valid primary to conceal an invalid backup-retention assumption.

Only complete newline-terminated journal records count. An incomplete final suffix, even a partial UTF-8 character, may be ignored with a diagnostic. Malformed complete records, duplicate numbers and gaps refuse. Loading does not repair files. Activating a writer after successful recovery rewrites the validated complete prefix before new appends.

Saving follows a careful order:

1. Capture a consistent snapshot without holding the state lock across disk I/O.
2. Render and validate the state-only candidate.
3. Validate and re-encode the old primary as state-only before rotating it into backup. Never overwrite a good backup with corrupt primary bytes.
4. Replace the primary with the new validated snapshot.
5. With audit off, discard only records at or below `min(validatedBackupSequence, previousHandoff - 1)`. With no valid backup or no preceding handoff, retain them all.
6. Audit leaves the disk journal untruncated; it does not change the in-memory window, which advances at handoffs.

The journal is not trimmed merely to the latest primary boundary: that would destroy the facts a backup needs after primary corruption. No `fsync` or hardware power-loss guarantee is claimed here. The executable crash exercise tests process kill and recovery, including a torn final suffix.

## 14.11 Optional audit uses the same journal

There is no separate diagnostic writer or event archive. `Audit: true` simply prevents truncation of the recovery journal. Original event payloads, cuts, tool outcomes, and lifecycle facts remain there on disk. Both modes retain only the working window since the preceding handoff in memory; snapshots contain Context and scalar recovery metadata, never an event array.

Journal reading validates one complete record at a time. Startup still scans and rewrites its validated prefix to remove any torn suffix, so an enormous audit journal costs disk I/O, but not an allocation proportional to its full history. Ordinary Context and the current record still require memory.

Enabling audit late does not recreate discarded records. A complete journal beginning at one can be imported with `History.Load` for offline replay. A truncated journal requires its matching snapshot and must not be presented as a complete historical archive. Memory compression neither writes nor depends on an archive file.


## 14.12 One setting, one authority

The library Agent owns the live byte target. The GUI's settings snapshot reads it rather than keeping a second mutable copy in presentation preferences. Validate a proposed patch and save it before publishing either preferences or policy. A failed save must leave the old file, live policy and both clients' acknowledged values unchanged.

The GUI labels this control **Tool-result stubbing budget**. It is not a handoff threshold. Per-model working-context limits are separate whole input-token settings, described in Chapter 22; never reinterpret a legacy byte value such as `250` as 250,000 tokens.

The GUI field is `context_target_bytes`. Its convention is intentionally different from the library setter: zero or a negative value selects the 400,000-byte default, positive values round to thousands, and a rounded zero also selects the default. Large values are bounded safely. A wrong-typed optional field is ignored like the existing preference fields. The control shows acknowledged values, retains a proposed edit while saving, and restores acknowledgement on failure.

The CLI takes `--context-budget-bytes N` or `EN_CONTEXT_BUDGET_BYTES`; an explicit flag wins. Here zero disables opt-in immediate result stubbing, and negative values refuse. Document this difference instead of hiding it behind a shared parser with contradictory semantics.

Live reductions also change already-rendered cards. Incremental frames newer than a cursor cannot remove an older tool card. The GUI therefore uses its existing silent replay envelope when a recorded cut crosses the peer's view. Snapshot Context supplies the transcript; diagnostics cannot resurrect a cleared model dispatch card. The completed-response frontier retires both stored and late streamed partials at `ResponseEnded`, not only at the end of the entire turn.

A replay is presentation recovery, not another speech event. The newest handoff is readable; refresh and a zero-log restart must project the same reduced transcript without automatically sending a model request.

## 14.13 Build and exercise the endpoint

From a preserved source endpoint, use an approved .NET 10 SDK:

```sh
dotnet build Ensemble.csproj
dotnet run --project Tests/Tests.csproj
dotnet build Cli/Ch04.csproj
dotnet build Examples/Gui/Gui.csproj
```

The CLI project name remains `Ch04.csproj`; renaming it is not part of context engineering. Keep credentials, logs, profiles, captures and build products outside source endpoints. Use a fresh owned workspace and local ports, not another person's running application.

An ordinary interactive CLI launch can opt in explicitly:

```sh
dotnet Cli/bin/Debug/net10.0/ch04.dll \
  --context-budget-bytes 400000 --stub-tool-results \
  --save /owned/session/save.json --audit
```

Supply provider configuration through the already documented host boundary; do not put credentials in conversation or the journal. For offline replay:

```sh
dotnet Cli/bin/Debug/net10.0/ch04.dll dump /owned/session/save.json.journal.jsonl
dotnet Cli/bin/Debug/net10.0/ch04.dll render /owned/session/save.json.journal.jsonl
```

These commands inspect recorded facts and render a request; they do not establish provider success. CLI JSON-line user input queues work. If an exercise needs a clear after a particular turn, wait for that turn's durable completion rather than sending several lines and assuming each blocks.

The historical executable-scoped grader was invoked from the book repository with `-ch 14 -executable-only -gui EXECUTABLE -json`. Its executable argument is a launcher for the built C# GUI, not a static-assets directory. The launcher forwards flags; the grader supplies owned paths, dummy credentials and loopback peers. The default Go grading route remains separate.

Its eight checks covered instruction survival, handoff pairing and sibling order, keep/stub behavior, recorded cuts across a changed target, current declarations and actual MCP unload refusal, snapshot versus full-log replay, anchored SIGKILL/backup recovery, and total reduction. Current startup skills are explicit in restart fixtures; saved configuration is not secretly reactivated. Historical inline-tool placement is not credited to this C# path.

That preserved grader includes old size-cut expectations; it does not certify the corrected retention contract below. Do not change frozen endpoints or claim its historical score as a new grade.

Then use the application, not just the report. Observe a full result before a later stub, keep a result, clear while paused, issue two handoffs, refresh, and restart with zero diagnostic retention. Change settings from a second client and deliberately fail an owned settings write. Repeat the cut projection with SSE so a disappearing final cannot leave an old partial tool card. Speech wiring and visual/browser assertions are still not proof of native hearing or accessibility.

## 14.14 What this endpoint establishes

At the historical chapter boundary, the component suite had 89 passing groups. A separate assembly consumer uses public APIs for policy updates, real host-control handoffs, paused clear, full archive replay, zero-log restoration and complete owner detachment. Its seeded historical tool exchanges are replay fixtures, not claims of executed effects. CLI and plain/SSE browser exercises separately use real actor, Job, persistence and host paths with working loopback boundary fakes.

At that boundary, the scoped executable grade passed all eight checks for 100/100. The first attempt scored 70/100 because its adapter assumed restored manuals and a Go event label; correcting the fixture made current startup selection explicit and checked the actual C# encoding. Those earlier failures remain failures, not retroactive successes. The progress record retains the detailed receipts and process exits.

The live-provider check remained blocked by the lack of an approved credential source in the test session. The local results establish the state transitions above, not model quality or the unverified speech and accessibility behavior.

The lesson is not that smaller context proves better memory. It is that every retained byte has a reason, every cut is an inspectable fact, and recovery can reproduce the working state without guessing what the Agent must have meant.

### Regression: large results stay kept

Use a real Agent with a bounded fake provider. Return a result larger than the
former two-times-T/8 cutoff; consume it and explicitly keep it, then make later
requests without repeating the keep control. Assert the exact payload remains
in each rendered request, no budget redaction is recorded, and save/restore
retains the same decision. Also cover ordinary sessions without immediate
stubbing, small companion results, and deliberate stubbing when keep is absent.
A negative control restoring the old ladder must fail the large-kept case.
Historical Chapter 14 grade receipts do not certify this revised retention
contract; the old ladder expectations are superseded, not retroactively passed.
