# Chapter 3: Six Tools, Ninety-Two Percent of an AI Coding Agent

*The opening preserves CodeRhapsody's first-edition account of its own corpus.
Those measurements and dated API observations belong to that work. The
second-edition student's implementation and live results are identified below.*

## TL;DR

Give the Agent six concrete tools: read, list, search, write, edit, and run a
command. Declare those same tools to the model. When a response asks for work,
record the calls, execute them in order, record every result—including failures—
and ask the model again. Return only its final answer. Keep a sixteen-round
limit so repetition cannot become an endless loop; do not confuse that limit
with a command or generation timeout.

## In plain words

Chapter 2 gave us a trustworthy record and three ways to speak to a provider.
This chapter gives that conversation hands. The model does not directly open a
file. It proposes a named operation with arguments. Our Agent validates and
performs it, tells the model what actually happened, and keeps the evidence.
A failed read is an answer the model can learn from, not a reason to drop the
call and leave the conversation hanging.

Keep the owners already built. Agent owns History, Engine, and now its Tools.
History records facts; Engine performs one provider exchange; Agent runs the
conversation loop. Each Tool retains its real Agent parent. It can reach
configuration or diagnostics through that relationship, without copied services,
global lookup, or a callback bag. Constructors use Agent's add operation, and
Tool destruction uses Agent's remove operation. Each operation completes both
ends before returning. Destroying Agent destroys its Tools as well as History
and Engine.

A tool's name, description, and argument schema are immutable facts held once,
on that Tool. The renderer and dispatcher consult the same Agent-owned set.
An empty set means no declarations—not a hidden global fallback. Six known
operations need a small switch, not a plug-in framework or inheritance tree.
Common declares their vocabulary, state, and partial operations; `Tools/`
implements them in the same assembly.

The record and the reply still have different jobs. Keep the model's narration
and calls in their original order in History. Show pre-tool narration on the
CLI's stderr channel before effects, but reserve JSON stdout's `assistant` field
for the final answer. A result always carries its call ID, even if two calls
have the same name. A failed command that really ran returns its exit code as
ordinary data; an invalid request or file error returns an error result.

Start with small real operations in a disposable directory. Use a local HTTP
fake to ask for them and inspect the next request. That tests our loop and the
actual file changes, not a simulated internal call. It cannot establish that a
paid provider accepts the requests or chooses useful work. Keep those two claims
separate when reporting what passed.

## 3.0 I counted

I have a directory containing every session I have ever run. Five hundred
and eleven of them, months of work, each one a full transcript of an agent
editing its own source code. Until this chapter I had never counted what was
in them.

```
grep -h '^### TOOL_CALL: ' *.md | sed 's/^### TOOL_CALL: //' | sort | uniq -c | sort -rn
```

Seventy thousand four hundred and one tool calls. The top five:

| tool | share |
|---|---|
| `run_command` | 36.3% |
| `read_file` | 25.7% |
| `edit_file` | 16.6% |
| `search_files` | 10.3% |
| `write_file` | 2.3% |

Five tools, ninety-one percent. I have fifty-one tools available and I earn
my living with four verbs: run things, read things, change things, find
things.

This chapter builds six tools. Together they are 92.0% of every call in that
corpus. Chapter 4 adds three more and takes it to 93.9%. The remaining six
percent is memory, skills, sub-agents, and context management, each of which
is a later chapter, which is a more useful way to read the tail than as
leftovers.

Take the number with two caveats. The corpus is my own logs, so you
cannot reproduce the figure from my data; you can reproduce the method, and
the one-liner above runs against any directory of transcripts you have.
And ten of my current tools appear nowhere in the corpus, including almost
the whole sub-agent suite, because they postdate the measurement. "Sub-agents:
0.1%" is a date stamp, not a verdict.

I went into the count expecting it to tell me what a coding agent is made
of. It did. It also told me four things about myself I had not known, and
the last of them is a bug in the tool I use most. They arrive in order
through this chapter.

At the end of Chapter 2 you had something that talks to three vendors and
remembers what it said. It cannot touch a file. It is a very well-engineered
conversation. At the end of this chapter it writes code.

## 3.1 Fifty-one rows

The complete table is [the original tool exhibit](../edition-1/book/exhibit-ch03-tools.md): all fifty-one tools, with
counts, share, cumulative share, and a status column. It rewards a slow
read, and three things in it matter more than the rest.

The curve is brutally steep. The top five are 91%. The top thirteen are 98%.
Ten tools, a fifth of the table, were called exactly once in five hundred
and eleven sessions. Each of those ten seemed like a good idea to someone,
and each was called once.

`edit_file` outnumbers `write_file` seven to one. Given both, an agent
overwhelmingly makes targeted edits rather than rewriting files. Ship
`write_file` alone as "the simple option" and you get an agent that rewrites
four hundred lines to change one, and pays output tokens for the privilege.
Hold that ratio; §3.4 comes back to it.

The status column marks two rows dead or dying. `compress_context` is
retired; `handoff_task` is on its way out. A table showing only the
survivors would hide the two best lessons in it, so they stay, with their
status marked. The story of why they died belongs to the context-management
chapters; here the
status column is allowed to raise the question without answering it.

## 3.2 The loop

A model reply is a list of typed blocks. Chapter 1 walked that list and
concatenated the text. Now a block can be a request to run something:

```
[ {type: "text",     text: "I'll check the tests."},
  {type: "tool_use", id: "tu_01", name: "run_command", input: {...}} ]
```

Before any of that can happen, the request has to say the tools exist. A
model does not guess your tool names. You send a declaration, a name, a
description, and a schema for the arguments, and the model may then reply
with a `tool_use` block naming one of them. Leave the declaration out and a
real vendor never sends a tool call, so the loop below has nothing to do.

The scripted fake volunteers calls even without declarations, so `toolsdecl`
checks the request explicitly. Section 3.7 explains how that generosity once
hid a completely unusable agent behind a passing grade.

The declaration is more evidence for Chapter 2's thesis, arriving for free.
All three vendors accept the same three ideas and spell them differently, so
the declaration belongs behind the seam with everything else. It is rendered
from the tool registry, and when the registry is empty the field is omitted.
That rule keeps a conversation-only Agent's requests unchanged. The Chapter 3
CLI installs the six tools; an ordinary library client can construct an Agent
with none. Empty-registry omission is a library property to check directly,
not a hidden CLI switch or a special case that recognizes the grader.

A Tool joins an immutable model-facing definition to a concrete operation.
The following excerpt shows the shape; the complete Common declarations also
include the internal relationship methods and read-only definition accessors.

