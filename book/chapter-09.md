# Chapter 9 — Skills

## TL;DR

A skill is a small manual that grants a named set of tools. Each Agent owns a
concrete `Skills` manager. The manager validates a dependency closure, renders
its manuals, and records the entire activation in History before making it
visible. Request rendering and tool admission read the same recorded grants.
A tool that is not granted cannot execute, even if the model guesses its name.

The primary manual is rendered once at creation. Later manuals enter provider
**instruction context**, not ordinary tool-result prose. Loading never rewrites
the primary. Unloading in this chapter records a pending marker: instructions
and tools remain usable until a later chapter implements compaction-time removal.

The runnable endpoint is `solutions/ch09`. Its library, CLI, optional
GUI, and separate public-API example use C# 14/.NET 10 without downloaded packages.

## 9.1 In plain language

### A constitution and a shelf of manuals

The primary skill is the Agent's constitution. It says how to work and, for a
sandboxed Agent, roots the graph of manuals it may request. A loaded manual
supplies both instructions and the tools needed to follow them. Dependencies are supporting
manuals loaded automatically before the requested manual.

There are two different questions:

1. **Can this tool run?** Its name must be granted by an active skill.
2. **Has the model been told how to use it?** The corresponding rendered manual
   must be present in the request's instruction context.

Satisfying only one question is not enough. A prompt saying “you may write files”
does not enable a handler. Adding a handler does not teach the model the manual.
The recorded activation ties both facts together.

### Load once, record what was taught

Suppose a manual contains `$CUSTOM_VAR`. The manager substitutes the current
registered value when loading that manual, then keeps the resulting text. A
later variable update does not rewrite what the Agent was already taught.
The primary receives the same treatment at creation.

History stores these rendered snapshots. Replay therefore does not depend on
whether a Markdown file was subsequently edited, moved, or deleted. The files
are the catalog; History records this Agent's actual activations.

### Pending does not mean gone

Immediate revocation would leave a conversation describing tools that suddenly
cannot run. This chapter does not solve compaction. `unload_skill` therefore
marks a non-primary skill pending removal and says so honestly. The manual and
its tools remain active. Test this with a tool granted by the loaded skill, not
one that was already granted by the primary.

### Installed, discoverable and granted

These are three different states. Installing a built-in handler does not grant
its authority; listing a skill on the primary skill's loadable shelf does not
load it. Work-product offering, like host-screen access, requires an explicit
skill grant even in the legacy unskilled registry. Declaration filtering and
dispatch enforcement must agree. The `work-products` skill grants
`offer_work_product`; ordinary file editing does not silently gain that power.

Unloading the skill prevents new offers. An already created offer retains its
approved Agent-lifetime policy rather than being reconstructed from saved skill
text. Restart does not restore live offer authority. Test installed-but-ungranted,
loaded and unloaded states separately, including actual provider declarations.

## 9.2 Ownership and the authoritative facts

Keep the existing hub-and-spoke organization:

- `Common/Skills.cs` declares `Skills`, immutable skill values, parent links,
  fields, and callable partial members.
- `Skills/Parser.cs` implements the documented front-matter subset and value
  construction. `Skills/Skills.cs` implements catalog resolution, variable
  rendering, activation, provenance, and pending removal. `Skills/Discovery.cs`
  refreshes eligible catalog templates without rewriting active manuals.
- `Agent/Skills.cs` implements complete two-way attachment and removal. The
  manager reaches History and the handler catalog through its actual Agent
  parent, not copied service references.
- History owns activation and pending-removal events. Engine projects their
  immutable snapshots into provider requests. Jobs performs admission through
  the Agent before starting effects.
- CLI and GUI composition roots choose the skill directory, primary name, and
  environment-derived variables. The core library never reads the environment.

The relevant public vocabulary includes:

```csharp
// Value-like configuration: it does not own an Agent or need holder back-links.
public sealed record SkillSpec(
    string Directory,
    string Primary,
    IReadOnlyDictionary<string, string>? Variables = null);

// Value-like provenance: the earliest activation granting a tool.
public readonly record struct ToolSource(string Skill, long Sequence);
```

`SkillPart` is also value-like. It contains a skill's name, rendered body,
granted tool names, and whether it is primary. Its immutable arrays are not
another mutable capability database. There is **no parallel active-tool set**:
active manuals and grants are derived from the skill parts in History's Context.
Pending markers remain events; they do not remove those parts.

The manager retains only its catalog definitions, registered variables, and
lifecycle state. The Agent's ordinary `Tools()` collection remains the handler
catalog. In a skill-configured Agent, registration alone is not permission to
run. In a library Agent without skills, the earlier explicit tool-installation
behavior remains available.

### Complete relationship operations

`new Skills(agent, specification)` validates its catalog, attaches through
`agent.AddSkills`, installs the two control definitions, and activates the
primary closure. A failed activation removes the added controls and detaches
the manager. No half-created manager is returned.

`RemoveSkills` validates membership before changing either end and clears both
links before returning. `Skills.Destroy` is idempotent and removes that link;
it does not destroy its parent. Agent destruction first drains jobs while
History is available, then destroys its manager, tools, Engine, and History
through the existing protected cleanup path. A retained loader called without
a manager returns an explicit refusal, not a null-reference fault.

## 9.3 The skill file format

A host supplies one explicit directory. The manager reads `SKILL.md` files
recursively in sorted path order and rejects duplicate names. There is no
implicit home-directory fallback or precedence between competing roots.

```markdown
---
name: ensemble
description: The default careful coding assistant.
type: primary
tools: read_file list_directory search_files
loadable-skills: code-tools
---
Explain what you will do and why before using tools.
Inspect actual files and report failures honestly.

Enabled tools:
$TOOLS

Additional manuals:
$SKILLS
```

The parser trims front-matter lines, but deliberately does not implement general
YAML nesting. The supported fields are:

| Field | Meaning |
| --- | --- |
| `name` | Required unique identifier: letters, digits, `_`, or `-`. |
| `description` | Optional plain single-line text for discovery. |
| `type` | Required `primary`, `loadable`, or `dependency`. |
| `tools` | Tool names granted by this manual. |
| `depends` | Manuals activated before this one. |
| `loadable-skills` | Loadable manuals this manual offers explicitly. |

The three name-list fields accept either whitespace-separated names or a
YAML-style dash list:

```yaml
tools:
  - write_file
  - edit_file
  - run_command
  - wait_for_job
```

A coding skill that starts commands must also grant observation of their running
Jobs. `run_command` does not implicitly grant `wait_for_job`. Teach the Agent to
retain the returned handle and collect its result instead of rerunning a command
or treating an observation delay as failure. Test the actual enabled tool set;
a sentence asking the Agent to wait cannot supply missing authority.

A small coding primary may also serve delegated assignments. Declare `submit`
and `send_message_to_parent` explicitly for that use, as `local-coding` does.
Teach it to finish owned command Jobs before submitting the required result,
and to ask its parent when a consequential decision is missing. A direct human
conversation ends with an ordinary reply; delegated completion requires submission.
These reporting grants do not add filesystem access or permission to spawn workers.

This is a small documented subset, not a general YAML implementation. Unknown
fields, duplicate fields, malformed identifiers, and missing boundaries are
errors. Quoted scalars, flow arrays, and multiline YAML values are not part of
the contract. The first closing `---` ends front matter; later separators remain
literal body text. Empty lines and comment lines in front matter are ignored.

Catalog syntax is checked at construction. An unreadable or malformed individual
manual is logged with its path and cause and omitted from discovery; a draft skill
must not disable unrelated conversation. The parser itself remains strict.
Activation validates the chosen
closure: missing dependencies, cycles, wrong primary placement, invalid offered
names/types, or unknown handlers refuse the operation. Only `loadable`-typed
manuals can be requested independently; a dependency loads through its owner.

### Discovery is not activation