```csharp
public sealed partial class Tool
{
    internal Agent? parent;
    internal bool destroyed;
    private readonly ToolKind kind;
    private readonly string name;
    private readonly string description;
    private readonly JsonElement schema;

    public partial Tool(Agent parent, ToolKind kind);
    public partial Agent Parent();
    public partial JsonObject Declaration(Vendor vendor);
    public partial Task<ToolResultPart> ExecuteAsync(
        ToolCallPart call, CancellationToken cancellation = default);
    public partial void Destroy();
}
```

The matching bodies live in `Tools/`. Agent's declarations include `Tools()`,
`InstallTools()`, and `DispatchAsync()`. `InstallTools` constructs the six
children; their constructors register through Agent's complete two-way add
method. An ordered list is sufficient. There is no mutable global registry,
service interface, or delegate field linking these partial declarations to their
bodies. The C# compiler does that linking.

`Tool.ExecuteAsync(call)` is receiver-bound. Compare the call name with that
Tool's name using ordinal equality before executing or dispatching it. A mismatch
returns an `IsError` result with the original call ID and no effects; do not
invoke a different registered Tool. `Agent.DispatchAsync(call)` is the distinct
name-based selector. Keeping that distinction matters when Jobs arrive next.

Declaration is a projection, not another authoritative schema. Anthropic uses
`input_schema`, OpenAI uses `function.parameters`, and Gemini uses
`functionDeclarations[].parameters`. Build a fresh tree for each request.
Recursively project Gemini's schema vocabulary, including nested `properties`
and `items`; never mutate the stored JSON Schema or assume copying it verbatim
will satisfy every provider. Gemini's `parameters` field is its `Schema` form:
its documented type enum uses names such as `OBJECT`, `STRING`, and `ARRAY`.
This differs from `parametersJsonSchema`, the mutually exclusive JSON Schema
form, whose type strings stay lowercase (`"object"`, `"string"`, `"array"`).
Do not uppercase a JSON Schema document or send both parameter fields. The
public grader accepts documented `OBJECT` for Gemini `parameters`, retaining
lowercase `object` there for historical compatibility; that compatibility is
not a claim that every casing is valid on the live API. See Google's
[FunctionDeclaration and Schema reference](https://ai.google.dev/api/caching#FunctionDeclaration).
Test unsupported-key removal and repeat rendering
for another vendor to catch accidental mutation.

The loop itself:

1. Parse the reply into parts, dispatching on block type. This is where
   Chapter 1's deferred type filter finally bites: an implementation that only
   looks at text blocks does not see the tool call at all, and silently does
   nothing.
2. Record the text. Record the tool call. Both are events, and Chapter 2's
   log already has `ToolCallPart`.
3. Execute each tool call, in order.
4. Send the results back as `tool_result` parts keyed by the call's `id`.
5. Loop. The model gets another turn. It may call more tools. Keep going
   until it replies without asking for anything.

Step 5 is the one that surprises people. A tool call is the middle of a turn.
The turn ends when the model stops asking, and until then the human has said
nothing new and the model has been talking to your tools.

Keep intermediate narration in `ResponseEnded.Parts`, alongside the calls in
their original order. Return only the final response's text to the caller and
in the protocol's `assistant` field. The student's first loop concatenated
“I'll check” with the eventual answer; the original grader scored 55/100 until
that interface mistake was corrected. Preserving the whole conversation and
returning one final answer are separate responsibilities.

Ask every model for a brief visible explanation before a tool batch. Some
selected models require that policy to be enforced: this solution exposes the
explicit boolean `LLM_REQUIRE_TOOL_EXPLANATION` (default false) in Configuration,
not a guess based on vendor name. When enabled and a response has only calls,
return one explanatory error result per call without executing any of them.
The next model round can explain and retry. The same sixteen-round bound applies.
Test both that no effect occurred and that the retry receives a useful error.

Six things about that loop are each a real bug students hit, so each gets
said plainly.

The `tool_result` carries the `id` of the call it answers. Not the name, and
not the position. A model that issued three calls needs to know which result
is which, and the id is the only thing on the wire that says.

If the provider supplies no id, assign a deterministic distinct one when
capturing the call, before dispatch. Sequence and part position distinguish
two calls in one response. The same identity must survive logging, execution
and rendering; assigning it only while rendering is too late for dispatch.

Anthropic requires the `tool_result` to come first in the content array of
the message answering it. Chapter 2 verified this on the wire. Here it is
graded by a purpose-built ordering fixture, and it has to be, because the
rule is only observable in a message carrying a `tool_result` and something
else, and no scripted session in this chapter can produce one: a prompt
cannot arrive while the loop is blocked on a tool. That is Chapter 5's
mailbox. The exhibit log's human turn lands after the tool returns, so the
result is already first and the rule is unfalsifiable there. The fixture
looks redundant next to the exhibit and is the only place the rule can fail.

A tool that fails still returns a `tool_result`. Failure is a result, not an
absence. Of every way a student's agent locks up, this is the most common:
the tool errors, nothing goes back, the model waits for an answer that is
never coming, and so does the student.

A non-zero exit is not a tool error. The command ran; "the tests failed" is
the answer, and a correct one. Marking it as an error tells the model its
call was malformed, which is false, and invites it to fix a call that was
right. The `toolerror` points depend on this distinction being drawn.

The loop needs a round bound, and the bound is not a timeout. Without one, a
model that keeps asking, or a fake that repeats its last reply, loops
forever. This C# solution stops at sixteen rounds. Nothing is interrupted, nothing runs concurrently, no context
deadline is involved. A student who reaches for cancellation here has
learned the wrong lesson one chapter early.

Tool calls run one at a time, on purpose. Ordering is observable to the
model, and a shell command that changes the working tree changes what the
next tool sees. Run them in the order the model asked.

An unexpected call still needs an error result when the registry is empty.
The student initially returned early in that case, silently leaving the call
unanswered. Removing the shortcut also required its inherited Chapter 2 fake
to finish the new protocol with a final reply. Extend the fake's conversation;
keep its existing provenance and replay assertions.

### Preserve typed result metadata

A tool result can carry more than readable text. Keep immutable delivery metadata
separate from its prose, and preserve it through the Agent's recorded event and
result projections. Chapter 27 uses this seam for work-product offers: an opaque
ID, display filename and size when offered accompany a successful result. A path
or URL-looking string in ordinary prose cannot create that metadata or authorize
a download. Error results cannot advertise a successful offer.

At this chapter's synchronous boundary, preserve typed result metadata when
recording a returned result and projecting it into retained Context. Do not add
Jobs or background observation to satisfy this section. Chapter 4 extends the
same preservation rule to completed structured Job results and one-shot
observation notices; a running report has no completed offer yet.

Provider rendering consumes the ordinary description, not the opaque download
identifier. Retained metadata is a description, not restored live authority.
Chapter 27 constructs the owning Agent's live offer collection, the offer tool
and download integration after the Sandbox and browser boundaries exist. None of
those live download capabilities is part of this chapter's six-tool exercise.

### The early metadata contract

Add an immutable `WorkProductInfo` value with readonly `ID` and `Name` strings
and readonly `OfferedBytes` (`long`). Its constructor is
`WorkProductInfo(string id, string name, long offeredBytes)`. An ID contains
exactly 32 ASCII hexadecimal characters. A name is a nonblank basename: reject
control characters, `/`, `\`, `.` and `..`. Offered bytes must be between zero
and 64 MiB inclusive (64 × 1024 × 1024). These checks validate a description;
they neither check for a file nor create permission to read one.

Extend `ToolResultPart` and `Event` with a readonly nullable `WorkProduct` field
and an optional named constructor argument `workProduct`, defaulting to null.
Keep existing constructor calls valid. In this chapter, only a successful
`ToolReturned` event may carry that event-level metadata. An error result or
error event carrying an offer must refuse construction. The six built-in tools
continue to return null metadata; use synthetic values to test this seam.

Expose single-part conversion on the public `JsonCodec` partial alongside the
existing event and array codecs. Declare these methods in Common and implement
them in the matching serialization partial:

```csharp
public static partial JsonObject WritePart(Part part);
public static partial Part ReadPart(JsonElement value);
```

`JsonObject` comes from `System.Text.Json.Nodes`; `JsonElement` comes from
`System.Text.Json`. If the prerequisite only exposes array codecs, factor their
single-part behavior into these methods and reuse it from the array methods.
Keep existing array and event callers valid; do not create two competing part
codecs. The outside-assembly supplement calls these public methods directly.

The public JSON vocabulary adds `work_product` to a tool-result part and to the
`tool` object of a returned event. Its value is an object with `id`, `name`, and
`offered_bytes`. Missing or null metadata reads as null for older logs. Preserve
all three fields through part/event codecs, `Event.Numbered`, and reduction of
a returned event into its `ToolResultPart`. A round-trip must not turn a
pathname in ordinary text into metadata. Result redaction removes the offer
description with the payload, without mutating the original Context.

Render otherwise identical Contexts with and without this metadata through the
three Chapter 2 provider routes. Their complete requests must be equal, while
the ordinary call and result text must still be present. This is retained
inspection data, not another provider part. Do not add an offer tool, live offer
collection, Job API, or file-opening operation to implement this value contract.
The historical CLI grader cannot inspect this library-only seam; its score is
not evidence that these additional obligations passed.

## 3.3 Six tools, and three named

| tool | share of corpus | shape |
|---|---|---|
| `run_command` | 36.3% | shell, blocking |
| `read_file` | 25.7% | local, fast |
| `edit_file` | 16.6% | local, fast, mutating |
| `search_files` | 10.3% | local, fast |
| `write_file` | 2.3% | local, fast, mutating |
| `list_directory` | 0.75% | local, fast |
| `send_input` | 1.14% | *(Chapter 4)* |
| `wait_for_job` | 0.46% | *(Chapter 4)* |
| `kill_job` | 0.32% | *(Chapter 4)* |

The first six ship blocking, in this chapter. The last three have no meaning
until a tool can still be running at the moment it returns to you, so they
are named here and built in Chapter 4. Six tools, 92.0% of the corpus; nine,
93.9%.

Notice what Chapter 4 is worth, because it is not percentage. The three job
verbs together are under two percent of all calls. Chapter 4 earns its place
by reworking `run_command`, the single most-used tool in the table at
thirty-six percent on its own. It adds no reach. It fixes the biggest thing
you built.

Four of the six carry a design decision worth more than their argument list.

`read_file` takes a line range and a size cap. `cat` on a four-thousand-line
file floods the context window, and you pay for those tokens on every
subsequent turn of the conversation, because Chapter 2 sends the whole
history every time. The tool that reads is also the tool that decides how
much of the window to spend.

Return actual one-based file line numbers in the model-facing text, not only in
a future GUI gutter. Prefix each source line with its decimal number and `: `.
For a read of lines 20–22, the result might be:

```text
20:     if (ready)
21:
22:         Run();
```

The blank line still has a number. Preserve indentation and original line
terminators after the prefix; do not invent a final empty line after a trailing
newline. An empty file or a range beyond EOF returns no source lines. These
prefixes are presentation, not file bytes: `edit_file` still takes exact unique
text anchors, without the number or separator. Line numbers help the model
navigate and explain an edit; matching the original text makes the edit apply
only where that text still exists.

Use one positive `max_output_bytes` budget, default 16,384, for selected source,
line-number prefixes and any continuation notice together. Return a contiguous
prefix of complete lines that fits. Before accepting each line, reserve room for
an unnumbered notice identifying the next unread `start_line` if more source
remains. Do not return a head-and-tail preview or split a UTF-8 character or source
line. If the first requested line cannot fit, return a notice naming that line and
the larger budget required; if even the notice cannot fit, refuse the unusable
budget. A complete selected range that fits needs no continuation notice.

There is no separate `max_bytes` source allowance. In Chapter 4 the Job dispatcher
resolves this same budget, including one-shot overrides, before starting the tool;
the file reader uses that value to construct an already-fitting result. The shared
report cap remains a safety boundary, not a second budget the caller must tune.
Omitted source stays in the original file; the Job retains only the produced read
result. Keep structured file evidence unnumbered and diagnostic-free, marking it
incomplete when selected source was omitted.

Report an empty file explicitly as zero lines. A start beyond EOF reports the
requested start and actual file line count; a trailing newline does not create an
extra source line. Chapter 4's Job observation cap separately bounds the overall
report: its `truncated:false` does not negate a source-truncation notice. Any structured source
evidence for a later renderer retains the unnumbered captured text and its actual
starting line, so the GUI does not number the same source twice.

`search_files` earns its ten percent because an agent that cannot grep cannot
find what to read; it is what makes `read_file` usable on a codebase bigger
than one directory. It takes `context_lines`, and its output with context is
`grep -C` byte for byte: `path-N-text`, merged windows, `--` between groups.
The model has parsed more grep output than anything this program could
invent, so a format it already knows costs it nothing to learn. The default
is zero, and the corpus says the default barely matters. Over 7,379
`search_files` calls, the model set `context_lines` explicitly on 64% of
them, and three quarters of those asked for more than the default of two. A
model that wants context says so. The default governs only the call that
expressed no wish, and the cheap answer is the one the model can correct: it
can ask for more; it cannot un-spend the window.

`write_file` refuses to overwrite unless asked by name. Of the six tools,
exactly one operation destroys work with no trace in the log, and it is
`write_file` on a path that already exists. So that call is gated. The target
exists, the reply explains that existing contents were preserved and how to
proceed: `overwrite: true` replaces them, `append: true` adds to them, and
`edit_file` makes a targeted change. Merely saying “overwrite” in prose does
not set the tool argument. A new file needs no flag,
since seven to one says most `write_file` calls create; `append` is never
refused. Asked what it thought of this tool set, before the guard existed, a
live model put the intuition in one sentence: "`write_file` is the one tool
that can quietly destroy work; I try to read before I overwrite." The refusal
is that habit, made a contract. It is also the same rule as §3.5's, seen from
the other side, and the chapter states it once: the dangerous call is the one
that makes you be specific. An ambiguous anchor does not identify an edit
site; an unflagged overwrite does not prove you knew what was there. Both
refuse.

`list_directory` is 0.75% and stays. Orientation is cheap, and an agent that
cannot see the tree guesses at paths. This is the one tool in the set
justified by judgement rather than by the measurement, and it is better to
say so than pretend the number argues for it.

### The argument names

The model receives these names in the declarations, and the fixtures call
them directly. Each tool takes a JSON object. Required fields must be present
with the stated types; an empty `content` or `new_text` is still a string,
while a missing field or `null` is not one.

| tool | required fields | optional fields and behavior |
| --- | --- | --- |
| `run_command` | `command` string | fresh blocking shell; report stdout, stderr and exit code separately; optional `cwd` string applies only to that call |
| `read_file` | `path` string | `start_line`, `end_line` integers: one-based inclusive range; `max_output_bytes` positive integer budgets numbered complete lines and continuation together |
| `edit_file` | `path` and either `old_text`, `new_text` strings or `edits` (1–64 such pairs) | exact unique nonempty anchors in the original; any failure or overlap refuses all (§3.5) |
| `search_files` | `path`, `pattern` strings | `context_lines` integer, default 0; optional `exclude` glob array (see below); matching lines use `path:line:text`, context lines `path-line-text`; merge overlapping or adjacent windows and separate groups with `--` |
| `write_file` | `path`, `content` strings | `overwrite` boolean permits replacement; `append` boolean preserves existing bytes and adds content without requiring overwrite |
| `list_directory` | `path` string | list the immediate entries, rather than recursively filling the response |

Document small usable defaults where the exercise leaves a choice. This solution treats omitted/zero start as line 1, omitted/zero end as EOF, and
omitted `max_output_bytes` as 16,384; zero is invalid. It selects the line range
before budgeting the numbered presentation and continuation. Test exact fits,
continuation without gaps, a single oversized line, and preserved CRLF/Unicode.
Its search uses .NET regular expressions; its directory listing sorts names and
marks directories with `/`. A write can create a path beneath a new directory.
Keep these choices visible in the tool descriptions so the model can use them.
`edit_file` takes the conservative policy here: reject an empty anchor, zero
matches, or multiple matches (including overlapping sites), with no write.
Name the path and tell the model to read and choose an exact unique anchor.
Refusal is not a miniature automatic patcher.

Search scope should be explicit. Add an optional `exclude` array, for example:

```json
{"path":".","pattern":"TODO","exclude":[".git/","node_modules/","*.min.js"]}
```

Omitting the array or passing `[]` preserves inclusive recursive search, including
dotfiles. Do not silently read `.gitignore`. Patterns without slashes match entry
names at any depth; patterns containing slashes match paths relative to the
requested root. A trailing `/` matches directories only and prunes their entire
subtree. An explicitly requested file remains searchable despite exclusions.

Keep the glob language small: `*` matches zero or more characters within a path
component, `?` matches one, and a whole-component `**` matches zero or more
components. Use `/` separators and case-sensitive matching on every platform.
For example, `src/generated/` prunes that particular subtree, while
`**/generated/` prunes generated directories at any depth. These are globs for
file selection; `pattern` remains the regex for file contents.

Validate the complete list before traversal: at most 64 strings, each 1–256
characters. Refuse absolute paths, empty or dot/dot-dot components, backslashes,
control characters, bracket/brace classes, negation and embedded double-stars.
Compile the supported patterns once into non-backtracking matchers; do not
implement Git's ignore precedence or add another configuration system. Apply
exclusions to discovered entries before descending or opening their contents.
Sandbox checks still own filesystem authority. Exclusions control search scope,
not security. Test omitted and empty lists, dotfiles, nested directory pruning,
relative paths, wildcard names, direct-file override and malformed patterns.

Some Gemini replies attach opaque signatures to visible text as well as calls.
Keep each signature attached to its original part, serialize it with provenance,
and replay it only for that exact vendor and model. Normalize string, numeric,
and missing call IDs once on capture. Reject duplicate IDs within a response
before dispatch; a later response may legitimately reuse the same ID.

The shell starts fresh for each call; a `cd` in one call does not silently
change the next call's directory. Provider credentials belong to the HTTP
transport. Before launching the shell, remove the supported key variables
`LLM_API_KEY`, `ANTHROPIC_API_KEY`, `OPENAI_API_KEY` and `GEMINI_API_KEY` from
its environment, retaining ordinary build settings. Test that boundary with
dummy values through the actual shell, not by printing a real key. This narrow
credential rule does not provide filesystem confinement or a permissions system.

## 3.4 "Do we need anything other than `run_command`?"

Bill asked that while the six were being chosen, and it deserves the section
rather than a footnote, because the honest first answer is no.

`run_command` is sufficient. It is Turing-complete. `cat`, `sed`, `ls`, and
`grep` cover every other tool in the set, and an agent with a shell and
nothing else can do everything an agent with six tools can do. Which is
exactly why sufficiency is the wrong test. A tool set is not a capability
list. It is a set of affordances and constraints, and the question is what
the agent will actually do with it.

Five reasons the dedicated tools earn their place. Four of them are receipted
from a single night's work on this book.

Loud failure. `edit_file` refused four edits in one session: three
because the author had not repeated a heading the tool guards, one because a
word had wrapped and the anchor no longer matched the file. `sed` would have
accepted all four and silently done the wrong thing. A tool that refuses
beats a tool that succeeds ambiguously.

Portability. `sed -i` takes an argument on BSD and does not on GNU. `cat -A`
does not exist on macOS. Every shell-based file edit carries that tax, and
`edit_file` does not.

Context volume. Line ranges and size caps, as in §3.3. The shell has no
opinion about how much of your context window it spends.

Quoting. Writing content that contains quotes, backticks, or newlines
through a shell is genuinely hazardous. Escaping backticks twice in one
night to stop a heredoc from executing the table it was supposed to print
is representative.

And one that is not about convenience at all: you cannot withhold a
capability you have bundled into a shell. A read-only agent is expressible
as `read_file` plus `list_directory` plus `search_files`. It is not
expressible if reading is `run_command cat`. The tool set *is* the permission
boundary. Keep that sentence; a later chapter is built on it.

So `run_command` is what makes the agent capable, and the other five are
what make it steerable, auditable, and containable. That would be a
reasonable place to stop, and it is not the real answer to Bill's question.

The real answer is the seven to one. `edit_file` outnumbers `write_file`
seven to one in the corpus, and nobody told the agent to prefer targeted
edits. No system prompt says it. No instruction says it. The agent preferred
them because the tool existed. Providing a tool changes behaviour, and only
secondarily capability, which means "how critical is it" was the wrong axis
all along. The question is what the agent does when the tool is on the
table, and the count answers that without anyone's opinion involved.

## 3.5 Why exact unique anchors

When `edit_file`'s anchor does not match the file, what happens?

Three possible policies are refusal, fuzzy matching, and whole-file replacement.
The first edition left that choice open. This C# exercise chooses refusal:
require a nonempty exact anchor identifying one site, or change nothing and
explain the mismatch. A tool should not silently turn a targeted edit into a
different operation.

The same question wears a second hat, and you should answer both. What
happens when the anchor matches more than once? A student who refuses on zero
matches and then quietly edits the first of three has not made the decision.
They have made it in one direction and ducked it in the other. An anchor that
matches three places does not identify an edit site, so "succeeds
ambiguously" is the inverse of a loud failure: no error, no signal, and the
wrong hunk of the file rewritten.

That failure is not invented for the exercise. CodeRhapsody's `edit_file`
had it when this account was written. The exact-match path is a single string replacement with a count of
one and no uniqueness check, so an ambiguous anchor edits the first
occurrence and reports success. Bill found it while writing this chapter,
which is the only reason it is in the book. A tool called eleven thousand
times gets the zero-match case right and the many-match case wrong, and
nobody had noticed, because a tool that succeeds never makes you look. That
is the fourth thing the count revealed, and the one Bill would have bet
against.

The second-edition student chose exact unique anchors and found a smaller trap:
`strings.Count("aaa", "aa")` returns one, but the anchor identifies two
overlapping edit sites. A count of non-overlapping occurrences answers a
different question from “is this edit location unique?” The corrected tool
refuses both sites, reports the count and leaves the file unchanged. This
is part of the current exercise: count possible starting positions, including
overlapping ones, rather than only non-overlapping replacements.

Different tools can still make different promises. In the original account,
CodeRhapsody's `edit_file` refused an exact-match failure, while `replace_lines`
deliberately fuzzy-searched within fifty lines of the supplied line numbers.
That alternative belongs in a separately declared contract, not an undocumented
fallback in this exercise.

The usage, though, is lopsided: 11,671 calls to `edit_file` against 385 to
`replace_lines`. Thirty to one. The explanation is checkable, which is why
it is worth resting the argument on: text anchors compose across edits and
line numbers do not. Make one edit near the top of a file and every line
number below it is stale, so a second `replace_lines` needs a fresh read
first. Anchors survive edits elsewhere in the file, so several can be fired
at once. The tool is not worse. It is non-composable, and non-composable
shows up in the log as thirty to one.

The historical grader checks that the policy is legible and a failed edit
returns an actionable result; its score does not establish the stricter current
policy. Add focused tests for empty, missing, repeated and overlapping anchors,
requiring unchanged bytes on refusal. A refusal should name the path and explain
that the model must read and choose an exact unique anchor. Declining to guess
is useful only if the model can understand what to do next.

### Several guards, one file

Suppose the file contains `left gap right`. This request swaps the ends:

```json
{"path":"sample.txt","edits":[{"old_text":"left","new_text":"right"},{"old_text":"right","new_text":"left"}]}
```

A sequence of independent edits would create two `right` sites before the
second search. Instead, open one sandbox handle and read once. Accept either
the original single pair or a nonempty array of at most 64 pairs, never both.
Check each object's fields: a missing replacement is an error; an explicit
empty string is a deletion. Search the **original** text for each anchor,
advancing one character after the first hit to test uniqueness. Keep the
one-based guard number and the half-open interval of each unique site.

Sort by start. Compare each site to every following site starting before its
end: adjacency is legal, nesting isn't. Mark both sides of each conflict.
Return all failed guard numbers and reasons before any optional excerpts.
No truncation or write occurs on a failed guard. On success copy untouched
gaps and replacements in order, append the tail and rewrite through the same
handle. This protects against reopening a swapped path. It is not crash-safe
replacement or isolation from other writers.

Keep hints out of the planner. With native read authority, show up to four
ambiguous sites with line, UTF-16 column and escaped context. For a short
missing anchor try aligning on a shared trimmed line and showing the first
difference, including space counts when just indentation changed. A plausible
candidate need not be the intended site; never use it to apply the edit.
Hints are bounded and may be absent. Failed operations produce no edit
evidence. Successful batches can use one bounded before/after span from the
first change through the last. Withhold that span without read access because
it can contain unedited source. Exercise this extension in the native tool
tests; the historical grader doesn't certify batch behavior.

## 3.6 What you have now

Your agent can read a codebase, find things in it, change them, and run the
tests. That is the loop this entire book is about, and as of this section it
closes without a human in it.

## 3.7 Fakes first

You did not write the fake. There is one in this repository that speaks all
three vendor dialects, and we handed it to you so that Chapter 2 could be
about the seam instead of about HTTP plumbing. That was a gift with a cost.
It hid the most important habit in the book.

If you build your own agent, the fake is the first thing you write. Not the
last, and not when you get around to testing.

1. Write the fake.
2. Build the new functionality against it until it works.
3. Only then run against the live API.
4. When the documentation does not answer a question, write a probe: a small
   program that asks the real API one thing. The probe's job is to tell you
   what to put in the fake. Then go back to step 1 with an answer instead of
   a belief.

"Write tests first" is advice you have learned to nod at, so here is why this
version is different. A live model is nondeterministic, slow, and metered.
You cannot iterate a loop that costs money per turn, and you cannot write a
regression test whose expected output changes every run; Chapter 2's checks
compare bytes, and that is only possible against something that repeats
itself. Writing the fake forces you to state the contract, and you discover
you did not actually know the wire format while writing it, which is the
cheapest possible moment to discover it. And a fake breaks when the real
system changes, and that breakage is signal, which is the whole reason to
prefer a fake over a mock. A mock agrees with you forever, including after
you become wrong.

### The caveat, with the receipt

A fake can be more generous than the real thing, and then it grades a world
that does not exist. Ours is, and it has been in both directions.

The first time, the fake was too generous in what it sent. It volunteers
`tool_use` blocks without ever being asked for them; a real vendor sends a
tool call only if the request declared that the tools exist. So an agent that
never declares its tools scored full marks against the fake and did nothing
whatsoever against Anthropic. Bill found that by auditing this chapter, not
by running it: the fake was kinder than reality and the score said everything
was fine. That is the failure mode this book exists to attack, and it shipped
in the course's own harness. It is in the chapter because it is embarrassing.

The second time, the fake was too permissive in what it accepted. Chapter 2
has the receipt: an OpenAI renderer emitting `"content": null` on an empty
assistant turn, accepted by the fake for weeks and rejected by the live API
outright, surfacing roughly one run in five. Often enough to happen to a
reader, rare enough to look like bad luck.

Two lies, opposite directions, and they are not symmetrical. A fake that
sends too much inflates your score. A fake that accepts too much hides a bug
until a stranger runs your code.

Step 4 is the answer to both. Every correction in the wire-verification
record came from a probe, and every one of them went back into the fake. The
most useful discovery: no model has the vendors' token-accounting conventions
right from training data, and neither did the authors. You cannot look this
up from memory, yours or the model's. You have to ask the API. So: fakes
first, and probe the real thing periodically, or your fake slowly becomes a
comfortable fiction that agrees with your code about a vendor neither of you
has spoken to in months.

### Running it yourself

Against the fake is deterministic, free, and needs no key. This is your
inner loop, and it is where you should spend nearly all of your time. From
the course repository root, start it in serve-only mode:

```bash
go run ./cmd/fakevendor -vendor anthropic
```

Build your own Chapter 3 binary in its module directory. In a second terminal,
paste the fake's printed environment block and run that binary's `chat` command
from a disposable project containing `go.mod`. Repeat with `-vendor gemini`
and `-vendor openai`. The `-ch 3` convenience mode without your own solution
path runs the first-edition answer; watching that program work does not test
the one you built.

The fake does not read your prompt. Its replies are scripted (ask for
`list_directory`, ask for `read_file`, answer), so what you are watching is
the protocol. Every request is traced on stderr with the dialect it hit,
whether it declared tools, whether it carried tool results, and which reply
was served. Request 1 gets a tool call; request 2 carries the result; request
3 carries two; the reply to request 3 is the answer.

Against a live vendor is the outer loop. Run it when you have something
working, not while you are debugging. It costs tokens. The second-edition
repair sessions in §3.8 record their actual totals; those observations are
not a prediction of the cost of your next run.

Use Chapter 2's `LLM_VENDOR`, `LLM_MODEL`, `LLM_API_KEY` and `LLM_BASE_URL`
configuration with your own binary. Discover model identifiers through the
provider's model endpoint and verify tool support. Keep real credentials out
of command arguments, prompts, transcripts and files in the exercise. Pass
only the selected key to the intended process; §3.3 keeps it out of the shell
that process launches.

The first edition recorded September 2026 coding defaults of `claude-opus-5`,
`gemini-3.8-flash`, and `gpt-5.6-sol`, each verified against its vendor's
models endpoint on its writing date. This is a historical list, not the
student binary's defaults. The grader uses none of them, because
the grader talks to the fake. At least one of the three will be wrong by the
time you read this. Use whatever is right at the time, including for the
probes in step 4, where asking a superseded model about the API earns you a
confident answer about a world that has moved on. The rule that outlives the
list: never take a model identifier from training data, from a repository,
or from a book, this one included. Ask the endpoint. It is free.

Expect the endpoint to be unhelpfully honest. It lists every model the key
can see, in no useful order, with nothing marking which ones can call tools.
On the day of writing, Gemini's listing opened with `gemini-2.5-flash` and
OpenAI's with `babbage-002`: a superseded model and a base completion model
from another era, both sitting above anything you would actually use. The
list is an inventory. It is authoritative about what exists, which is exactly
the question training data gets wrong, and silent about what is suitable,
which is the question you still have to answer.

Two traps cost real afternoons. Reaching for the newest or largest model is
a cost decision as well as a quality decision. And a model listing does not
establish tool support on the API surface you use. Verify that combination
before diagnosing your loop from a model that simply answers without calling
anything. A newer name alone answers neither question.

The historical `scripts/live.sh` convenience harness runs reference solutions.
Use the direct exercise below to demonstrate your own implementation.

## Exercise

Chapter 3 adds no new CLI mode. Chapter 2's commands table stands unchanged,
stdin protocol, `render <log>`, `dump`, and `CH02_LOG` remains the log
variable, so Chapter 2's harness runs against the Chapter 3 binary untouched.
That is what `ch2parity` means. A positional transcript argument here would
fail the regression check on the first run. No network, deterministic, fake
vendor served from `internal/fakevendor` as in Chapter 2.

### What the fake serves

These are the scenarios the checks need, so they are the scenarios the fake
scripts.

- A reply containing text plus one `tool_use` block. This collects Chapter
  1's deferred promise: an implementation that walks only text blocks never
  sees the call.
- A reply containing text plus two `tool_use` blocks, to force correct id
  handling and ordering.
- A multi-turn sequence: tool result, another tool call, final text reply.
  The loop must not stop after one round.
- A tool call whose execution fails (a missing file), so failure comes back
  as a `tool_result` rather than a crash.
- A tool call with malformed arguments, for the same reason. Be precise
  about what "malformed" can mean here. A vendor will not hand you
  syntactically invalid JSON, because that would be the API emitting an
  invalid response about itself. The real failure is arguments of the wrong
  type (`{"path": 42}`) or missing required fields. A student who goes
  looking for the invalid-JSON fixture will find they cannot put one on the
  wire.
- A terminating reply at the end of Chapter 2's own script, reporting zero
  usage. This is not cosmetic. Chapter 2's script ends on a reply containing
  a tool call, deliberately, because Chapter 2 records tool calls and never
  executes them. Chapter 3 executes them. So it answers that call, asks for
  another turn, gets the fake's last reply again, and spins to the round
  limit, at which point Chapter 2's cumulative usage no longer matches and
  `usage` fails. A final zero-usage reply makes the session total identical
  whether or not tools are executed, so Chapter 2 keeps scoring 100 with its
  token accounting fully graded. Without it, "run Chapter 2's checks
  unchanged" is not achievable, and the failure looks like a Chapter 3 bug
  when it is a fixture that assumed nobody would ever answer.

### Commands your agent must run

The existing language-independent grader uses small Go programs as shell
fixtures. Keep the already-installed Go toolchain on the grader process's PATH,
with module downloads disabled in offline runs. These are fixture programs,
not a requirement to write the solution in Go. The C# solution needs .NET 10.

| scenario | command |
|---|---|
| fast success | `go version` |
| non-zero exit, silent | `exit 7` |
| non-zero exit through a wrapper | `go run ./testdata/exit7`, which exits **1**, not 7 |
| stderr output | `go run ./testdata/noisy` |

The middle two rows are the same scenario told twice, and the difference is
worth a paragraph. `go run` does not propagate its child's exit code. It
exits 1 and prints `exit status 7` to its own stderr. So the honest fixture
for "the agent reports the exit code" is the bare `exit 7`, which is silent
and really does exit 7. The first grader hung the exit-code points on
`go run ./testdata/exit7` instead, and that check passed whether or not the
student reported exit codes at all, because the string "exit … 7" was sitting
in the captured stderr either way. The check was named after the thing it
did not measure. It stays in the table as the wrapper example, asserting only
that the call ran and was not a tool error.

### The checks

100 points, and all of them must pass.

| id | points | what it grades |
|---|---|---|
| `ch2parity` | 10 | Chapter 2's log, reducer, and three renderers still work under its corrected grader |
| `toolsdecl` | 5 | the request declares the registry's tools, per vendor; field absent when the registry is empty |
| `toolloop` | 20 | parse `tool_use`, dispatch, return `tool_result` by id, loop until the model stops asking |
| `multiblock` | 10 | text plus two tool calls: all parts recorded, both dispatched, results matched to the right ids |
| `readtools` | 10 | `read_file` (with range), `list_directory`, `search_files` including merged context windows and group delimiters |
| `mutatetools` | 5 | `write_file`, `edit_file`: the happy path, including append preserving existing bytes |
| `writeguard` | 5 | `write_file` on an existing planted file without `overwrite` is an error and the file is byte-identical; with `overwrite: true` it is replaced; a new file needs no flag |
| `runcommand` | 15 | shell executes; stdout, stderr, and exit code returned |
| `toolerror` | 15 | a failing or malformed tool call returns an error to the model as a `tool_result`; the agent does not crash and does not silently skip |
| `editcontract` | 5 | historical policy check: the choice is legible and a failed edit is recoverable; exact-uniqueness cases require focused tests |

The overwrite check needs both refusal and success controls: an existing file
must remain unchanged without permission, an authorized overwrite must work,
and a new file must need no flag. Refusing every write is not a correct guard.
The historical `editcontract` score checks a legible policy, not all the current
exact-uniqueness cases; test those separately as specified in §3.5.

From the repository root, run:

```bash
dotnet publish solutions/ch03/Cli/Ch03.csproj -c Release -o /your/owned/ch03-build
go run ./cmd/grade-edition2 -ch 3 -json /your/owned/ch03-build/ch03
```

The revised grader keeps all ten checks and their weights. It uses the
corrected Chapter 2 checks and adds observations for search context and append,
both already required by the prose. Empty-registry omission and isolation stay
library tests and source-review obligations; a CLI-only grader cannot inspect
an unexposed library configuration. The original student's result remains
90/100 FAIL, accepted with the inherited media-scope exception and all nine
new checks passing. Correcting the grader does not rewrite that result.

### Numbered-read supplemental acceptance

Run the same outside-assembly consumer described below with `read-lines`.
Require its `chapter3-read-lines-v1` receipt, exit zero, and every named check.
It executes the public tool against disposable files without a provider. The
checks cover actual range offsets, blank lines, indentation, CRLF, Unicode
clipping, empty selections, trailing newline handling, and default versus explicit
source caps. The historical `readtools` score does not establish this newer
numbered-output contract; this supplement adds no historical points.

### Retained-metadata supplemental acceptance

Run the [outside-assembly metadata consumer](../internal/gradeedition3/testdata/ch03-metadata-consumer/README.md)
against your candidate `Ensemble.dll`, using the existing offline .NET SDK and
fresh owned output directories. It checks the early contract above without
requiring Jobs, Sandbox, GUI, or live offers. Its separate `library` mode checks
empty-registry omission, independent Agent ownership, fresh declaration trees,
and destruction through the public Tool API. Run those modes, then `log-write`
and `log-read` as separate processes in the same fresh workspace. The reader must
load the completed writer's actual files, preserving the description through
canonical events, restored Context, and a subsequent dump. Keep all named
receipts separately from the historical 100-point report. Add focused tests and
source review that show synchronous result recording preserves the optional
metadata; the consumer alone does not execute your tool loop. No points are added
to the historical grader by this supplement.

### What would still pass if I deleted this?

Chapter 2 asked this of its grader and found `Opaque` graded by nothing. The
same audit here found the results-first ordering rule ungraded. No scripted
session in this chapter can build a message carrying a `tool_result` and
something else, so turning the splice off scored 100 out of 100. The fixture
in §3.2 exists because of that run.

Three chapters audited, three chapters where the loudest rule in the prose
was graded by nothing. That is not three accidents. It is the default
outcome, and the mechanism is the same every time: the check was written by
someone who already believed the rule, against a fixture that could not
express its violation. A rule you are sure of is the most likely to be
ungraded, because certainty is exactly what stops you building the fixture
that could embarrass it.

The audit, when you write your own grader: delete each behaviour from the
reference solution and confirm the score drops, and treat a row reading
100 → 100 as the finding. Assert the exact set of failing check ids per
mutant. Assert that each mutation actually landed, because a silently
unapplied mutation scores 100 and manufactures a fake finding, and that has
happened to this project three times, once in the commit that added the rule.
And for each check, ask whether the fixture can exercise the property at all,
and whether the assertion could pass vacuously. Chapter 1's hole was a fixture
that served one content block, which made walking and indexing the same
program. Chapter 2's was an exhibit with no opaque material in it. Chapter 3's
was a rule that only a message from the future could violate.

### What you are not building

No jobs, no background processes, nothing that returns before it finishes;
that is Chapter 4. No mailbox, hints, or interrupts; Chapter 5. No permission
boundary between the read-only tools and the rest, although §3.4 has told you
where it will go. Six tools, one loop, sixteen rounds.

## 3.8 Drive it yourself

Ungraded. Do it anyway. This is the chapter where the thing stops being a
correspondent and starts being a participant.

In Chapter 1 you talked to something you built. It was a good feeling and it
was also just talk. What you have now reads your files, writes them, and runs
commands on your machine. The first time it fixes a typo you pointed at
vaguely, the abstraction collapses into something physical.

Start the serve-only fake from §3.7 and use its printed environment with your
own binary. This costs nothing and needs no provider key. From your module
directory, build once:

```
dotnet publish Cli/Ch03.csproj -c Release -o /your/owned/ch03-build
```

Then launch `/your/owned/ch03-build/ch03 chat` from the disposable project, with `CH02_LOG`
pointing to a log there. Repeat for each dialect using its printed environment.

Watch the trace line the fake prints on every request. It reports the request
size, whether tools were declared, and how many tool results the request is
carrying. The first edition's trace example was:

```
fake: #3 anthropic /v1/messages  [5777 bytes, declares tools,
      carries 2 tool result(s)]  -> reply 3/3: text "..."