An unrestricted Agent refreshes the host-selected skill directory before a new
model request and before loading. Parse a complete candidate catalog, logging and
skipping malformed files. Duplicate names still refuse the candidate rather than
choosing authority by filesystem order. Preserve the template relationships of
nonpending active manuals. Recorded instruction text remains immutable even for
pending unloads, but a pending manual no longer pins its package definition:
explicit reactivation resolves the currently discovered package. An edited or
deleted file cannot silently rewrite an activation; it can change or refuse a
subsequent load.

A sandboxed Agent instead keeps its construction-time catalog. Its primary roots
an authorization graph: follow both `depends` and `loadable-skills` transitively.
Intermediate manuals need not already be active. An unrelated file in the same
directory does not authorize itself. In either mode, the host's launch policy
still filters eligible loads; discovery neither grants tools nor starts servers.
Chapter 18 supplies the operating-system confinement boundary.

The primary's rendered `$SKILLS` list is a historical snapshot, not a second
catalog to maintain by hand. Supply a current discovery instruction with each
new request, explicitly superseding retained lists without rewriting the manuals.
Historical request rendering must not rescan today's filesystem. When Chapter 11
adds asynchronous MCP activation, revalidate its prepared definition closure
before commit so a catalog change cannot publish a mismatched connection.

Both `load_skill` and `unload_skill` are always enabled controls for a configured
primary, even if it offers no additional manuals. They are not ordinary jobs.

## 9.4 Variables and transactional activation

Built-in substitutions are:

| Variable | Snapshot value |
| --- | --- |
| `$TOOLS` | Sorted enabled tool names after the proposed activation. |
| `$SKILLS` | Currently offered, not-yet-active skill names and descriptions. |
| `$AGENT_NAME` | The actual owning Agent's name or fallback identity. |
| `$AGENT_DATA_DIRECTORY` | The owning Agent's resolved data directory, or `UNAVAILABLE` without storage. |
| `$CUSTOM_VAR`, or another registered uppercase name | Host-supplied value at activation. |

Unknown variables remain visible. Substitution makes one pass: text supplied as
a variable value is not recursively interpreted. Variable names must match
`[A-Z][A-Z0-9_]*`; hosts cannot replace the built-ins `TOOLS`, `SKILLS`,
`AGENT_NAME` and `AGENT_DATA_DIRECTORY`. The directory is resolved through the
actual Agent owner, never an inherited variable or current working directory.
It grants no file authority and does not create a queue or enable reminders.

`RegisterVariable` updates the manager's explicit variable map under its lock.
It does not mutate existing skill bodies. This is configuration for the next
activation, not a new conversation event.

A successful load performs these steps on the Agent's actor:

1. Refresh the catalog where permitted and require an eligible loadable name
   under the discovery and launch rules above. Loading an already active
   nonprimary skill first performs its normal unload and joins owned-server
   teardown, then loads it again. This is a restart, not an idempotent no-op.
   Active primary skills remain protected from unload and restart. A pending
   name loads normally: resolve it and any pending dependencies again, render a
   fresh snapshot, and publish only after validation succeeds. If restart fails
   after revocation, leave the skill unloaded; do not revive stale authority.
2. Resolve dependencies first, checking the entire closure before publication.
3. Calculate the prospective active names, grants, and discoverable manuals.
4. Render all new bodies against that prospective snapshot.
5. Append **one** `SkillLoaded` event containing all new `SkillPart` values.
6. Return a concise successful tool result naming the loaded manuals.

When projecting `SkillLoaded`, replace retained same-name skill parts before
adding the fresh parts. Keep unrelated parts and the immutable historical events.
This cancels the pending marker without duplicating manuals; a later compaction
must not remove the reactivated skill. Discovery must offer pending names for
reload rather than hiding every name whose instructions are retained.

History's append is durable before publication. A validation failure grants
nothing. A persistence failure propagates as a real failure through the actor;
it is not converted to a successful load or a harmless validation message.

The initial event contains the primary and its dependencies. Primary grants also
include the two controls. Later events contain only newly activated manuals.
`Source(tool)` walks these entries in activation order and reports the earliest
granting skill and sequence. A tool shared by two manuals has one effective
permission, not two mutable copies.

`unload_skill` refuses the primary, marks another active skill pending once,
and explains that the manual remains until compaction but its grants end
immediately. Exclude pending grants when building later `$TOOLS` expansions.
Record each expansion's UTF-16 start and length in the rendered body (account
for length changes in preceding substitutions). Keep those ranges with the
immutable snapshot across unload and save/restore. Chapter 14 uses them to
remove revoked names from the outgoing list without rerunning substitution.
This chapter adds no replacement primary, file watcher, reload command, or
compaction framework.

## 9.5 Instructions, dialogue, and dispatch

Loading a file is not enough. A successful activation must reach the outgoing
request in the correct instruction location:

| Adapter | Instruction location |
| --- | --- |
| Anthropic | Top-level `system`. |
| OpenAI Chat Completions | The initial `system` message. |
| Gemini | `systemInstruction.parts`. |

The primary body is emitted first, followed by the other rendered bodies.
Each occurs once. Skill entries are excluded from ordinary dialogue projection,
so a loaded body does not also appear as tool-result text. Ordinary human,
assistant, and tool exchanges retain their existing roles and correlation IDs.
Signed or opaque provider content is not rewritten to carry instructions.

The **primary body** stays fixed; the **complete instruction block** grows as
manuals are activated. Do not assert that the entire block remains byte-identical
after loading. The loader's result reports success or failure; it is not the
only carrier of the instructions. Clearing ordinary tool-result text must not
silently remove a manual or revoke a grant.

The actor renders from a captured immutable Context before starting HTTP.
Declarations use that snapshot's grants rather than consulting a second live
enabled set halfway through rendering. Tool dispatch checks the recorded active
grants before reservation or effects. A guessed disabled tool call receives a
paired error with its real call ID and cannot create a job or file.

The skill controls run synchronously at the actor's admission point. They still
consume one-shot observation options, validate arguments, and record call/result
facts, but allocate no independent job. The next model request sees the new
manual and permissions. All other scheduling, hint, interrupt, and reliable reply
behavior remains owned by the existing actor.

### Optional Anthropic deferred declarations

Portable mode sends full declarations for enabled tools. That is the default.
For a selected Anthropic model known to support tool search, a host may explicitly
set `Configuration(..., deferredTools: true)`. The executable equivalent is
`EN_DEFERRED_TOOLS=1`; other vendors refuse this option. The Boolean is the host's
capability assertion, not a model-name guess or proof of provider support.

In this mode:

- Initial tools, including the loader, remain eager.
- Tools reachable through the primary's catalog but granted only later are sent
  with `defer_loading: true`. A catalog declaration does not grant dispatch.
- A successful load records newly granted tool names as result metadata.
- Anthropic projects those names into the correctly paired loader result:

```json
{
  "type": "tool_result",
  "tool_use_id": "load-1",
  "content": [
    { "type": "tool_reference", "tool_name": "write_file" }
  ]
}
```

The declarations stay deferred after activation; references reveal their schemas
to the model. Other adapters and ordinary mode retain textual load results.
Result metadata survives event serialization, numbering, replay, and ordinary
result redaction. It is not reconstructed by searching response text.