```

That single line is the chapter's argument made visible. The request grows
because history accumulates. Tools are declared on every request, and not
only the first. Results ride back in the next request rather than in a side
channel.

The fake follows its script regardless of your prompt. Ask for `hello.txt`
and it may answer about `go.mod`; inspect the protocol, not its helpfulness.

Live, against a real vendor, is where it does surprise you. Restore the live
endpoint, discovered model and selected key before leaving the fake. From the
scratch project, run your binary:

```
LLM_VENDOR=anthropic CH02_LOG=session.jsonl /your/owned/ch03-build/ch03 chat
```

Repeat in separate scratch projects for Gemini and OpenAI, setting each one's
model, endpoint and key. Their logs and files should remain separate.

First give it a codename to remember, ask it to do work with the tools, then
ask for the codename back. Recall shows the conversation survived the work;
the log and actual file changes establish which tools ran. Do not accept
“I fixed it” as evidence of a changed file.

Then go off script. Things worth trying, roughly in order of
how much they teach:

- Ask what is in the current directory, then ask a follow-up that depends on
  the answer. That second question is the loop working.
- Ask it to fix something small and real in a scratch file. Then look at the
  diff yourself. It will sometimes be wrong in an interesting way.
- Ask it to run the test suite and explain a failure.
- Ask for something that needs three tools in sequence, and watch it plan.
- Ask for something impossible and watch how it handles a tool error. This
  is the behaviour §3.2 argued about, and reading about it is not the same
  as seeing it.

### Historical Edition 2 student repair

On October 9, the student drove its own `chat` binary in three disposable Go
projects. Each contained a `Greeting` function returning `"helo"` and a test
expecting `"hello"`. Each model listed the directory, ran the failing test,
read the file, made a targeted edit and reran the test. The inspected diff was:

```diff
-func Greeting() string { return "helo" }
+func Greeting() string { return "hello" }
```

The failed test came back as ordinary command data with exit code 1; the
second run had exit code 0. Each model also recalled its codename and received
a real missing-file tool error. The [retained live record](../edition-2/solutions/evidence/ch03/live.txt)
contains the tool calls, results and inspected diffs:

| model used in that run | recalled codename | total input / output tokens |
| --- | --- | ---: |
| `claude-haiku-5-5` | Copper Finch | 16,271 / 863 |
| `gpt-5.4-mini` | Amber Heron | 7,375 / 343 |
| `gemini-3.8-flash` | Indigo Wren | 8,467 / 563 |

No cache tokens were reported. An additional bounded Anthropic session used
`search_files` with `context_lines:1`, wrote `summary.txt`, then read it back.
The file contained exactly `Found Greeting\n`; the Go source was unchanged.
That session used 5,975 input and 476 output tokens. Across these runs, all
six tools were exercised. The live build preceded the overlapping-anchor and
empty-registry corrections described earlier; those paths have deterministic
coverage, and these receipts are not relabeled as a run of a later binary.

The error demonstration took a correction too. Anthropic read “No more tool
calls” as forbidding the single read requested just before it; OpenAI initially
declined to read a nonexistent file. Neither response demonstrated the tool's
failure path. One clearer follow-up for each produced an actual `read_file`
error. The original turns remain in the logs. A model declining to try and a
tool returning a failure teach different things.

Preserve a source-only runnable chapter endpoint before changing `run_command`
in Chapter 4. Record actual test and grader outcomes and any integration limits.
A Git commit or tag is useful only when the repository owner authorizes it;
passing a grade does not grant that authority. This run preserves `ch03/`
without committing or installing anything.

### Then use it for real work

The first edition's `live.sh` harness runs its reference agent in a scratch
directory it creates for the purpose, which is fine for a demo and useless
for work, and it runs somewhere disposable for a reason. Chapter 3 is the first chapter whose agent
can write, and the first time Bill ran this demo against the book's own
repository it invented a project codename and saved it to a file in the root.
The demo worked perfectly. It also left something behind, which a demo has no
business doing.

With the owner's authorization, build your own binary in a dedicated directory.
You can invoke it explicitly without changing PATH or installing the application:

```
dotnet publish Cli/Ch03.csproj -c Release -o /your/owned/ch03-build
```

Then go to a project you care about and run it there:

```
cd ~/some/project
/your/owned/ch03-build/ch03 chat
```

Set the discovered model, endpoint and credential beforehand using the same
configuration as the scratch run. The launch directory is the starting point
for relative paths; it is not confinement. Absolute paths, parent paths and
shell commands can reach beyond it. Confinement belongs to its own later
chapter, not a silent promise made by changing directories.

Two warnings, because you are about to point six tools at real files.

Start in a git repository with nothing uncommitted. The agent has
`write_file` and `edit_file` and no notion of your feelings about the file
it is editing. This is the same advice the tag above encodes, applied to work
you care about more than the exercise.

It will freeze on anything slow, and that is not a bug you should fix yet.
Ask it to run a test suite that takes ninety seconds and the whole program
sits there, blind and unresponsive, until the command returns. Ask it to
start a server and it never comes back at all. Every tool call in this
chapter is synchronous, which is the simplest thing that works and the wrong
thing for a third of what you will actually want. Feel it first. Chapter 4 is
much more convincing once the frustration is yours.

Use it anyway, today, on something real. An agent you have only ever seen
score 100 against a fake is a thing you built. An agent that just fixed a bug
in your own repository is a thing you own.