Anthropic requires the deferred schemas in **every request**. Deferral saves model
context, not outbound wire bytes. The [official tool-search documentation](https://platform.claude.com/docs/en/agents-and-tools/tool-use/tool-search-tool)
describes this client-side custom-search path and its reference format. The local
tests verify our projection against that contract, not a real provider exchange.
With no live manager/catalog during offline rendering, use the portable enabled
declarations; do not invent a deferred catalog from missing files.

## 9.6 Constructing and running the C# applications

A library host supplies values directly:

```csharp
var specification = new SkillSpec(
    "/absolute/path/to/owned/skills",
    "ensemble",
    new Dictionary<string, string> { ["CUSTOM_VAR"] = "example" });

var configuration = new Configuration(
    Vendor.Anthropic,
    "selected-model",
    "https://api.anthropic.com",
    apiKey);

var agent = new Agent(app, configuration, skillSpec: specification);
```

The constructor installs the ordinary handler catalog before activating skills.
A host with custom handlers can instead construct an Agent, register its tools,
and then construct `Skills` before accepting input. If logging is required,
open the log **before** constructing the manager: its initial activation is a
real event and must be recorded too. The CLI and GUI use that order.

For example, from a chapter endpoint:

```sh
dotnet build Cli/Ch04.csproj
dotnet build Examples/Gui/Gui.csproj
dotnet run --project Examples/Skills/Skills.csproj -- /new/owned/exercise-directory
```

The separate `Examples/Skills` assembly exercises public construction, disabled
writes, load-time variables, provenance, pending removal, and a real write. It
uses no reflection, internal API grant, or model provider. It leaves its output
file for inspection and explicitly destroys the Agent graph.

The applications copy the shipped manuals from `Skills/*/SKILL.md` beside their
executables. They default to that output `skills` directory and primary
`ensemble`. The primary permits read/inspect tools and offers `code-tools` for
editing and job control. `full` is an explicit full-capability primary for trusted
local exercises, not a reason to grant all tools by default.

Both composition roots accept:

| Setting | Environment | Explicit flag |
| --- | --- | --- |
| Skill root | `EN_SKILLS_DIR` | `--skills-dir PATH` |
| Primary name | `EN_PRIMARY_SKILL` | `--primary-skill NAME` |
| Example variable | `EN_CUSTOM_VAR` | None; register other variables in a library host. |
| Deferred Anthropic mode | `EN_DEFERRED_TOOLS=1` | None. |

Flags override environment values. Existing `LLM_*` connection settings and
streaming options remain unchanged. Credentials never belong in a skill file,
variable value intended for model instructions, or committed request capture.

## 9.7 Exercises and evidence

Use an owned scratch directory and a working local provider fake first. Give a
small primary `read_file` and an offered writer skill `write_file`, with a
`list_directory` dependency. Set `$CUSTOM_VAR` to a harmless marker. Then:

1. Request a write before loading. Check both the paired error and absence of
   the file; merely hiding a declaration is not enforcement.
2. Load the writer. Inspect the next actual request for the primary's unchanged
   body, the newly rendered manuals in instruction context, and enabled tools.
3. Write a file, mark the writer pending, then write a **second** file with the
   dynamically granted writer. Verify bytes, not just the final answer.
4. Read the result and let the CLI reach normal EOF. Inspect its exit and usage.
5. Render the log offline with the original skill directory unavailable. Loaded
   instruction snapshots and control declarations must survive without HTTP.
6. Repeat through the GUI. Expand the real tool-result cards, check the pending
   explanation, reload the page, and verify stable replay without duplicates.

Add a valid skill after unrestricted Agent construction: its description must
appear in the next actual provider request, and ordinary dispatch must load it.
Test startup and actual provider requests with a malformed unrelated manual:
diagnostics identify it, discovery excludes it, and valid skills still work.
Test duplicate catalog refusal followed by recovery, unchanged
active manuals after source edits, and sandbox graph authorization through an
inactive intermediate manual. An unrelated sandbox skill must refuse. These
current discovery checks extend the preserved endpoint; its historical grader
score below does not certify them.

Also test cycles, missing dependencies, unknown handlers, malformed metadata,
idempotent loading, primary unload refusal, variable snapshot timing, two-Agent
isolation, and both directions of manager removal. A held-turn or fake-provider
test must use the real Agent and its actor, not invoke private handlers and call
that an integration test.

The Chapter 9 executable-only grader reuses the existing eight skill checks for
**85 points**. It excludes the inherited Chapter 8/Go topology campaign; it is
not a full Go grade. Component tests, the separate C# consumer, and actual
CLI/browser exercises cover different boundaries and must be reported separately.

Real-provider runs require their own authorization and evidence. Historical Go
sessions and demonstrations do not verify this C# implementation, deferred-tool
support on an account, audible speech, or human accessibility. Keep blocked
integration work explicitly incomplete rather than borrowing an earlier pass.

The next chapter gives recorded conversations a life beyond a single process.
This chapter provides the prerequisite: the actual manuals and grants are facts
in History, not an accidental consequence of whichever files happen to exist
when replay begins.
