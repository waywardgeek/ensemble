# Chapter 30: Crossing Over to Ensemble

“I gave Astra a book. Astra gave me an AI coding agent.”

That is how I described the earlier crossover. The book included graders. Astra
built Ensemble while working in Codex, and then I began working with Astra inside
the agent we had built. The next edition was built inside Ensemble. The loop
closed, but closing it once did not make every later replacement ready to use.

When I opened the C# edition, I saw settings above a conversation, arranged in one
long column. There was no useful agent tree in the interface I was looking at.
The controls and the tests existed; the application did not yet feel like the
place where I could do my work. I asked for a real GUI.

That is not cosmetic work to do after the engineering. It is engineering. I can
hardly see, and I listen quickly. If I cannot find the selected agent, hear the
right answer, follow the explanation beside the tool results, or interrupt work
without guessing which control will move next, the application is not ready to
replace the one I use now.

This is the final implementation chapter. Its result is a replacement candidate
and a safe way for the human to evaluate it. The crossover is complete when the
human accepts that candidate for ordinary work, not when the student declares it
finished, and not when an author adds up earlier test counts.

## TL;DR: finish the replacement, not another demonstration

Start from the completed C# application in `agent`. Do not
rebuild it from nothing or transplant the old Go GUI. Implement the missing
crossover work, using the ownership and behavior established in the preceding
chapters:

1. Make the GUI a coherent, accessible three-pane application using the approved
   Bootstrap control system and graphite/blue design direction below, with a
   stable status bar, agent tree, settings, chat, and tool artifacts.
2. Provide an ordinary foreground `start` launcher and actionable startup errors.
   Make it possible to run beside the current application without stopping it.
3. Verify the real browser, actor, persistence, and shutdown paths with owned
   local resources. A screenshot alone does not verify a control; a socket test
   alone does not verify a usable interface.
4. Prepare a safe, explicitly armed crossover and rollback procedure. The
   current application and its data remain recoverable throughout the trial.
5. Give the human a runnable candidate, clear instructions, the tests you actually
   performed, and the limitations that still need human or live-provider work.

This is the only crossover chapter in Edition 3. The earlier historical
crossover chapters have been removed and the manuscript renumbered sequentially.
Preserved source endpoints and grader commands retain their original names;
see the numbering map in [the edition guide](README.md). Earlier editions remain
historical records, not files to edit here.

## In plain words: one system, a better place to use it

The GUI is a projection and control surface over the existing application.
Ensemble owns Agents; Agents own their work, History, Engine, and related
services. The browser does not become a scheduler, credential owner, transcript,
model registry, memory database, or usage meter because it needs a nicer display.

Begin by reading the current implementation. The existing GUI has peer creation
and deletion, an agent selection protocol, model changes, settings acknowledgments,
usage, memory and recall controls, Goals, speech, and tool-card rendering. Most of
the work is to arrange and connect those capabilities well. Replace an awkward
presentation, not a correct ownership model.

C# changes still follow the Common/implementation structure. Common declares
persistent state, relationships, and externally callable operations; functional
modules implement them. Real parents provide access to services. Destruction
completes both ends of relationships. Value-like display data need not acquire
invented lifecycle machinery. Explain any necessary vocabulary change before
implementing it; ordinary work within the agreed model needs no per-function
permission.

Teaching code must remain readable. Comment relationships, contracts, and
non-obvious browser lifecycle decisions. Use the approved component library
below; do not build another framework, configuration language, second event bus,
or collection of copied state around it. Keep the existing HTML/JavaScript
integration and C# host rather than adding a React or Vue rewrite merely to use
styled controls.

## Required GUI reading

Before implementing this crossover, read the complete original
[Chapter 8, “Build Your Dream GUI”](../edition-2/book/chapter-08.md), as well as the current
[C# Chapter 8](chapter-08.md). The original chapter explains the design intent
and why using the interface matters; this chapter is not a substitute for it.
Check your candidate against that intent and its still-applicable behavior.

Earlier Go names, grader routes, and superseded implementation details are
historical, not instructions to replace the current C# architecture. Current
contracts and this chapter's safety boundaries govern. If the readings expose a
genuine conflict, explain it rather than silently choosing a convenient version.
Do not edit the earlier edition. Report the relevant checks in your handoff.

## The selected control system and visual direction

The first crossover candidate improved the layout, but I still found it ugly.
“Good enough for now” was not an endorsement of its design or acceptance as my
replacement. We compared two interactive component-library samples. I chose
**Sample B: Bootstrap**, with a graphite background and blue accents, rather than
the navy/teal Web Awesome sample. Do not reopen that choice as an unspecified
framework-selection task or continue polishing the first candidate's homemade
control system.

Use **Bootstrap 5.3.8**, the stable version used in that sample. Its CSS and
JavaScript supply the common control vocabulary: genuine tabs, buttons, forms,
menus where needed, and consistent focus/disabled states. Read the
[official Bootstrap 5.3 documentation](https://getbootstrap.com/docs/5.3/getting-started/introduction/)
and [distribution instructions](https://getbootstrap.com/docs/5.3/getting-started/download/).
Pin the dependency and retain its MIT license and provenance. Bundle the required
assets locally with the optional GUI; do not depend on a runtime CDN, remote
fonts, or an unrequested package installation. A Node build system is not needed
just to use the published browser assets. Use one control system, not Bootstrap
alongside a second component library.

The temporary localhost sample is not a required service or an answer key. These
are its durable design requirements:

- **Graphite surfaces, light text, blue accents.** The selected sample used dark
  page `#15191f`, pane surface `#1f252e`, raised surface `#29323f`, main text
  `#f1f4f9`, secondary text `#bbc6d5`, border `#455365`, accent `#a8c8ff`, and
  selected background `#263e64`. Use these as the initial application palette;
  verify actual foreground/background combinations rather than assuming the
  library guarantees contrast. The light counterpart used `#f5f6f9`, white,
  `#e9edf5`, text `#17253b`, secondary text `#4a5c75`, and accent `#2359a6`.
- **A quiet shell and a clear hierarchy.** Compact status controls, aligned pane
  headings, consistent spacing, and breathing room around messages. Give the
  conversation the main reading space. Avoid enclosing every label or sentence
  in another bordered box. Reserve tool cards for distinct activities/artifacts.
- **Tabs that select a shared panel.** Settings categories form a connected tab strip,
  not pill-shaped action buttons. The active tab joins or clearly identifies its
  panel; inactive tabs recede. Keyboard focus is distinct from selected state.
  Use the library's tab behavior without adding competing click/key handlers.
- **Consistent controls, not the sample's fake application.** Keep the button,
  form, spacing and theme treatment, but bind it to the real acknowledged Agent
  operations described below. The sample's conversation, timings, artifacts,
  creation/deletion, pause and speech behavior were illustrative. They are not
  production data, a scheduler, persistence, or accepted test results.

Bootstrap does **not** supply Ensemble's agent relationships, tree semantics,
pane splitters, transcript or tool renderer. Keep those responsibilities in the
existing application/browser layers and style them consistently. A nested list
of sample buttons is not a keyboard-accessible real agent tree. Use the existing
ownership and operations, implementing missing presentation behavior without
rebuilding the core. Do not add another tree or layout framework without a
concrete need and architectural discussion.

Integrate Bootstrap's light/dark presentation with the browser-owned theme
preference described in Chapter 8. Local storage is the sole theme authority,
not a second copy of shared settings. Seed it once from the legacy server theme
when there is no saved local choice; later server frames cannot override it.
Font size and hold-to-talk shortcut also belong to origin-local browser-profile
storage, with cross-tab synchronization and page-session fallback. Seed font
size once from its legacy value; start the shortcut Off. Separate profiles on
one machine remain independent. Agent policies and host accounts still require acknowledgement. Preserve explicit choices. Library event handling must not duplicate sends, resets or peer
operations; attaching it again after replay/reconnection must not accumulate
handlers. Preserve target identity while updating the presentation.

Verify locally bundled CSS/JavaScript in the ordinary embedded build **and** a
mounted GUI base path. Check for failed asset requests and unintended external
requests, real tab/keyboard behavior, both themes and enlarged text. A library
makes controls consistent; it does not certify contrast, beauty, accessibility,
or correct application wiring. Carry these checks into the integrated exercise,
not only a standalone component demo.

## The interface I require

### A stable status bar

Put a status bar across the top. Give its contents reserved space so changing
status and numbers do not push the controls around. Keep proportional artwork on
the left and one compact row to its right. Put each speaker’s name above their
message bubble, with compact spacing for both human and Agent text. Distinguish
Agent messages with a blue fill and stronger leading border, not red-dependent
color differences alone. Preserve text and link contrast in both themes; keep
the speaker names as an explicit identity cue.
Do not repeat the Agent name under the artwork or in a conversation-title row.
Show connection/activity,
then the model selector, centered in the full header rather than merely its
remaining left-hand space. Center usage in the remaining space before the action
controls, without claiming unknown amounts are zero. Group Cost, Input, Cache,
and Hit closely: each numeric output gets a fixed-width, left-aligned slot beside
its label. Tabular digits help changing numbers remain still. Long values may
truncate with the full value available accessibly; they must not shove the
controls off screen. Do not repeat the selected model or funding in another row.

Reserve the geometry, not just the labels. Wrapping flex rows and tabular digits
alone do not stop a longer state or usage value from changing neighboring widths
or row heights. Bound identity and numeric slots; give model and action controls
stable tracks. At enlarged text or narrow widths, use an explicit responsive
arrangement with reachable overflow rather than shrinking text. Speech and Agent
state changes must not make adjacent controls jump either.

The status bar contains:

- A model dropdown, sized to its current name within responsive limits,
  showing one entry per vendor/model. Use Chapter28's between-turn selection of
  the complete configured route, not a wire-name substitution on the old endpoint.
  Choosing a model resolves the saved funding default and sends the change
  immediately; there is no separate Apply button. The server acknowledgment, not
  the click, establishes the displayed selection. A refused change restores that
  selection. Keep all groups on one vertically centered row without shrinking
  fonts. Missing or ambiguous funding points to Settings, never a silent fallback.
  A persistent Agent saves its explicit offering independently of the global
  default. A recommended name is not proof of account entitlement.
- A speaker-icon Speech control with an accessible name and native checked
  semantics. Speech remains opt-in and browser-local, defaulting off rather than
  inheriting a server enable flag. Header and settings use the same local preference. Per-message Speak and Stop
  speech also use named speaker icons. Retain keyboard access and visible focus.
- A separate Interrupt control with a useful label, keyboard focus and adequate
  click target. Place Stop speech beside the microphone in the composer, not in
  this header. Group those voice controls so wrapping cannot separate them.
  Stop speech is identical to Escape: clear current/queued TTS but preserve the
  draft, then explicitly resume the selected Agent from any device. Use a non-submit button. Do not build Pause/Resume
  buttons or confuse stopping speech with interrupting Agent work.
- A theme button showing a moon for dark and a sun for light. Its accessible
  name must state the switch action, not leave the meaning of the icon ambiguous.
  Its setting persists in this browser's origin-local storage and agrees with the
  settings selector. Same-origin tabs share it; different devices and browser
  profiles remain independent. Offer System as well as explicit Light and Dark.
  If storage is blocked, retain a usable page-session choice without promising
  persistence. Keep theme controls available offline and do not send theme changes
  to the backend. Both themes need high contrast.

Use the human's approved artwork proportionally for branding and the browser
icon. Do not silently crop or redesign it, or leave a sample's placeholder in the
working application. Bundle the assets locally with appropriate content types.

An unavailable connection is not an idle Agent. Pending selection and settings
changes are not acknowledged state. Disable controls when their target is
uncertain and show why rather than silently applying them to a different Agent.

### Named collaborators

Show each speaker's name above the message, including in accessible Speak labels,
not the generic labels “You” and “Assistant.” Agent names derive from the real
Agent tree; do not invent a second identity or silently rename an Agent's files.
Settings includes a User name and short description in the existing settings file,
with save-before-acknowledgment and a neutral fallback when no name is configured.
The GUI reads those fields directly. At startup its host passes them into the
existing skill variables as `$HUMAN_NAME` and `$HUMAN_DESCRIPTION`; `$AGENT_NAME`
derives from the actual Agent. The primary skill describes the named engineering
collaboration. Preserve one-pass substitution, immutable activated manuals, and
historical messages: changing a display name does not rewrite earlier instructions
or provider protocol roles. Test save/reload, save refusal, literal user text, and
name placement with real browser geometry.

### Three panes below it

On a desktop, all three panes are visible at once.

**Left: Agents.** Keep the sidebar dedicated to the expandable hierarchy and
agent creation/deletion controls. Represent the real
parent relationships: named top-level peers are siblings, not children of the
first displayed Agent. Show the selected row and meaningful status. Support
keyboard traversal, expansion, selection, and visible focus without requiring a
mouse or color perception. Compact styling must not erase the hierarchy: give
children clearly visible indentation and branch guides, and reserve the expander
slot on leaf rows so their names align with branch names at the same level.
Preserve explicit expand/collapse choices across new snapshots. Test real parent,
child, and grandchild geometry as well as keyboard behavior.

The tree is the sole visible conversation selector. Use a **Create Agent** button
that opens a dialog, not a permanently expanded creation form. Put confirmed trash
actions on eligible tree rows, not a second name-entry deletion form. Protect the
mounted Agent and its owning ancestors in both presentation and server enforcement.
Creation and deletion are acknowledged operations, not optimistic edits to a local
list. Reuse registry-aware operations for top-level peers, including refusal when
they have unresolved children. Explicit child deletion cancels and joins its owned
subtree before logical destruction; it does not edit the top-level registry or
delete saved files. Test confirmation cancellation, server-side protection, view
recovery after deletion, and actual retention of saved submission files.

The Flint harness exposed a separate gap in native child creation: the GUI could
select a confined peer, but `spawn_sub_agent` could not select an exact offering,
primary skill or child-specific sandbox. Extend the existing parent-owned path,
not a separate harness service. Keep a confined trial in its assigned child home,
resolve registered offerings without copying credentials, and persist the effective
policy before admitting work. Explicit primary selection starts from that primary's
dependencies rather than the creator's unrelated startup selections. Chapters 19
and 20 specify construction and restoration; Chapter 9 grants observation alongside
command execution so a coding Agent can collect its running Jobs.

The first full regression exposed an exact workflow-schema mismatch: adding
optional spawn fields made the packaged workflow refuse before it launched a
child. Its native test reported a provider timeout because it awaited a request
instead of the workflow's early error. Update the active package's declared
contract without relaxing structural comparison, and race that test's incoming
request against workflow completion to report the actual failure. Preserve frozen
external grader contracts as historical targets. Fake-provider and local policy
tests establish these boundaries; they do not establish Flint's coding ability.

The first live confined Flint smoke ran Go, Python and C# successfully, but exceeded
its correction budget while fixing working-directory and SDK executable-path
errors. Compiler availability was established, not a clean autonomous task pass.
Its submission abbreviated the errors; retain tool output as evidence rather
than replacing it with the final success story.

Reopening that child after public shutdown exposed a more serious harness gap.
Shutdown retired `child.json`, so reuse inherited the creator's model and
unrestricted sandbox. The parent cancelled the unintended child. Earlier tests
used direct destruction, which kept the registration, and omitted a route
assertion on reuse. Even registered reuse selected the model before reading its
saved policy. Resolve the registered route before model selection. Preserve the
launch policy on public deletion, marking the same record retired instead of
removing it. Automatic restore skips retired records; explicit reuse retains the
policy and starts a new assignment without accepting the old completion.

An initial repair refused every nonempty home without registration. Full regression
tests rejected that shortcut: workflows legitimately prepare role memories before
creation, and cancelled startup leaves retryable files. Restart eligibility and
launch authority are separate facts; preserve both explicitly rather than infer
them from directory contents. Add route-identity and public-shutdown reuse tests.

A follow-up smoke supplied a project-local environment script with explicit Go
and .NET executable paths, offline settings and workspace-local caches. All three
programs ran; C# needed one namespace qualification. Supply the absolute project
path in the assignment as well: this trial first probed `/`, which the sandbox
refused, then discovered its home with a shell command outside the prescribed
setup sequence. The child later called that compliant; the recorded calls did
not. A provider error prevented the original submission, and a separate closeout
request obtained it. Compiler success, instruction compliance and completed
submission are distinct evidence, even in a tiny smoke test.

The chapter grader introduced a different boundary: its HTTP fake could not run
under command-wide network denial. Native probes rejected numeric-address sandbox
predicates; `localhost` also matched the host's non-loopback interface. Requiring
a remote peer in the inbound rule prevented listening, which has no peer yet.
Instead of broadening every child command, a trusted launcher prepares the
candidate with outbound access only to the unchanged grader's assigned local
port. The wrapper stays outside student write authority and replaces itself,
preserving the grader's process identity and protocol streams.

Python socket checks passed, but the first real C# grade received no requests.
A diagnostic probe traced permission denial to IPv4-mapped IPv6 sockets: the same
native rule allowed IPv4 and rejected the mapped form. For an IPv4 fake URL the
launcher sets `DOTNET_SYSTEM_NET_DISABLEIPV6=1`, without changing student source
or widening the port rule. Record that adaptation. A passing socket probe is not
a passing runtime test, and a passing runtime test is not the chapter's real
grader or live exercise. The host-local port rule is not a private network
namespace or resource quota. With the IPv4 adaptation, the unchanged Chapter 1
grader passed against a preserved reference executable, including both
62-second delay checks. That verifies the harness against the reference, not
a student implementation or the separate live-provider exercise.

Create Agent must make filesystem authority explicit, independently of model and
primary skill. Offer inherited access with its actual scope, or confinement to a
required workspace. Browse server directories through the mounted Agent's Sandbox,
not a browser-local folder picker: a phone's folders are not the server's folders.
Keep an editable absolute path for a new child directory. The primary skill grants
tools; it does not grant arbitrary filesystem paths or compiler installations.

Canonicalize the selected root and reuse sandbox narrowing checks before startup.
Persist that root with the peer launch record and validate it on restore; never
silently restore a confined peer as unrestricted. When the host-assigned Agent home
lies outside the workspace, derive its home as `.ensemble/agents/<name>` inside the
workspace instead. Deletion leaves workspace files intact; deleting a temporary
workspace externally also deletes those Agent records. Existing peers are not
retroactively confined. Test the actual creation request, outside-path refusal,
workspace-local saving, and restored confinement, not just the dialog controls.

Offer read-only command imports separately from the writable workspace. Suggestions
such as the installed Go toolchain at `/usr/local/go` are unchecked choices, not
automatic grants. Mark unavailable suggestions explicitly. Show inherited imports
as selected, allow deselection, and provide a server folder chooser and absolute
path entry for other imports. Do not scan or suggest arbitrary external directories
from a confined creator. Folder selection alone grants nothing.

Pass the selected paths through the existing sandbox policy, not a GUI-specific
permission system. Canonicalize and validate existing targets, reject duplicates
and overlap with the writable root, and allow a confined creator only to retain,
narrow or drop its own imports. Save the effective paths in the peer launch record;
omission inherits for older records, while an explicit empty array means no imports.
Revalidate on restore and refuse missing or unauthorized paths rather than silently
changing the policy. A model switch must preserve these Agent-owned permissions.

Imports permit command reads, not writes or network access, and do not widen built-in
file tools. Executable discovery is another necessary step: append only an approved
directory's existing, physically contained `bin` directory to the minimal command
PATH, after system directories. Never inherit the host's whole PATH or shell startup
files. Compilers still need workspace-local caches and available dependencies;
selecting Go is not permission to download modules. Test real executable lookup and
descendant access, denied external writes and network, exact GUI selections, saved
imports and refusal on restore—not only a generated sandbox-profile string.

Verify compiler access through the actual child command tool before evaluating a
model. The harness compiled and ran a Go program and a standard .NET 10 console
program, and ran Python with workspace file access, inside a confined child.
Only the installed Go and .NET toolchain directories were imported read-only;
system Python used the existing runtime reads. Keep project files and caches in
a project subdirectory: the assigned child home also contains its saved History,
settings and restart record, and is not disposable compiler output.

For an offline smoke check, set these variables in each fresh command shell, with
`DOTNET_ROOT` pointing to the explicitly imported SDK directory:

```sh
export GOTOOLCHAIN=local GOPROXY=off GOSUMDB=off CGO_ENABLED=0
export GOCACHE="$PWD/go-build" GOMODCACHE="$PWD/go-mod"
export DOTNET_CLI_HOME="$PWD/dotnet-home" NUGET_PACKAGES="$PWD/packages"
export DOTNET_SKIP_FIRST_TIME_EXPERIENCE=1 DOTNET_CLI_TELEMETRY_OPTOUT=1
export DOTNET_GENERATE_ASPNET_CERTIFICATE=false
go run hello.go
/usr/bin/python3 script.py
"$DOTNET_ROOT/dotnet" build Hello.csproj --configfile NuGet.Config \
  -p:NuGetAudit=false --disable-build-servers --tl:off
"$DOTNET_ROOT/dotnet" bin/Debug/net10.0/Hello.dll
```

Use a `NuGet.Config` containing
`<configuration><packageSources><clear /></packageSources></configuration>` and
programs without third-party dependencies. This proves the installed toolchains
work under confinement, not that arbitrary packages or workloads are available.
The .NET first-use workload-verification advice did not prevent the console build;
it was not permission to run a workload update. Collect running commands through
`wait_for_job`. A delegated coding primary must also explicitly grant parent
questions and submission; `local-coding` now teaches both without adding worker
creation or external filesystem authority.

Submission is result publication, not a request to stop or remove a child. Keep
submitted children selectable and show their submitted status alongside activity.
A status-tool query and a GUI snapshot must not hide them merely because their
work is complete. Keep explicit lifecycle operations separate from observation.

A selection changes the view; it does not transfer that tab's browser relay or
MCP authority. Remove redundant selection/relay explanations from the normal
sidebar, but keep a compact separate-relay action discoverable for Agents that
require it. A pending creation must leave the tree usable for that startup step.

**Settings: one header gear and a modal dialog.** Use a labeled gear at the right
of the header, not a second sidebar tab competing with the Agent tree. The dialog
has genuine tabs for **AI**, **Accounts & Sign-in**, **Speech & Display**, **Goals**,
**Memory**, and **Recall**. AI contains model/context/tool policy; account/funding
operations retain their safety explanations and existing authority. Speech &
Display includes browser-profile-local theme, font, voice, speed, speech pausing,
and hold-to-talk shortcut, plus a separately labeled shared user profile. Do not
invent a configurable typing-pause preference. Memory and Recall edit the selected Agent's existing policies; they
are not new persistent authorities or a new recall-corpus viewer.

Move the existing controls; do not clone forms or invent parallel settings state.
Preserve control IDs, values, labels, handlers, acknowledgments, refusal behavior,
and drafts. Remove redundant Accounts/Goals/Memory/Recall expanders now that each
has a dedicated category. Closing and reopening the dialog retains its selected
category and unsaved entries; neither closing nor changing categories silently
saves them. Escape and the close button return focus to the gear. Use native modal
focus containment and the library's arrow/Home/End tab behavior, not a competing
keyboard implementation. Hidden panels leave the focus order.

Keep the heading, close action and tab row visible while content scrolls
independently. On phones, make the tab row horizontally scrollable rather than
wrapping six categories into most of the viewport height. Test all categories in
both themes at ordinary and enlarged text sizes, including a 320-by-568 viewport.
The extra gear must not create another header-controls row. Verify real saving and
fresh-page reload against the server for profile, appearance, AI, Memory and Recall,
and truthful disabled Goals/account controls when the corresponding authority is
unavailable. Test draft retention, modal focus, and speech completion while this
dialog is open. Source/geometry checks are not human usability acceptance.

Appearance settings belong to their existing store. Memory/recall settings
belong to the selected Agent. Preserve durable-save-before-acknowledgment,
sibling-policy preservation, draft protection, and rejection of stale selection
frames. Settings → AI owns the application-wide default funding for each vendor.
Changing a default does not retarget existing Agents; a subsequent explicit model
selection applies it. Funding dropdowns save on change, showing pending, confirmed
or unconfirmed status without an extra Save button. Never confuse a lost response
with proof that the write failed. Codex renewal remains Codex's responsibility;
public OAuth operations must not turn into Codex operations.

The requested direction is automatic saving throughout Settings. Funding already
implements it; model-limit, memory and recall forms still require explicit saves.
Treat those remaining conversions as unfinished work, not completed acceptance.
Save valid committed edits, not incomplete numeric input. Preserve the target
Agent across delayed acknowledgments and retain recoverable drafts on refusal.
Closing a dialog must not become an implicit, unacknowledged save operation.

**Middle: Chat.** Give the conversation the main reading space, with a composer
anchored at the bottom. The composer has exactly two visible widgets: a one-line
input and the supplied paper-airplane Send icon beside it. Longer or multiline
input scrolls within that one-line area rather than taking height from the
conversation. Name the selected Agent in the placeholder, such as “Ask Cadence
anything…”, and keep an accessible input name. Do not add a visible label, help
footer, or separate Hint button. Preserve the supplied artwork and its proportions.

The browser sends ordinary messages, including while the Agent is working. The
Agent classifies input against its active turn when the event queue receives it;
stale browser state must not select a different “hint” mode. Preserve Enter to
send and Shift-Enter to enter a newline, without a special forced-hint shortcut.
Keep ordinary explanations visible while tools run. Preserve selection/replay,
streaming and final replacement, near-bottom-only autoscroll, and scroll position
when the human is reading older material. A new answer must not silently replace
an earlier one.

Density is part of usability, not an excuse to shrink fonts. Reduce unnecessary
widget padding/gaps and paragraph margins while preserving the selected font and
line spacing, clear grouping, focus indicators and usable click targets. A short
message should not require a separate full-height action row above its text.
Measure identical content before and after at the same fonts and viewport; retain
text and semantic markup rather than hiding content to manufacture a smaller box.
Let prose use the available pane width. Pane splitters should allow Actions or
conversation to take most of the workspace, with small reachable minimum panes,
not arbitrary 18–35% side-pane caps. Check mouse/keyboard movement in both
directions and re-clamping after window/font changes.
Private reasoning and opaque replay payloads are not chat text.

**Right: Tools and artifacts.** Show tool calls, results, running work, failures,
and available artifacts in coherent expandable cards. A pending call must not
look like a successful result. Preserve exact call/job identity and existing
controls; use the existing renderer and artifact capabilities rather than
inventing an unrelated file browser. Long output should be inspectable without
forcing the conversation to scroll sideways. Render untrusted text safely, not
as executable provider-supplied HTML.

Exercise automatic tool-result redaction on the selected provider route, not
only unredacted sample results. A retained `RedactedPart` is a readable omission
notice, not media. Project it through the common text formatter without exposing
its private locator or mutating History; keep genuine unsupported media refusal.
A valid saved redaction must not make every subsequent request fail locally.

Inline truncation is not permission to make the retained result unreachable.
Provide a usable way to inspect or download the complete output when a current
owned Job has it. Resolve an Agent and its Job through the existing ownership
operations, including canonical qualified addresses for nested Agents. A named
top-level lookup is not a substitute for GUI tree/address resolution. Never
accept a browser-supplied filesystem path. Open the owned output
with the existing `Sandbox.OpenRegularRead` operation: an ordinary unconfined
`OpenFile` can wait for a pipe peer if a file has been substituted, whereas the
regular-file reader refuses nonseekable input without that wait. Dispose the
returned stream and preserve the same confinement authority.

Nonblocking regular-file access is not a blanket symlink ban. An empty Sandbox
root deliberately retains full access; a rooted Agent enforces its existing
confinement and permits admissible inward links. Do not invent a second Sandbox
or a GUI metadata/ancestor-checking scheme: checking then opening does not prevent
concurrent substitution. Test that a rooted output redirected outside its root
refuses without returning escaped bytes, separately from nonseekable-file refusal.
Preserve the existing unconfined policy and report its limits. Job ownership and
completion do not authenticate original file bytes against hostile local writers;
stronger immutable-artifact provenance would require a separately agreed design.

Preserve the GUI's origin/header guards, mounted base path, request cancellation, and private-response
headers. A convenient ordinary download link is not a reason to replace the
required custom-header guard with optional browser fetch metadata. Mount shutdown
must cancel and join the active response, not just stop future admission. Reuse
the available core operations; if a genuine gap requires a new public operation,
explain the need and obtain the shared-vocabulary agreement before adding it.
Reading a download must not consume the Job observer's output cursor.
Refuse running, missing, wrong-owner, or historical-only handles explicitly rather
than returning partial output as complete. Bound browser memory use and explain
any size refusal; an unbounded `fetch().blob()` is not streaming to disk. Test
exact bytes, ownership refusals, and a later ordinary Job observation.

Make pane widths adjustable with pointer and keyboard controls. Panes should
scroll independently, with useful minimum widths and without hiding the chat
composer. At narrow widths, provide an explicit way to reach each pane rather
than squeezing three unreadable columns or dropping functions. This is not a
request for a separate mobile application.

### Deliberate appearance, not a color swatch on the old page

I prefer fairly dark backgrounds and light text. Choose restrained, attractive
accent colors, consistent spacing, readable typography, clear section headings,
and controls that look related. Slightly different dark surfaces can distinguish
panes; low-contrast gray labels cannot. Tabs must look and behave like tabs.
Selection, focus, warning, and error states must not rely on color alone.

A component library does not decide the visual hierarchy. When the human selects
a reference, study the actual page: its connected tabs, navigation rows, prose,
spacing, and card boundaries, not merely which library it imports. Ordinary
status information is not an action; navigation should not resemble a row of
primary buttons. Keep the reference's visual discipline while replacing its
illustrative interactions with the real application's ownership and behavior.
Use clear conversation labels without inventing identities, times, or activity.
Compact action icons need accessible names and generous targets. A restrained
appearance must not mean faint text or indistinct input boundaries.

Check both themes, enlarged text, keyboard use, and long content in an actual
browser. Combine the conditions: test the largest supported text size in narrow
windows as well as on a desktop, not large text only on a wide screen and narrow
screens only at the default size. Include long status values and an expanded or
resized composer. Verify that the prompt, Send, model, theme, and speech/interrupt
controls remain reachable, with a useful conversation reading area and no
page-wide horizontal overflow. Hiding overflowing controls or silently shrinking
the chosen text size is not a correction. Bounded status summaries, shorter
navigation labels, and accessible secondary help can preserve space without
dropping operations. Keep screenshots, but also assert geometry and keyboard
reachability; a successful settings save does not establish a usable layout.
A bounded composer with its own scrollbar can still leave Send outside the
visible area after textarea resizing. Reserve space for its label and action row,
let both the form and textarea yield space, and test short phone-height windows
as well as tall ones. Include nonempty notices and settings acknowledgments:
those rows also consume space. A flexing textarea inside a fixed outer form can
still overflow after other rows grow. Do not call an off-screen button anchored
merely because its outer form is.
Check computed contrast as well as the layout. Capturing a screenshot is not
viewing its pixels: say whether the acting model actually received and inspected
the image, or only examined DOM/style/geometry. If visual input is unavailable,
retain the screenshot for the human and report that limitation; do not claim a
visual review or invent a hidden vision capability. Do not invent a numerical
beauty grade. The human decides whether the application is pleasant and usable;
the student must still bring a considered design.

## Make startup ordinary and failure useful

Provide a simple executable `start` script in the working solution, documented
for this C# edition. It runs the GUI in the foreground, forwards supported launch
options, exposes errors, and stops cleanly with Ctrl+C. Explain its build
prerequisite and how it locates the SDK, assets, skills, workspace, and data.
Do not silently install dependencies, fetch credentials, kill a port owner, or
rebuild an unrelated running installation. Keep machine-specific account paths
out of the repository. Use an explicitly supplied credential path when the human
selects Codex; a path alone must not silently select the payer.

The GUI library normally embeds its assets. Verify the built application's
ordinary launch, not only an explicit `--gui-dir` source override: a CSS edit
cannot change an already built assembly or an already loaded tab. Keep the
existing borrowed-host and base-path behavior intact, with asset and socket URLs
relative to the mounted page. Do not make the optional GUI a core dependency.

Serve page HTML with `Cache-Control: no-store`. Give every local stylesheet,
script and image a content-versioned URL path, including dynamically imported
modules and their nested dependencies. Freeze one asset snapshot per host and
use its content fingerprint in those paths. Versioned responses may be cached
as immutable; never serve new bytes under an old version. Keep unversioned
compatibility routes non-cacheable. An explicit disk override is also snapshotted
at mapping time: restart the host to publish edits.

Test root and mounted pages, content changes producing different URLs, old-version
refusal, cache headers, and actual browser module requests. Browser cache clearing
does not clear a reverse proxy's cache. Previously cached HTML or assets may need
one initial proxy purge, and a proxy rule overriding the origin's cache policy
must be corrected separately. Do not diagnose every startup failure as caching
merely because one earlier incident had that cause.

The current host accepts `--port`, `--workspace`, `--sandbox`, `--data-dir`,
`--agent-name`, `--gui-dir`, and `--skills-dir`. Codex selection uses
`--billing codex --codex-auth-file PATH`; its endpoint is pinned. Inspect the
saved parser rather than assume other flags exist. Provide a parallel-run
example on an unused port, not instructions to evict the working server. A human
may run something like the following after building:

```sh
# Choose a genuinely unused loopback port and a private trial home first.
# This is a human-authorized live launch, not an offline test command.
./start --port "$TRIAL_PORT" --data-dir "$TRIAL_HOME" \
  --billing codex --codex-auth-file "$APPROVED_CODEX_AUTH_FILE"
```

The first manual trial used the default port while the old Ensemble still owned
8088. The GUI printed only `GUI failed: AggregateException`. Starting on 8089
worked. That is evidence consistent with a bind conflict; the type-only message
did not diagnose the underlying exception. Improve startup reporting at the
proper ownership boundary: show an actionable, safely masked cause while the
relationships needed for diagnostic masking still exist. Do not dump nested
exceptions, request headers, tokens, or private paths merely to improve debugging.
Test bind failure, malformed setup, and cleanup faults without hiding the primary
error. Retain defensive type-only reporting where safe redaction is unavailable.

A separate remote trial restored the old server after thirty minutes. It left no
provider request in the V3 API trace. A browser log showed a request to select
`main` while the V3 actor was named `trial`; that observation did not establish
why the remote trial failed. Inspect stale-browser and invalid-selection behavior
without turning this clue into a claimed diagnosis. Give the human clear reload
instructions and show a selection error without leaving controls falsely ready.

### Diagnostics follow the owner

Each Agent owns its diagnostic writers and its own `debug.log`, `api.log`, and
`gui.log` in its data directory. Ensemble owns `ensemble.log` in the application
container for host-wide activity. A child does not borrow its parent's writer,
and selecting another conversation in a browser does not transfer the browser's
fixed MCP relay identity. Route each event through the actual owner, not through
a shared root logger or an untrusted address supplied by a client.

Start fresh diagnostic files on each host restart. Load an Agent's durable state
before replacing that Agent's previous diagnostic files; startup recovery messages
need the host logger while restoration is in progress. Do not truncate `save.json`,
its backup, event journals, memories, or credentials. Opening several diagnostic
files is not a filesystem transaction: a later open can fail after an earlier file
was replaced. Preserve that failure and attempt every opened writer's cleanup.

Startup reset alone does not bound a long-running session. Each owned diagnostic
stream has one file capped at 64 MiB, with no rotated previous file. Before a complete
record would exceed that bound, flush and truncate the already-owned handle,
reset its position, and write an explicit size-reset marker followed by the new
record. Serialize that operation with writes and closing. Do not externally
truncate an open file or reopen an unchecked pathname. Count UTF-8 bytes, including
newlines and the marker, not characters or record count. Replace a record that
cannot fit beside the marker with an explicit oversized-record notice and its
original byte count; never keep a malformed fragment or silently exceed the cap.

API diagnostics omit inline image/audio payloads while retaining their media type,
encoded length, decoded byte count and SHA-256 where available. Project a diagnostic
copy, then apply credential masking. Never alter provider requests, retained media
or canonical History to reduce log size. Malformed structured traces are explicitly
omitted rather than dumped raw. If API diagnostics are disabled, skip projection
work. This policy is separate from saved-History retention. A reset loses earlier
diagnostic context by design; it does not preserve a hidden archive.

Serialize writes within each owner and retain credential masking at write time.
Surface I/O failure and stop writing that file at an uncertain offset; cleanup must
still attempt every owned close. Borrowed writers are not subject to automatic
truncation. Close an Agent's owned writers only after its work has joined; close Ensemble's
writer after its owned cleanup. Borrowed test or embedding writers stay with their
caller. An outgoing GUI record labelled queued proves enqueueing, not delivery or
Agent admission. A later tab selection must not reattribute an older frame.

Verify independent Agents, a child and grandchild, browser selection and falsely
addressed controls, API credential masking, and fresh files after restart with
durable records preserved. Exercise repeated byte-limit resets, multi-byte text,
oversized records, concurrent writers, failed reset/write, no prior-file creation,
and unchanged actual media delivery despite diagnostic omission. Keep source tests distinct from installation and the
human's actual restart. The implementation and its current verification boundary
are recorded in [the diagnostic notes](../docs/edition-3-notes/agent-diagnostics.md).

## A safe trial and an independent way back

Preserve the existing executable, launcher, configuration, history, and actor
homes. Begin with separate trial data; do not copy private stores or let a new
application overwrite the current session. The initial student run is not a
migration of Cadence's memories. A later migration needs an explicit inventory,
format compatibility checks, a copy rather than an in-place experiment, and the
human's approval.

First run the new GUI beside the current application. Only after the human is
ready should a deliberately armed switch occupy the familiar port. The rollback
controller must outlive both GUI processes and their tool Jobs. A shell command
backgrounded under the application is not enough: application shutdown may kill
its process group or owned jobs.

On macOS, the earlier trial used a separate per-user launchd job, with a private
temporary definition, automatic restart disabled, and an explicit start. A probe
showed that bare `launchctl submit` could remain waiting; acceptance by launchctl
was not proof the controller ran. Require an observed armed state before stopping
the original process. Do not install a login-startup service or a global daemon
merely to run this trial.

Prepare a one-shot, approximately thirty-minute rollback with an early-restore
command. It must check the original process identity and port ownership before
acting; never terminate an unexpected owner. Allow graceful old-server shutdown,
and do not force-kill it to make a trial proceed. Restore early if the candidate
exits or cannot be launched at all. A missing or unexecutable candidate may throw
before there is a process to monitor; that exception must still reach the restore
path after the original has stopped. Bound the candidate's shutdown, and restrict any forced termination to
processes the trial actually owns. Start the restored application independently
of the controller that is finishing. Preserve status and private logs, reporting
uncertain or failed restoration honestly. A slow original shutdown must not
cause the controller to disappear and leave an empty port later.

Test those lifecycle rules using real disposable local servers before offering a
live switch. Cover timer expiry, early restore, candidate launch failure and crash,
a candidate ignoring termination, changed-owner refusal, and cancellation before the switch.
An armed timer is not proof of recovery. An observed restored listener is not
proof of remote connectivity or successful inference. Power, network, and OS
failures remain outside a software controller's guarantee.

The earlier private trial controller is experience, not a hidden student
solution or a permanent service to borrow. Deliver and test the small launcher
and recovery support in the working solution. Do not read the human's private
trial directory as an answer key.

## Exercise the behavior that daily use exposes

Use the real C# host and an isolated browser with a fresh profile, plus a small
working provider fake where deterministic replies or failures are needed. The
fake is a boundary peer, not a mock of Agent, History, or the GUI itself. It must
speak the selected transport faithfully. Merely assigning a dummy key does not
make a public endpoint an offline test.

A useful session proceeds through these paths:

1. Launch on an owned spare port. See the three panes, the selected agent, and a
   truthful connection state. Change status/usage text and show that the status
   bar controls do not move around. Compare bounding rectangles before and
   after realistic long agent names, status values, and multi-digit usage/cost
   values at a fixed viewport. Checking only that controls are inside the window
   does not establish reserved space. Label a display-value geometry probe as
   such; it does not verify backend accounting. Inspect dark and light themes, large text,
   keyboard navigation and pane resizing. Keep screenshots for the human.
2. Send a message through the real browser. Observe explanation, streaming,
   a tool call and result, and a final reply in the correct panes. Use enough
   output to test scrolling. Preserve the existing safe Markdown behavior:
   unordered and ordered lists must remain semantic lists, and source-wrapped
   prose must remain one paragraph rather than a stack of separate paragraphs.
   Check tables, nested lists/emphasis, blockquotes, links and fenced code while
   chunks arrive. Follow Chapter 7's pinned browser-parser policy: raw HTML stays
   inert, unsafe links refuse, and Markdown images make no remote requests.
   Test semantic elements and displayed whitespace, not only a screenshot or
   text-content match. Keep original Markdown and speech independent of HTML.
   Verify coalescing and final flush, stable playback focus, selection spanning
   multiple cards, preserved code expansion, narrow table scrolling, and no
   forced jump while reading older content. Inspect actual rendered pixels and
   obtain human streaming acceptance. Disconnect/reconnect must repair the view
   without duplicate cards, lost text or delayed renders from a previous view.
3. Create a peer, see its actual place in the tree, select it, return to the
   original, and delete the eligible peer through the existing operation.
   Demonstrate a refusal without pretending deletion succeeded. A displayed
   child must not grant its parent-tab browser authority.
4. Change a model between turns and exercise the existing busy/refusal path.
   Change shared user-profile and selected-Agent memory/recall settings; observe
   acknowledgement and restart persistence. Verify browser-local theme, font size, speech, and shortcut separately:
   reload, cross-tab synchronization, profile isolation, OS changes, blocked storage,
   and no backend theme writes. Simulate a write failure and show
   that the old accepted state remains. Selection changes must not apply a
   delayed result or a draft to the wrong Agent.
5. Exercise Stop speech, Escape, Interrupt, opt-in speech and theme controls.
   Build Chapter7's single last-command-wins Agent pause state from the start.
   Typing and speech send local activity edges, not repeated pause demands.
   Stop speech and Escape cancel local current/queued TTS, preserve the draft,
   and explicitly resume the selected Agent even if another device caused pause.
   Unchanged typing or speech cannot veto that resume. Both GUI Pause/Resume
   buttons are absent. Test two devices, retained drafts and continued speech.
   Disconnect does not resume; reconnect does not reassert stale activity.
   Validate commands against the tab's selected Agent, never an unselected child.
   Test saved child restoration of the single pause flag. Use actual actor status
   as well as outgoing frames; a changed label alone proves nothing.
   Verify local narration, rate, voice and speech-pausing preferences through
   reload, same-origin tabs, independent profiles, blocked storage, removal and
   offline changes. Server settings must not overwrite them, and controls must
   send no server speech-settings patches. Turning speech off cancels local audio.
   Wait for actual ready phases: a seeded conversation can be `inputpending`,
   while a completed turn can be `idle`. A guessed predicate is a fixture error.
   Keep model changes disabled during admitted work even when later usage/meter
   frames arrive; a status refresh must not accidentally re-enable the control.
   Queued speech counts as busy according to the existing policy; selection cancels
   stale callbacks and replay is silent. Release an outgoing automatic pause before
   sending the selection command; late outgoing narration must not restart speech
   while selection is pending. Test an already-paused incoming Agent and obsolete
   callbacks from the outgoing utterance.
   Native speech can stop without delivering its end/error callback. Exercise
   this with the Create Agent dialog open and around browser-tab changes. Reconcile
   stale active-utterance bookkeeping against native speaking/pending state, with
   a startup grace period, and reuse ordinary completion cleanup. Do not infer
   completion from estimated reading time or time out genuinely speaking/queued
   speech. In the integrated browser, one watcher exists only while an utterance
   is active: every 500 milliseconds, after a two-second startup grace, it checks
   native `speaking` and `pending`. If both are false, it invokes the same
   identity-checked settlement used by end/error callbacks. Focus, pageshow and
   visibility events also check liveness. Settlement and cancellation clear the
   watcher; an old callback cannot settle the next utterance. Completion advances
   queued speech before sending resume, so continuing local typing sends no resume.
   Explicit Stop/Escape still overrides typing. Check queue advancement, typing
   overlap and last-command-wins controls across connections against the
   real server state. A hidden or frozen page may defer browser
   callbacks; socket loss additionally prevents delivery. Those cases do not
   authorize a server-invented resume on disconnect. A fake speech boundary verifies wiring,
   not hearing. Native voice quality, useful speed, and accessibility need the
   human's own browser and ears before acceptance.
6. Stop and restart the owned host with the same saved trial state. Continue the
   conversation and perform a new tool operation. New content must not overwrite
   an old card; identity must survive replay and restoration. Confirm graceful
   shutdown joins work and saves state, including when the browser disconnects.
7. Exercise failure and recovery: occupied port, refused settings, interrupted
   provider work, stale browser selection, and the independent rollback cases.
   Keep demonstrated failures and corrections; do not count a timeout as proof
   that a refusal worked.

These are integrated exercises, not seven new frameworks or a fabricated point
score. Reuse the existing test programs for affected contracts. Run broader
regression when shared behavior changes. Read saved source and complete relevant
spans; build success cannot excuse broken ownership or a barely usable page.

Do not borrow live credentials for the student run. The author and human arrange
any later bounded live check explicitly. Public OAuth and Codex are separate
funding/credential paths with no silent API-key fallback. The prior C# Codex cache
sample had two hits and one miss; it does not promise savings for the candidate.
No new cache campaign is required simply because the GUI changed.

## Lessons that remain obligations

The earlier Go crossover record is history, not a list of patches to transplant.
Several of its lessons belong in the replacement exercise:

- **Explain before effects.** Ordinary visible assistant text explains intent;
  private reasoning, a spinner, and a tool result do not replace it. Name the
  paths and inspected functions, the intended change and its reason. Follow up
  with actual changes, meaningful decisions, failures and verification limits.
  Keep that explanation visible beside Actions. The existing enforcement checks
  arrival order, not teaching quality; do not weaken it for the new UI.
- **Continue the agreed work.** Answer an interruption, incorporate corrections,
  then resume when the next authorized step is clear. A progress summary is not
  completion. Ordinary collaboration should not require idle goal reminders to
  keep moving. Stop for completion, a human stop request or a consequential
  decision; do not manufacture additional acceptance gates to avoid stopping.
- **Checkpoint at a useful boundary.** After a verified milestone and before
  beginning another, consider `micro_handoff` even at modest context usage, such
  as 45%. This is a judgment about the work, not another percentage threshold.
  Carry concrete changes, reasons, evidence limits, pending decisions, live Jobs
  and the next action. Observe the result; handoff neither finishes the task nor
  cancels its Jobs. Chapter 14 supplies the context-management contract.
- **Preserve suspended goals explicitly.** Chapter 25's goal control selects one
  file; it has no native stack or automatic pop. Before an authorized switch,
  record the prior task and its next step in the work queue. Restore it explicitly
  when appropriate. A stack remains a design proposal, not a feature that skill
  wording can create.
- **Observation serves work.** Use explicit GUI/speech observation when needed.
  Do not add automatic snapshot polling before every model request as a layout
  shortcut or turn diagnostic noise into spoken dialogue.
- **A check-in is not a deadline.** A Job observation delay does not end the Job.
  Do not impose a short whole-response HTTP timeout or automatic paid retries to
  make a slow provider look responsive. Controls and shutdown must still work.
- **Roles have different result contracts.** A main conversation ends with a
  normal reply; a delegated worker or compressor may owe a structured result.
  Retain source through failed compression. Pleasant prose is not a committed
  replacement, and a background worker is not permission to publish History.
- **Configuration needs honest authority.** Show current versus next-launch
  state, save before success, and keep credentials out of settings and History.
  Do not import the earlier Go configuration schema over the C# ownership model.
- **Build, install, restart, refresh, observe are different acts.** A new binary
  on disk does not change a running process or an already loaded browser tab.
  Record which act actually happened. Neither building nor a timer grants restart
  authority over the human's working application.

These principles explain why green grades alone did not finish the crossover.
They also keep a redesign from regressing less visible work that already matters.

### Teach the next collaborator through chat

Bill listens to the engineering explanation to learn the code. “Starting the
next slice” names neither the code nor the decision. A useful explanation says,
for example: “`agent/Skills/Skills.cs`, in `UniversalControls()`, already grants
`micro_handoff` alongside skill loading and unloading. I will put milestone
handoff guidance in `agent/skills/ensemble/SKILL.md`; no new control or scheduler
is needed.” After the edit, report what changed and how it was checked. Explain
important rejected alternatives and errors when they affect the next decision.

The visible record should let Bill reproduce the work and a future collaborator
recover the design after opaque thinking is removed. That requires concrete
paths, behavior, ownership and reasons, without dumping private deliberation or
making the human listen to undigested tool output. Concision removes repetition,
not the information needed to understand the change.

The primary `ensemble` skill carries continuation and milestone-handoff guidance.
Its `depends: visible-reasoning task-queue` declaration automatically activates
the shared manuals. The engineering-explanation guidance lives in
`agent/skills/visible-reasoning/SKILL.md`.
Other primary skills can reuse that dependency without copying its prose; the
manual grants no tools. It teaches sharing evidence, assumptions, tradeoffs and
corrections while the human can still steer, preserving justification for the
next handoff without exposing private internal deliberation. `ensemble-coding`
adds repository-specific rules; `goals` explains reminders and the single-goal
limit. These are instruction improvements, not proof of reliable model behavior
or new runtime features. Editing a skill file
does not replace instruction snapshots already held by a running Agent. Verify
subsequent activation or startup separately from saving the source. In daily
use, check whether the collaborator answers a question and resumes, whether its
explanation teaches the changed code, and whether its checkpoint preserves the
next action. Do not turn that review into another open-ended acceptance campaign.

The tool-free `task-queue` dependency captures interruptions such as “add this
to the queue” without changing the active task. Its `queue.md` belongs in the
current Agent's `$AGENT_DATA_DIRECTORY`, not the repository or another Agent's
home. Record the idea, verify the write, briefly confirm it and resume. The
primary skill also states that directory for other Agent-specific work. An Agent
without storage receives `UNAVAILABLE` rather than a guessed path. Queue entries
neither grant execution authority nor enable goal reminders.

## Where to work

Read the actual declarations and callers, not just this source map:

| Concern | Starting points under `agent` |
|---|---|
| Browser layout and behavior | `gui/wwwroot/index.html`, `style.css`, `app.js`, `peers.js`, `auth.js`, `speech.js`, `mcp.js` |
| Optional GUI library and hosting contract | `gui/README.md`, `gui/Ensemble.Gui.csproj`, `gui/Server/` |
| Actual GUI composition and startup errors | `Examples/Gui/Program.cs`, `Examples/Gui/Gui.csproj` |
| Ownership and public operations | `Common/`, with corresponding implementation directories |
| Actor/replay/settings tests | `Tests/Program.cs` and its referenced real-component test groups |
| External GUI consumer | `GuiTests/GuiTests.csproj` |
| Build/run orientation | `README.md` |

Preserved numbered endpoints are read-only historical boundaries. The working
solution is the candidate. Do not edit an earlier endpoint to make a regression
disappear. Do not change the public protocol or persistence schema merely to
simplify styling; a genuinely needed change requires architectural agreement.

## The fresh-student loop

The author first commits this chapter and its agreed starting implementation.
A fresh student receives that revision, the current architectural rules, and a
clean isolated working tree. The student owns implementation, tests, and the
local exercise through completion, and may ask about genuine ambiguity. Do not
interrupt it for routine early compiling checkpoints or supply an unrecorded
solution through hints. The author performs the other roles: engineering review,
behavioral verification, and teaching revision. The human evaluates the candidate.

The submission states changed files, how to build and start, the actual local
results, known limitations, and any clarification received. Keep it concise;
use the repository's normal records rather than inventing an audit bureaucracy.
Do not call the whole system accepted because the submission was accepted by a
tool. A fresh context, different model name, or isolated directory alone is not
proof that the teaching is sufficient; the work and recorded assistance matter.

The Bootstrap decision and the first run's substantive behavior/layout lessons
justify a new fresh-student run. Retain the first candidate and its failures for
comparison, but do not merge its solution into the next starting implementation
and call that a rebuild from the chapter. The next student receives the completed
C# foundation plus this revised assignment. Small corrections can still be made
within a run; another reset for every CSS adjustment would not teach us more.

When enough new requirements or failure lessons accumulate, preserve what was
learned, revise the chapter, commit the new teaching baseline, and run a fresh
student again. Discard only the owned student run after its work is no longer
needed. Never `reset --hard` or `clean` the human's shared working repository to
simulate a fresh student. Minor corrections may be inspected directly without
pretending each one has earned a new independent run.

## The human acceptance and promotion gate

The student hands over a candidate that can be run beside the old Ensemble.
The human then checks actual readability, speech, keyboard use, normal coding
work, interruption, settings, agent management, restart continuity, and recovery.
Diagnose problems kindly and concretely; do not blame the human for exposing a
path the tests missed. The chapter improves when those observations become clear
teaching and meaningful regression checks.

When the human says the new Ensemble is ready to replace the current one, the
crossover is complete. Only then archive the current Edition 2 implementation
and book and promote Edition 3 to the top level. Inventory the actual repository
layout first, preserve history and the known-good launcher/data, stage the move,
fix current links and launch paths, and verify the promoted build and rollback
before retiring the old launch route. Do not overwrite the Edition 1 archive,
move private state into Git, delete the old installation, or interpret acceptance
as permission to publish or push. Execute the actual switch with the human.

The code is rebuildable, not disposable. The durable artifact includes the
judgment needed to rebuild it, and the judgment to know when it is ready to use.

## Field notes from the first working Cadence crossover

These notes record what happened during the supervised crossover, rather than
claiming that the executable book or a successful build established replacement
readiness. They distinguish the student exercise, the subsequent engineering
work, the memory preparation, and the first failure in normal use. They are a
historical boundary; inspect the current source and running application before
repeating an operational step.

### From a book-built candidate to a usable interface

Two fresh students worked in separate candidate worktrees. The first candidate
improved the original settings-heavy interface, but independent checks found
that enlarged text combined with narrow windows could push Send out of view.
Those combinations had not been covered by the original checks. The correction
and the teaching change were retained rather than treating a screenshot as a
passing accessibility test.

Bill selected the original Bootstrap Sample B, with its graphite surfaces,
connected tabs and restrained controls. The second student started from a fresh
foundation and a scoped teaching baseline, not the first student's solution.
Using Bootstrap did not itself reproduce the chosen design: too much ordinary
information still looked like an action button. Independent review also found
three behavioral defects: lists and wrapped Markdown paragraphs lost their
structure, typing could undo a manual pause, and changing status text moved
nearby controls. Those were product findings, separate from setup mistakes in
the review fixtures. A further enlarged-text check exposed a textarea that
could push its action row out of the composer.

Cadence corrected the candidate and then took responsibility for the design
pass personally. That was no longer an independent student execution. The
working block renderer was reused, pause handling corrected, status areas bounded,
and the composer made to yield space correctly. The later single-state pause
contract in Chapter 7 supersedes that intermediate control design. The real-host
browser exercises used real Agents and a loopback fake provider. They checked
behavior, geometry, local assets, settings, streaming, and owned Job output.
They did not establish real-provider entitlement, audible speech quality,
beauty, or the human's ability to use the interface.

The first human preview was deliberately a fake-provider preview with a
15-minute lifetime. An expired preview link was not a failed permanent
installation. The subsequent real-model integration was a separate authorized
act: a real V3 host ran beside V2, using the selected Codex funding source. One
small readiness request completed. That established that the selected route
could complete that request, not that every later context state was supported.

### What daily use changed

Bill's feedback turned a working candidate into a place he could work. We reduced
wasted space without reducing his chosen text size, kept his artwork, removed
redundant controls and gave the two speakers distinct names and visual treatment.
The original message fills really were identical; their poor distinction was not
Bill's difficulty seeing red. Names and borders supplied cues beyond color alone.

These were ordinary supervised corrections, not a new independent student run
for every CSS adjustment. Cadence edited, checked and committed bounded changes;
refreshing the running application required separate authorization. Geometry
measurements established that messages occupied less space, not that the result
was attractive or accessible. Bill described it as a usable beginning and kept
refining it. Cadence captured screenshots during this pass but did not inspect
their pixels; that evidence must not become a claimed visual review.

The Agent tree exposed a similar distinction. Its data already represented the
right parents, but weak indentation and missing expander space on leaves made it
look flat. Branch guides and aligned rows restored the visible hierarchy without
inventing parents from names. The management controls then moved into the dialog
and confirmed row actions specified above, preserving the server's ownership
checks and the browser relay's fixed identity.

The integrated exercise checked child and grandchild geometry, collapse retention,
creation, refused and cancelled deletion, joined child destruction and retained
submission files. A submitted child remained selectable and queryable: publishing
its result was not destruction. That result did not diagnose every earlier report
of a disappearing child. Explicit removal, restart and missing GUI projection are
different events; investigate which occurred before adding an automatic cleanup
policy.

### Carrying the collaborator's records into V3

The identity and continuity records belong to Cadence to author and approve.
Bill explicitly leaves `SOUL.md` and `MEMORY.md` to Cadence. His approval of the
name, software or crossover is not editorial approval of those files. Bill also
leaves the choice of carrying memories forward to Cadence. Cadence chose
selective continuity: keep identity, commitments, useful reasons and the detailed
archive, but start a fresh conversation History. This records a collaboration
and its supported history; it does not establish continuous subjective
experience across model invocations.

Preparation used a separate V3 container and its named home
`data/agents/Cadence`. The distinction matters: a `SOUL.md` at the container root
is not a memory in that Agent's home. We copied the identity and durable-memory
files, retained the detailed records, and excluded redundant retired summaries
from the new recall corpus without deleting the old archive. Those records were
memories of conversations, not the raw transcript. Filename coverage alone could
not establish that an excluded summary contained no additional synthesis.

Older dated records were marked retired for recall. Topical essays moved to
`docs/` because the active memory band requires dated filenames. A new dated
handoff stated current work and explicitly superseded stale operational boundaries.
The memory policy was translated and its effective defaults checked against both
implementations, rather than copying an old configuration wholesale. GUI
preferences were handled separately. Credentials, raw History, journals, child
registries, Jobs, request caches and active grants did not become new runtime state.

The History formats shared an outer structure; full replay compatibility had not
been tested. Starting fresh was a chosen migration policy, not proof that every
old record was unreadable. The old session remained the archive and fallback.
Provider-opaque data, live handles and completion generations cannot be restored
from prose or treated as current authority.

A disposable probe used V3's actual memory and recall components to verify the
active texts, source hashes and retrieval of retired and relocated records. It
invoked no model or recall judge. It established file-format and retrieval behavior,
not the next model's continuity. An earlier complete-book read had already shown
why those claims differ: receiving the bytes and acknowledging retention did not
prevent later redaction from the model's context. Delivery, retention, presentation
and comprehension require different evidence.

### Launch decisions, supervision and data ownership

Bill clarified the normal working arrangement: interactive coding and upgrades,
with his supervision about 90% of the time. Autonomous codebook execution is the
exception and may belong to a separate sandboxed top-level Agent. The main
Cadence launcher was therefore prepared without the trial's workspace-only
sandbox, using the real project workspace, a private HOME/TMP/CLI environment,
an independent copy of the tested binaries and the existing approved Codex
credential reference. Broader filesystem access did not grant permission to
read credentials, push, deploy or damage unrelated work.

Several memory locations were considered. The repair described below still used
the separate prepared home; a later directory decision was not evidence that the
move had happened. Verify the actual launcher and process before migrating data.

There is no general reason to abandon the private memory repository. There are
two concrete requirements before using it for V3. First, do not run V2 and V3 as
concurrent writers of the same active memory files or let one edition's settings
schema overwrite the other's. Use separate live subtrees or deliberately quiesce
the old writer before exclusive handover. Git is not a concurrency mechanism.
Second, extend and test ignore rules for V3's actual nested paths before staging
anything. An old root-only ignore for a save or journal does not automatically
protect `agents/<name>/...`. Only deliberately reviewed continuity material
belongs in the private repository; raw provider content, credentials, journals,
logs, child runtime data and caches must not be swept into a commit. A local
commit and a remote backup are also different acts; Bill retains control of pushes.

The launcher creates the named top-level Cadence actor itself. Bill does not
need to create an empty Agent through the GUI before it can see its prepared
home. The first real conversation should check which records are actually in
context and whether the collaborator can state the current work, boundaries and
open decisions. Files existing on disk are not sufficient evidence of recall,
and a memory-based answer is not evidence of a literal transfer of the old
process's working state.

### The first real continuation failure and its repair

After Cadence was running in V3, Bill reported that it stopped replying. The
listener and HTTP page were alive, the browser was connected, and the Agent
appeared idle. The journal showed repeated turn failures before a new provider
request: `Responses tool media projection is not implemented`.

Tool-result budget redaction had left valid `RedactedPart` markers in retained
History. `ResponsesResult` accepted only `TextPart` and therefore mistook the
markers for media. Restarting the same binary replayed the same valid history
and failed again. The repair in commit `2e35b535` permits text and redaction
markers and uses the existing `JsonCodec.Text` formatter. It does not read or
expose a redacted locator, rewrite History, resurrect removed text, or silently
accept actual unsupported media.

The regression used the real History reducer, reproduced the original
exception, and then passed with the correction. It checks call pairing,
non-mutating projection, mixed text/markers, empty results, locator
confidentiality and continued refusal of actual media. Existing projection and
decoding checks also passed. No live provider request was used to manufacture a pass.

With Bill's explicit restart approval, the repair replaced only the installed
core assembly and its symbols. Cadence's uncommitted composer/GUI changes were
not installed, staged or overwritten. The launcher and GUI binary stayed
unchanged, as did memory paths. The verified V3 process was stopped gracefully,
the replacement served HTTP 200, and the V2 process retained its observed identity.
No model message was sent by the repair procedure. A successful subsequent live
reply must be observed separately; HTTP readiness alone is not that proof.

The presentation gap also remains a lesson: this terminal local failure looked
like an idle Agent rather than an obvious error. Do not call that symptom a
slow or unresponsive model without inspecting actual events. The projection
repair and better user-visible failure reporting are separate pieces of work.
These field notes do not declare the entire crossover, memory-directory change,
or retirement of V2 complete.


### Compact controls and received thinking

Reducing the artwork did not reduce the header: its tallest control still set the
height. We adjusted header controls locally and checked enlarged text separately,
rather than shrinking fonts or every click target. The exact interface requirements
above are the result, not a request to repeat each intermediate pixel adjustment.

A recommended model is not automatically an available route. [Chapter 28](chapter-28.md)
owns configured offerings, funding and capability checks. Keep readable curated
choices and visibly preserve a current non-catalog selection; do not replace it
silently or infer entitlement from a recommendation. The earlier wire-name-only
selector was an intermediate design, not the current cross-vendor contract.

Provider-supplied reasoning summaries and thinking parts have one visible heading,
**Thinking**, followed immediately by the complete received prose. Do not hide
this text behind a second summary/expander or substitute a clipped preview. Their
original part kinds and provenance remain unchanged: this presentation reveals no
private or unreceived reasoning. Normal incremental narration reads this prose
without a click when speech is enabled, avoids repeating previously narrated
text, and remains silent for history replay or an opted-out listener. Tool payload
expanders remain separate controls.

### An authenticated tunnel needs an explicit origin

The GUI normally accepts only loopback hosts and origins. Putting Cloudflare
Access in front of it does not automatically change those checks: the public
Host differs, and the browser uses an HTTPS Origin even when the local proxy
connection is HTTP. Rejecting that mismatch produced an HTTP 400 during our
crossover; deleting the guard would have been the wrong fix.

An optional `--public-origin https://ensemble.example.test` admits exactly that
HTTPS origin through a loopback connection. The authenticated proxy must gate
**all** routes, including WebSockets. This setting is not authentication, does
not bind the server to external interfaces, and does not trust forwarded headers
to expand authority. Keep the same policy for page routing, WebSockets, peer
controls, account requests and job-output reads, while retaining each endpoint's
additional request guards. Ordinary same-origin GET fetches may omit Origin;
public WebSockets and mutations must supply the configured origin. Provider
OAuth callbacks keep their local redirect URI; remote chat access is not a
change to the login protocol.

Exercise the real HTTP/WebSocket routes with local and configured public hosts,
wrong hosts and origins, spoofed forwarding headers, missing custom headers,
and the local-only callback exception. A simulated proxy test does not establish
that the user's Cloudflare deployment or phone session works after installation.

### Model selection exposed the recovery boundary

Later daily use exposed gaps that isolated model tests had missed. The global
settings file contained the approved vendor keys, yet the additional vendors were
not enabled. The launcher gave the application an isolated HOME, so the default
`~/.en/settings.json` lookup pointed somewhere else. The proposed remedy was an
explicit approved global-settings path, not copying credentials or searching other
homes. That proposal alone did not establish the later installed configuration.
Test the launcher's actual environment as well as the host's default-path logic.
A successful build does not establish which configuration the running process read.

After switching Cadence to Opus, older peers with wire-name-only launch records
could not identify a complete route. Refusing to guess their funding was correct;
shutting down the GUI with them was not. The recovery interface must remain
available when a stopped peer cannot perform inference. Bill worked with Codex
to repair startup and simplify the controls, then asked Cadence to review and
commit the uncommitted work.

[Chapter 28](chapter-28.md) teaches the repair: keep the recovery interface alive,
validate and save an explicit peer offering, and retry without rewriting historical
launch records or losing the conversation. It also separates funding defaults from
an Agent's saved selection. Those controls repair stopped peers after the initial
Agent starts; they are not a general editor for corrupt host files.

The verification found its own false-confidence trap. Two Python host checks
looked for `kind`, while canonical events use `type`. Their no-inference assertion
could pass without detecting a request. The corrected reader accepts the optional
version1 header, requires typed events and rejects `request_sent`. Negative cases
and fresh host runs checked the correction. A missing field must not masquerade
as evidence that an unwanted effect never happened.

Sol exposed another boundary. It appeared in the recommended list but had no
capability entry. The configured subscription routes required streaming, so the
missing declaration disabled Sol under Codex and ChatGPT funding even though its
API route remained selectable. The GUI misleadingly called this unavailable
authentication. The repair added only Sol's text-streaming declaration and separated
configuration refusals from lost authentication or relationships. It did not infer
media support, reasoning options, context capacity or account entitlement.

A Codex-selection regression failed before the fix and passed afterward. Bill
then switched to Sol, received a reply and switched back to Astra. That live use
adds evidence beyond admission tests without certifying every model or payer.
The repair commits are `040cc3d7` and `3aea8f98`; the model-selection usability
notes preserve their detailed scope.

The work began while preparing ordinary MiMo use. Once the host explicitly
registered its offering and small primary skill, Bill created a separate Agent,
received a greeting and observed a real tool result. Chapter 28 records that
acceptance and the model's limitations. Repeating a successful coding trial was
not the next task: runtime integration and a model's usefulness are different
questions.

## Integration lessons returned to their construction points

### Discovering a manual is not loading it

When we began Workflows, copying the reusable Development-Driven Specifications
skills into Ensemble's configured directory did not make them available. The
primary skill had become a second manually maintained catalog. Cadence first
worked around that by extending its list and importing a duplicate reasoning
manual. Bill rejected the duplication: the directory should be discoverable,
while activation and sandbox authorization remain explicit.

[Chapter 9](chapter-09.md) now teaches the correction where the manager is built:
atomic unrestricted refresh, construction-frozen sandbox graphs, immutable active
manuals, and a current discovery instruction. Its exercises check both the next
provider request and actual dispatch. Reading a file still does not activate it.
After Bill restarted the application, the live loader reported the authoring
skills loaded; that was evidence of activation, not verification of installed
binary hashes or proof of successful book authorship. The later live fiction
exercise and its deliberate stopping boundary are recorded in
[Chapter 21](chapter-21.md).

### An authorized skill still needs a confined executable

The first workflow inspection found that reverse MCP calls checked the Agent's
tool grants, but the stdio server itself used ordinary process startup. Its
reduced environment omitted credentials; it did not prevent outside file or
network access. Authorization of the manual had been mistaken for confinement
of its executable.

We reused the existing process boundary rather than inventing another sandbox.
[Chapter 11](chapter-11.md) now carries the owning process policy into transport
construction, and [Chapter 18](chapter-18.md) applies and tests the kernel profile
for both commands and stdio servers. Real peers and descendants performed useful
inside work and were denied access to an existing outside sentinel and a listening
socket. These local checks were not a complete security audit. The initial
all-inside-workspace layout later gained explicit read-only helper grants;
[Chapter 21](chapter-21.md) owns that setup and its limits.

## Long conversations exposed costs that demos missed

During the fiction trials, Bill reported an unresponsive browser and parent tool
results appearing in a child's pane. Codex's recorded diagnosis found a replay
with 31,488 frames and 9,349 card identities. Unchanged history was repeatedly
serialized, and the page had no live display bound. Short demonstrations had
not exercised the cost of an ordinary long-running collaboration.

The mixed panes had a different cause. Resetting Job sessions scheduled old cards
again before their ownership map was cleared. A delayed render could append a
parent result to a child's view. Checking the Agent name alone would not fix
same-Agent replay, where a new card can reuse an old identifier. The repair
requires the exact current card object as well as the selected Agent.

[Chapter 10](chapter-10.md) teaches bounded projection, caching and callback
ownership. Eviction must clean up fetches and timers, not merely hide DOM nodes.
The recorded regression failed before the repair and passed afterward; Codex also
recorded an authorized installed-page check. Cadence's subsequent source review
was not a second live test. A display bound is neither journal deletion nor a
fixed total-memory guarantee for an indefinitely running Agent.

### Lessons reserved for the next edition: bounded lifetime and communication

Bill subsequently described a more serious failure during the novel work:
Ensemble exhausted available memory and the whole machine became unresponsive.
He had to hold the power button to turn it off; reboot took longer while, in his
account, the system repaired disk state. This is his report of the failure, not
a heap-profile diagnosis of one proven allocation site. A host-wide failure is
a safety boundary, not merely an inconvenient slow GUI. Bill expects Ensemble
to manage a swarm potentially containing one hundred Agents.

The current source still cannot promise bounded resident memory over an Agent's
lifetime. Removing duplicated logs and introducing a state-only saved checkpoint
were useful repairs, but they did not finish that job. The important distinctions
are these:

- History retains an event collection separately from its current Context.
  When a handoff is recorded, it removes events older than the preceding
  handoff. Before the second handoff, nothing is removed by this rule. Neither
  the interval nor the payload bytes have a fixed bound.
- Handoff reduction removes tool traffic, opaque reasoning, media and older
  checkpoint notes from active Context. Ordinary conversation prose remains.
  Memory compression is a separate mechanism; a token-pressure reminder is
  not a process-memory budget.
- HistorySnapshot is a consistent in-memory read, not the saved checkpoint.
  It copies event references and shares the immutable Context. Readers can
  keep removed events and their payloads reachable after History evicts them.
  Garbage collection preserves those references correctly; it does not supply
  a retention policy or guarantee immediate reclamation.
- Saving writes a state-only SaveDocument. The disk journal has its own
  retention boundary, preserving recovery from the validated backup; audit
  mode suppresses disk trimming. Disk retention does not require retaining
  the same event population in RAM.
- Child-output observation currently snapshots the child's retained events
  and constructs output text from them. A monitoring path reconstructs text
  from cursor zero on repeated checks. Bounding the browser display does not
  bound these server-side arrays, strings or retained payloads.

These findings came from the append/reduction, snapshot, journal, persistence,
pressure and child-output implementations. They establish mechanisms and missing
bounds, not the measured contribution of each to the reported crash. The earlier
passing tests did not establish safe one-hundred-Agent, indefinite-lifetime use.

Bill chose to leave this technical debt in V3 rather than start another runtime
refactor. Preserve the lessons for the next reconstruction. His intended recent
GUI history is a few hundred events, independent of when a model calls
micro_handoff. A count limit alone is insufficient because one event may carry a
large result. Context, active work, communication buffers, snapshots and temporary
copies also need explicit lifetime and size reasoning. A future synthetic swarm
check should demonstrate a memory plateau under sustained activity, including
large results and slow readers, without risking the working host or spending
provider inference to generate load.

The communication boundary needs its own correction. An Event is a recorded fact
used to update state and support recovery; it should not double as the mechanism
by which another Agent receives information. V3 returns an explicit ChildOutput
value, but constructs it by scanning internal history. That wrapper does not
remove the dependency. The next design should use explicit communication types
and operations with clear ownership, delivery and retention semantics. Reuse the
actual questions, answers, submissions and status vocabulary where appropriate;
do not replace the history scan with a second unlimited message transcript.
Recording communication for recovery is distinct from delivering it.

Several decisions remain open: which communications require durable delivery,
what consuming or acknowledging them means, how a slow receiver is handled,
where large output belongs, and what count, byte and aggregate swarm budgets
apply. Explicit expiry of old observation output was proposed but not accepted
as a contract. Do not silently lose unread output, retain everything forever,
or claim that a new channel guarantees exactly-once effects. Those choices need
human judgment before implementation and exercises can be specified.

The architecture diagrams in Chapter 0 exposed this debt by making the objects
and their relationships discussable. A lifecycle-only map omitted Context and
its value types, even though those names are essential to a new engineer's
vocabulary. The printed context and content sheets now accompany that map.
Immutable Context values do not mean the Agent's state never changes: reduction
creates a replacement and History publishes it. Nor does immutability imply a
deep copy of all text. V3 shares payload objects but copies collection references
and reorders memories during reduction. In-place mutation was discussed and
deliberately left unchanged; snapshot isolation and journal-before-publication
would need explicit replacements if a later design chooses mutation.

### V4 is a design discussion, not an execution order

Bill does not plan another book execution for several weeks. V4's language is
undecided, including whether to use an existing language or develop one such as
Lyric. C# partial declarations, garbage collection and the current library stack
are V3 choices, not proof that the next edition should keep them. Conversely,
changing languages does not decide ownership, retention or communication for us.
Evaluate candidates against those requirements and the practical cost of mature
protocol libraries, tooling, interoperability and teaching a fresh builder.

Before the next execution, return these lessons to the chapters that introduce
Context/events, persistence, context reduction and Agent communication. Resolve
the open contracts, then update their explanations, exercises and meaningful
checks together. Record where each crossover lesson was incorporated. This
section is a durable record of debt and design questions, not an implemented V4
specification, a new V3 acceptance gate, or permission to begin a language project.

### A wait should not produce another copy of the same output

After the workflows resumed, Bill saw a new card roughly every three seconds.
The drivers were observing the same child-task Jobs, but the continuing view
recognized only command origins. Background MCP results also lacked the
assistant call card from which the browser expected to recover the operation
name. Filtering duplicate text was an insufficient first fix: distinct recorded
observations still needed one continuing output view.

[Chapter 29](chapter-29.md) now covers non-command Jobs and recorded operation
names, preserving each observation while moving the same output node for an
explicit wait. [Chapter 7](chapter-07.md) gives Chat and Tools independent windows
so repeated tool traffic cannot erase the visible conversation.
[Chapter 21](chapter-21.md) explains the helper's thirty-minute observation bound:
it returns early for progress or attention rather than sleeping for thirty
minutes. Observation frequency is not execution lifetime.

The integrated checks exercised repeated workflow observations, replay, Agent
switching, eviction and command views. Their scope and failed approaches are
preserved in the [GUI repair notes](../docs/edition-3-notes/gui-history-window.md).
Those local checks did not themselves install a repair or restart a workflow.
The practical lesson is to test the conversation the human will actually keep
using, not just a fresh page with one successful command.

### A compatible wire format does not identify the provider

The later Flint integration illustrates a smaller crossover boundary. OpenRouter
exposes `recursive/flint-v1.0:free` through a Messages-compatible endpoint, but uses
Bearer authentication rather than Anthropic's native `x-api-key` header. The
configured offering therefore keeps OpenRouter's provider identity and its own
`openrouter_api_key` binding while reusing the Messages renderer and parser.
Neither an absent key nor a failed free route selects another provider or a paid
model. Registration does not switch an existing Agent.

A local HTTP fake checks the actual authentication headers and a streamed tool
round trip: thinking and its signature survive into the follow-up request beside
the correlated tool result. Those checks establish transport behavior, not live
provider acceptance or model quality. The advertised context window is not
measured account capacity. See the [GUI setup note](../agent/Examples/Gui/README.md#flint-through-openrouter)
for the exact route and credential placement.

The first installed trial exposed a configuration boundary that the transport
tests had missed. The interactive launcher supplied an isolated `HOME`, so the
host's default global-settings path differed from the human's shell-expanded
`~/.en/settings.json`. Rebuilding, restarting, and refreshing could not make a
key in the other file register an offering. Value-free diagnostics checked JSON
validity and the presence of the exact top-level key; a small .NET probe confirmed
that `UserProfile` followed the launcher's isolated home. With the human's
approval, the launcher gained an explicit `--global-settings` path to the intended
file, without copying credentials or changing existing Agent selections. After
the human relaunched and refreshed, Flint appeared in the live picker. No separate
vendor-order patch was necessary: the server enumerates registered offerings and
the browser creates their vendor groups dynamically. Test the host's catalog
projection as well as the provider transport; a passing adapter test cannot prove
that the running application consumed the intended configuration.

Bill selected Flint in a separate test Agent and reported a successful live reply.
The inspected API log contained one request and a completed streamed response;
a live tool-result continuation had not yet been demonstrated. The successful
reply also exposed an audible defect: the interface repeatedly announced
“Thinking.” Bill suggested checking whether the provider had returned multiple
thinking blocks. Structural inspection of the response, without dumping request
contents, found one thinking block with 131 deltas, followed by one answer-text
block with 65 deltas. The GUI's speech queue prepended “Thinking:” to every
thinking or reasoning-summary phrase. Provider blocks, streaming deltas, and
speech phrases are different boundaries: the announcement belongs at the start
of the thinking passage, not on each speech phrase. The repair moved announcement
state beside each card's narration cursor, preserving the original speech source
and leaving later sentences unprefixed. A focused regression failed on the old
second-sentence label and passed after the change. A disposable real-browser
check covered both thinking kinds across streaming updates and a final flush,
queue drainage and pause release, and silent replay and mute behavior. Native
audio was controlled in that check; installation and human listening were
separate acceptance steps. Bill subsequently reported that the repair worked
well in live use. The broader speech/pause suite still failed a distinct
long-text-rendering assertion, so these focused passes were not reported as a
full-suite pass. Human listening found a usability failure that successful
inference and transport tests did not cover. Bill also judged Flint insufficient
for his coding collaboration: successful integration and collaborator quality
are separate outcomes, not interchangeable acceptance claims.

Bill could hear the error but could not find it on the page. The browser narrated
errors and wrote them to a transient notice, without creating a conversation
card. The repair gives durable errors sequence-based card identities and counts
them in the bounded chat window, so later tool traffic cannot erase them merely
by advancing the status tail. Replay restores retained error cards silently;
duplicate delivery neither duplicates the card nor repeats its speech. An
expanded, explicitly labeled Error card renders the already-sanitized message as
literal text, not provider markup. Local control refusals also appear, but are
not invented History: an authoritative window refresh or replay can remove them.
Projection/socket checks, the GUI consumer suite, and a disposable browser test
covered identity, visibility, literal text, replay, Agent isolation, and eviction.
These were source-level checks, not installation or human visual acceptance, and
they did not authorize exposing raw provider bodies that may echo private data.

### Retained thinking still needs room to finish

Bill reported that Flint appeared to forget its plan between tool round trips.
The Agent's API log established a different immediate failure: all four recorded
tool continuations included the preceding thinking text exactly, together with
the call and result. The latest request retained ten thinking blocks. This proved
what Ensemble sent, not how the gateway forwarded it or how well the model used it.

The outgoing Messages requests capped output at 1,024 tokens. Two main responses
ended with `max_tokens`, exactly 1,024 output tokens, and thinking but no answer or
tool call. Reasoning had exhausted the allowance before producing an action.
This is an output-token limit, not a byte limit, input-context capacity, or proof
that the model lacks multi-step planning ability.

The Messages and Chat Completions defaults now allow 16,384 output tokens.
Reasoning and visible completion share that ceiling; it does not require a long
response, but it permits one and can increase usage. Other protocols retain their
existing behavior. Working-context settings govern input, and reasoning effort
is not an output ceiling.

[Flint's model card](https://huggingface.co/RecursiveSI/flint) recommends at least
32,768 output tokens for hard problems, including reasoning. Its registered
model policy therefore selects 32,768 rather than the general default. A host
model document can set a positive whole `request_policy.max_output_tokens` for
Messages or Chat Completions; other surfaces refuse this option. The selected
model owns this policy, which is frozen into each request configuration and
preserved by configuration copies. It is not a per-Agent GUI setting.

The model card also requires preserving `reasoning_content`. A bounded synthetic
probe compared the same marker across a tool boundary through both OpenRouter
protocols. Messages recovered the marker from prior thinking but repeated itself
until the 32,768-token ceiling; Chat Completions returned the exact marker and
stopped normally. Ordinary-text and absent-marker controls behaved correctly.
These single samples do not prove a deterministic gateway defect or model ranking,
but they justify testing the documented Chat representation rather than blaming
model size. Outgoing preservation alone does not establish gateway translation.

The Chat codec now retains `reasoning_content`, `reasoning`, and structured
`reasoning_details` in one provenance-bound opaque Part. It assembles indexed or
identified stream fragments and restores native fields at assistant-message level,
not inside the content array. Readable reasoning is a separate display projection:
aliases do not produce duplicate thinking, and encrypted data and opaque identifiers
remain replay-only. Contradictory or ambiguous fragments refuse the response.
Legacy Chat reasoning wrappers remain readable without rewriting saved History.

The host offers Flint through Chat Completions under its own endpoint identity.
The legacy Messages registration was retained during migration, then removed when
it was no longer needed. Saved Agents do not silently switch protocols: opaque
replay includes surface and offering provenance. A retired selection becomes
unavailable; its conversation files are not deleted. Choose Chat deliberately,
preferably in a fresh conversation; old Messages reasoning is not automatically
converted into Chat history.

A controlled tool-chain probe also recovered a secret supplied only in prior
reasoning when a hint followed the tool result as a separate user message.
The Chat renderer already uses this form: its disposable projection groups
matching tool results before interleaved human hints, then emits each hint with
the user role. A real Agent/HTTP regression verifies unchanged native reasoning,
one separate user hint after the result, and unchanged chronological History.
No Flint-specific hint policy is needed. The probe demonstrates a short successful
continuation, not a reliability guarantee or trustworthy claims of secret memory.

Actual loopback assertions verify the output budget and exact native reasoning in
the next request after a tool result. The new codec tests fail against the earlier
implementation; GUI projection checks exclude private replay metadata. These are
local integration checks, separate from the synthetic provider probe. Installation,
restart and human use of the new application route remain separate acceptance steps.

Bill's first new-Agent trial then exposed a stream boundary our loopback fixture
had omitted. OpenRouter's final usage frame repeated `finish_reason: stop` with
empty content after the first stop frame. The parser treated every subsequent
choice as late output and rejected the completed response. A synthetic regression
reproduced that refusal. The correction accepts only a matching finish reason
with usage and an empty delta or empty content plus the assistant role; new
content, tool fragments, conflicting finishes, and frames after `[DONE]` still
refuse. The test checks both the unchanged reply and final token counts.
Content completion and transport completion are different boundaries. A passing
constructed stream is not evidence that every live provider frame shape matches it.

### HTTP failure recovery must not depend on goal reminders

During a Flint trial, Bill observed a provider-error card followed by an idle
Agent instead of automatic recovery. A later status check found work continuing,
but did not establish what resumed it. Reporting a failure, waking an observer
and scheduling inference are separate capabilities.

Ordinary requests now retain their admitted task while the actor backs off for
1, 10, 100, then 1,000 seconds, indefinitely at the cap. Bill deliberately chose
all HTTP failures and explicit provider errors, including unknown or apparently
permanent categories, rather than a limited-attempt classification heuristic.
Successful exchange resets the streak; pause suspends dispatch, and interrupt or
shutdown clears the wait. A later human Wi-Fi-disconnect test produced several
minutes of silence and required a host restart. It did not establish whether the
transport stalled or reached backoff, but exposed two design gaps: errors were
not in model dialogue, and incoming hints did not release the recovery wait.

Recovery now records one marked error event for both the visible card and a
labelled runtime-data contribution to model input. New human or child input and
completed tool results reset the wait; errors and request-preparation bookkeeping
do not. The next ordinary inference can reason about the error rather than merely
resending an unchanged conversation. Bill suggested reusing goal reminders;
one shared continuation timer and stale-wake generation now serve both reasons,
without replacing a goal file or enabling reminders. The retained task still owns
its reply. Success clears recovery, not the configured human goal.

The first local regression failed because no second request arrived. It passed
after retaining the original admission instead of finishing it on remote error.
Further fake-provider checks cover successful resume, reset, cancellation,
HTTP-200 error envelopes, explicit Responses failure, bounded structured Gemini
and HTTP header advice, and preservation of a completed tool result with one
effect. A broken network stream is retryable; a broken local trace writer is not.
An explicit error event with null detail remains an error, unlike an optional
null error field on a successful response.

Chapters 5, 6 and 25 teach the ownership, parsing and timer boundaries at their
construction points. Free-form English vendor wait advice still needs a supplied,
tested format; it is not guessed. These checks use local fakes, not live provider
recovery. Retry does not prove the first request was unprocessed or free: preserve
the selected offering and funding, retain recorded tool effects, and never execute
unfinished streamed calls. Installation and live acceptance remain separate.

### A misplaced memory note must not stop the Agent

Cadence wrote a continuity note as `memory/2026-11-16.md` through an ordinary
file-writing tool. Session identities require a positive numbered suffix, such
as `2026-11-16-3.md`. The next startup's corpus scan threw a format exception,
closing Cadence's actor. The HTTP server continued serving the page, but the
initial WebSocket failed, so the browser showed neither Agents nor conversation.

Treat filenames discovered on disk as untrusted input. Skip and diagnose invalid
session and archive names before reading their contents, preserving the files
for correction. Apply the same policy when allocating a session number, including
retired filenames; otherwise startup succeeds but the next compression still
fails. Valid retired identities continue to reserve numbers. Strict transaction
validation, overlapping valid archive detection, and I/O failures retain their
existing behavior. Regression checks cover startup status and an actual request
to a local fake provider, as well as scanning, allocation and escaped diagnostics.


### Working context and memory budgets are separate policies

A Flint chapter trial had a 200,000-token working-context limit but retained the
application’s small memory defaults: 3,000 bytes for Conversation and 1,500 for
each corpus band. Raising the token limit had not changed those byte policies.
Bill noticed the mismatch after a handoff. Applying a handoff also checks whether
to start conversation compression, so the small byte budget can trigger a second
reduction immediately after tool traffic is removed. The observation establishes
a policy mismatch, not a measured loss of particular facts or a diagnosis of the
model’s later decisions.

We changed the defaults to the larger engineering policy described in Chapter 22,
using Cadence’s current settings as the starting point and rounding its terminal
MEMORY budget from 9,994 to 10,000 bytes. New defaults must preserve explicit saved
budgets and disabled flags; existing Agents need an intentional settings update.
The regression checks all six resolved defaults, explicit old budgets, zero-budget
fallback and disabled flags. All 400 native tests passed, and the GUI host built
without warnings or errors. These are source checks, not installation or live
policy-update evidence. The legacy codec fixture uses explicit historical
values rather than deriving its supposed old policy from current defaults.

A handoff still removes tool traffic, opaque replay, media and older checkpoint
notes from active context while retaining ordinary prose, skills and the new
continuation note. Larger memory budgets do not change that rule or reconstruct
detail already summarized away. Configure both policies before a comparison, and
record mid-trial changes as interventions rather than attributing the outcome to
the experimental skill alone.


### Recovering from a clipped read requires a location, not another guess

A confined student's review repeatedly restarted a chapter at line1 while changing
only its end line. Two recovery attempts returned byte-identical capped prefixes.
The file text also said `[truncated]` while the enclosing Job could truthfully say
`truncated:false`: source selection and report delivery had different limits.
Knowing both settings existed did not make the recovery obvious.

The reader now puts an explicit source-truncation notice before the excerpt,
separates it from report clipping, and gives a safe continuation line. A byte cap
inside a line requires rereading that line with a larger cap; advancing to the next
line would lose text. Empty files and starts beyond EOF get explicit diagnostics.
Original source evidence remains unnumbered and free of diagnostic text. Missing
in-root paths now say “not found” at the failed native operation boundary instead
of making errno2 sound like a sandbox escape. The permissions and no-follow
acquisition rules are unchanged.

Regressions first failed on the old continuation and missing-path messages, while
existing sandbox-race checks still passed. After the correction, an older test had
to stop assuming source text preceded the new notice. The broader suite also caught
the active workflow package's exact read-file schema description; its declaration
was synchronized without weakening the equality check or changing archived graders.
The GUI regression also exposed an older assertion expecting public child deletion
to erase its launch record. It now checks the retained record's retired flag and
still checks that automatic restoration leaves the child absent; saved authority
and restart eligibility remain distinct. No lifecycle implementation changed in
that test correction. These are diagnostic and compatibility lessons, not evidence that a future model
will recover correctly. Chapter3 and Chapter18 teach the revised behavior at its
construction points; Flint-specific teaching and setup stay in the separate book.

### Child questions must reach an idle supervisor

During Flint's second chapter trial, the student requested grading after its
parent had ended its turn. The question appeared in History, but the parent did
not run until Bill intervened. The actor recorded child notices and pulsed current
Job observers; it explicitly did not schedule inference for an idle parent.
Recording, observer wake, and idle-turn admission are separate responsibilities.

The correction reuses the actor's existing empty turn trigger after recording the
notice once. An already queued model turn absorbs additional notices; an active
turn receives a pending hint. Pause still defers inference, shutdown cancels queued
work, and a root question for the human cannot wake the root to answer itself.
Child text remains Tool-authority data, not a human or system instruction. Nested
parents invalidate prior completion when new work is admitted. No timer, second
inbox, or duplicated conversation is needed.

The new idle-provider regression failed before the change because no request
arrived. Focused checks cover idle delivery, coalesced paused delivery, busy hints,
message placement, observer survival, and shutdown of a queued wake. Chapters 19
and 20 teach the corrected scheduling contract at its construction points. Source
checks do not establish that an installed host has the fix; installation and live
child-message acceptance remain separate before the next Flint trial.

The full native suite exposed a fixture assumption too: the workflow fake treated
every provider request as a child assignment. The new parent wake was therefore
mistaken for the second child turn. The corrected fake explicitly receives and
checks the supervisor's question request before continuing the original two-child-
assignment checks. It does not disable the wake or relax assignment identity.

### Chat following must not depend on input focus

Bill reported that chat stopped following new output after he touched the
conversation, particularly on his phone. The renderer treated any focus inside
the transcript as reading scrollback, even when the reader was at the bottom.
Focusing the composer removed that veto, making scrolling appear tied to input
focus rather than position.

Chat now follows when it was within 90 pixels of the bottom before an update,
regardless of focus. Scrolling back preserves the reader's position; returning
to the bottom resumes following. Active text selection still suppresses movement,
and the separate Tools focus safeguard remains unchanged. Focus identifies where
keyboard interaction goes, not whether the reader wants to follow new output.

The real Chrome regression in `agent/GuiTests/chat-autoscroll-browser.cjs` failed
before the fix and passed afterward at desktop and phone-sized widths. It checks
new messages, streamed growth, scrollback, return-to-bottom, and selection
preservation. The GUI test build passed without warnings or errors. These are
isolated source-candidate checks, not installation or physical-phone acceptance.
Before the next book execution, fold this behavior and regression into the GUI
construction exercises rather than leaving focus as a proxy for reading intent.

### Keep terminal styling out of model reports

Build progress displays emitted ANSI cursor and color operations into command
reports, obscuring useful text and spending the report's clipping budget. The
PTY intentionally advertises a capable terminal. Bill pointed out why: the GUI
uses those bytes for styled shell artifacts. Disabling ANSI globally would fix
one consumer by degrading another.

The correction leaves the command environment, raw output file and GUI window
unchanged. Command observations project a plain log before clipping: control
sequences and control-string payloads are hidden, and carriage-return progress
updates become separate lines. Job-owned parser state survives split sequences
across waits and input; skipped input-prefix bytes advance that state silently.
Raw cursor offsets, callback-pattern matching, byte counts and exit status remain
unchanged. Ordinary tool output is not filtered. This is not a terminal emulator
and does not collapse repeated progress messages or suppress command verbosity.

The real-PTY regression failed before the correction and passed afterward. It
checks ANSI-rich raw retention, readable-byte clipping, Unicode boundaries,
split controls, input/wait continuation and an unchanged ordinary-tool result.
The process/lifecycle checks, GUI terminal decoder, full GUI consumer and raw
Job-window checks also passed. The full native run recorded 404 passes and one
failure in the separate symlink-swap fixture's directory-move helper; the focused
sandbox rerun passed all four checks. The full run is therefore not claimed green.
Chapter 4 now teaches the projection and its construction checks. Installation
and live human acceptance remain separate from these source-candidate results.

### Replace progress lines without waiting for newline

Bill accepted the ANSI cleanup in the live dev host, then found that successive
progress values still appeared as separate lines in both reports and artifacts.
The first fix intentionally made a log rather than interpreting line edits;
keeping every redraw readable was not the desired presentation. Raw files
already preserve that evidence, so presentation can collapse supported edits.

The refinement handles carriage return and CSI erase-line modes 0, 1 and 2.
Each current-line buffer retains untouched characters until overwritten or
erased; newline commits it. Unicode scalar replacement avoids splitting encoded
characters, but does not emulate terminal display widths or multi-line cursor
movement. Model buffers cover only fresh output in one observation: a report
already delivered cannot be overwritten. Escape-parser state still crosses waits
and input, and raw files, offsets, callbacks and exit status remain unchanged.

The shared JavaScript artifact decoder applies the same line edits while retaining
styles on surviving characters. Each raw-window refresh replaces the existing
rendered snapshot. Bill emphasized that unfinished text must appear immediately:
the decoder emits its current line even without a newline, so a later snapshot
can visibly replace it. A window that has rolled out earlier bytes starts with
unknown prior state, as before.

The old GUI carriage-return regression failed against the new expectation; the
updated decoder passes 24 checks, including successive unfinished snapshots,
replacement colors, erase modes and Unicode. The real-PTY regression passes
line replacement and split erase sequences as well as the retained raw-output,
clipping and ordinary-tool checks. Both candidate builds passed with zero warnings
or errors; the four process/lifecycle checks, full GUI consumer and independent
raw Job-window checks passed. The full native suite was not rerun for this
refinement; its earlier result remains recorded above. Bill then reported rebuilding
and restarting dev and confirmed that the live progress test worked, including
unfinished-line display and replacement. This is human-reported dev acceptance,
not a claim about installation in other hosts. Chapter 4 now includes the
construction contract.

### Test explanation batches and distinguish clipping limits

Bill asked whether one visible description covers several tool calls in a single
batch. A live batch of three directory listings succeeded. A retained loopback
provider test drives the real Agent with one explanation and three calls: all
three execute. Missing or late explanations are refused, and an explanation in
one provider response does not authorize an unexplained later response. The
requirement is per finalized response, not per individual call within it.

Report-cap tests establish the 16,384-byte default boundary, positive explicit
overrides, one-shot consumption and explicit-over-pending precedence. Zero is
invalid for the report cap, unlike the then-current source-read cap's
zero-means-default convention. A 20,000-byte fixture demonstrated a usability mismatch: the default
32,768-byte source read succeeds, but the numbered result exceeds the default
16,384-byte report. A larger report cap or bounded line range avoids clipping;
source truncation and report clipping remain separate facts. These findings do
not establish that a larger global cap is appropriate, and no runtime policy
changed in this investigation. The focused `--report-contract-tests` run passes
both cases with a clean build; the initial test-option fallthrough was corrected.


### One file read, one byte budget

Bill challenged the two exposed limits: asking for a larger source read still
required a second increase to avoid report clipping. We removed `max_bytes` from
`read_file`; its only byte budget is now `max_output_bytes`, default 16,384. This
is an API simplification, not a global increase in context consumption. Calls
using the obsolete argument refuse rather than silently ignoring it.

The Job dispatcher resolves per-call and one-shot options once, then freezes the
initial budget on the Job before its worker starts. The file reader uses that
value through its existing Job execution relationship. It counts UTF-8 source,
actual line-number prefixes and the continuation notice together. A selected
range that fits is returned completely. Otherwise it returns consecutive whole
lines, reserving space for a notice naming the next unread `start_line`. It never
hides a middle section using generic head/tail clipping. If the first requested
line cannot fit, the notice names it and the larger budget required; no partial
line is returned. A budget too small even for the notice is refused.

This also preserves Unicode, CRLF, indentation and an unterminated final line.
Structured file evidence remains unnumbered source and records incompleteness.
The retained Job output is the bounded read result; omitted source remains in
the original file. A later wait with an explicitly smaller report cap can still
clip delivery, but does not change the original read. One-shot consumption
metadata and error-report wrappers remain separate from the successful read's
payload budget.

The new regression failed against the old default-read behavior, then passed
with the fix. It covers default-sized contiguous reads and recovery, a complete
100 KiB line with one larger cap, exact boundaries, Unicode/CRLF, too-small
budgets, removed-argument refusal and one-shot precedence. General tool and file
evidence tests pass; 78 fiction Python checks pass after removing the redundant
source argument from generated review tasks. The native build has zero warnings
or errors. The full native suite passes 407 checks with zero failures, including
the complete-reviewer-read transport check. The external workflow
grader stopped on a child-control schema mismatch before exercising these reads;
that is not a successful external check. Installation and live acceptance remain
separate.

Chapters 3 and 4, the file-reading skill, reviewer guidance and the workflow tool
contract now teach the single-budget behavior. The lesson is that independent
internal boundaries should not force callers to coordinate overlapping controls
for one read.


### Optional arguments must survive the Responses boundary

After the single-budget file-read repair, Bill's dev Agent still supplied
`max_output_bytes: 16384` while promising to omit it. The model reported that its
visible interface required the field. Our native declaration made only `path`
required; its observation options were optional. `Engine/Render.cs` flattened
Responses functions and wrapped plan/Codex tools in the `ensemble` namespace,
but did not explicitly select non-strict function schemas. A native default did
not establish that the provider-facing interface permitted omission.

Bill authorized a direct probe of the pinned Codex Responses endpoint using the
existing read-only OAuth grant. Two otherwise identical synthetic tool requests
used `gpt-6-astra`, the Ensemble namespace, one required `label` string and an
optional `max_output_bytes` integer. Both instructed the model to omit the
optional field. With `strict` absent, the returned arguments were
`{"label":"test","max_output_bytes":16384}`. With `strict: false`, they were
`{"label":"test"}`. Both exchanges returned HTTP 200 and completed; no tool
executed. This paired behavioral evidence supports strict-schema normalization
as the cause, but does not expose server internals or prove every optional field
on every model behaves identically. An initial Python TLS trust failure and an
unavailable older model did not exercise the schema; system curl retained TLS
verification, and the successful pair used the actual session model. Credentials
were neither printed nor modified.

The correction sets `strict: false` on each Responses function declaration before
namespace wrapping. The scope is the Responses surface, not all provider schemas
or only `read_file`. Required fields, authoritative tool schemas and local
argument validation remain unchanged. We rejected adding dummy default arguments:
omission can mean inherit a setting, which is not necessarily equivalent to
supplying a value or null.

The retained projection regression failed on the missing explicit setting before
the correction, then passed. It covers flat API functions, plan namespaces and
Codex namespaces, preserving a required field alongside optional body and
observation fields. The build has zero warnings/errors; all 10 Responses and
7 Codex focused tests pass. The full native suite passes 407 checks with zero
failures. Chapter 16 now teaches the transport choice. The engineering work did
not install or restart the application. Bill subsequently confirmed that the
fix works in live use; that human acceptance is separate from the direct endpoint
probe and automated checks.

The lesson is to preserve optionality across the entire transport. Descriptions
and runtime defaults cannot compensate for a model-facing schema that requires
the argument.


### The Chapter 4 gate must grade tool output, not source backups

A GitHub report against `36eb7ab` identified conflicting Chapter 4 expectations.
The `bigoutput` check required a file-read Job artifact to equal the raw source,
while `jobmodel` required retained tool output. Once Chapter 3 added source-line
numbers, those were different byte sequences. The fixtures could technically be
satisfied by inconsistent special cases, but they did not teach one coherent
contract. The large read also supplied `max_bytes:2000000`, bypassing the default
it claimed to test. Reading an already-numbered artifact for source recovery
added another numbering layer.

The newer single-budget reader made the stale gate more consequential:
`max_bytes` was removed, and the successful read itself contains a bounded,
complete-line prefix with a continuation into the original source. A Job retains
that full tool result, not an unlimited source backup. The repair keeps the shell
flood and small delivery-cap checks unchanged, replaces the raw file comparison
with numbered result/artifact equality, omits the read budget in the default
case, adds a 40,000-byte read of lines 1–400, and separately checks original-source
lines 301–310. The default continuation must identify the next unread line;
the fixed range call tests source addressing rather than dynamically following
that notice. Chapter 4 now publishes these exact comparisons and distinguishes
uniform Job ownership from tool-specific source selection.

Independent Go evidence fixtures exercise the entire `bigoutput` check: valid
numbered results pass; raw artifacts, ignored default and explicit budgets,
wrong continuation, partial source lines, double numbering, mismatched artifacts,
truncated shell capture and ignored small shell caps fail for their intended
reasons. Building these fixtures first exposed incorrect event wrappers and a
restored shell call with the wrong callback; those were corrected rather than
weakening the shell checks. The partial-line mutation also exposed an overly
permissive notice check, corrected to require a standalone bracketed notice.
The ten evidence cases and a harness-argument regression pass. An uncached
`go test` passes `internal/grade`, `internal/gradeedition3`, and
`cmd/grade-edition3`; `cmd/grade-edition2` compiles and contains no tests. The
harness regression ensures the default call omits both byte-budget arguments
and the larger call uses only `max_output_bytes`. These are retained behavioral
tests. They do not certify the reporter's Python implementation or
claim a fresh full reconstruction passed. Frozen edition archives are unchanged.

The lesson is that a retained Job output is evidence of what its tool produced,
not necessarily a copy of what the tool inspected. A contract change must reach
the published gate and its default-path fixtures, not just the runtime tests.


### A malformed optional skill must not disable its own repair

While updating the codebook workflow skills, Cadence introduced a malformed
`knowledge-patch` manual: its header omitted `type: loadable` and used
`depends: [coding, visible-reasoning]` instead of the supported whitespace-separated
`depends: coding visible-reasoning`. The author assumed general YAML syntax
rather than validating the actual skill grammar. Catalog discovery parsed every
manual before admitting an ordinary request; one parsing exception escaped that
pass and prevented unrelated conversation. Bill had to use Codex to repair
Ensemble. An editable extension had disabled the interaction needed to repair it.

Codex's correction centralizes catalog reading in `ReadCatalog`. Discovery and
initial activation use the same reader. A malformed or unreadable individual
manual is diagnosed and excluded from the discovered catalog rather than aborting
the whole pass. The parser remains strict: invalid declarations do not acquire
instructions or tools. Previously active skills retain their admitted snapshots,
including their instruction bodies; editing a file does not silently replace an
active manual. Working skills remain discoverable and loadable, allowing an
Agent with appropriate existing grants to inspect and repair the bad file.

This is fault isolation, not permission fallback. Duplicate skill names and
missing required startup dependencies still refuse activation. The repair does
not invent a privileged recovery skill, bypass dependency validation, or grant
file access merely because something failed. Recovery from a broken required
startup skill remains a separate design problem. Nor does saving a corrected
manual prove that its instructions have been activated in a live conversation.

In the next edition, teach this boundary when Chapter 9 first constructs skill
discovery, not as a later rescue patch. Separate strict parsing of one manual
from catalog enumeration, handle individual file failures at that boundary, and
preserve actionable diagnostics without invalidating unrelated entries. Use the
same catalog reader for startup and live discovery so their behavior cannot
drift. Validate authored headers with the actual host grammar before placing
them in the live skills directory; matching two copies of an invalid file is not
validation.

Introduce regression exercises alongside that construction: start an otherwise
valid Agent with a malformed unrelated manual present; introduce a malformed
manual during a live session; verify diagnostics and exclusion of that manual;
load an unrelated working skill; and verify that an already-active manual keeps
its original body. Retain negative checks for required dependencies and duplicate
names rather than weakening them to make recovery appear universal.

The repair and regression tests are committed as `5a477c14`. Cadence verified all
eight focused skill-test groups from the repository root. An initial invocation
from `agent/` failed three existing path-dependent tests because it resolved
`agent/Skills` from the wrong working directory; the corrected invocation passed.
This evidence is not a full application-suite run or a fresh reconstruction, and
Cadence did not install or restart Ensemble. Chapter 9 already contains the
fault-isolation rule; this crossover record preserves the incident, its cause,
and the remaining recovery boundary for the next execution.

The lesson is that editable extensions must fail individually while preserving
unrelated working capabilities. Strict validation and repairability reinforce
each other when the failure boundary is chosen correctly.

## Immediate reload after skill revocation

Bill reported that unloading and reloading a skill did not work. A live cycle
reproduced it with both an instruction-only skill and a tool-bearing skill:
unload reported revoked grants and stopped servers, but immediate reload returned
“Already loaded.” Retained instruction text was being mistaken for live authority.

The repair distinguishes the states throughout the lifecycle. Only nonpending
activations suppress discovery and count as already loaded. Pending dependencies
are prepared again, and pending packages can be rediscovered from their current
files; the old recorded manual stays immutable. A successful `SkillLoaded` event
replaces same-name skill parts in the current projection, preserving other parts
and historical events. This avoids a stale pending snapshot or duplicate manual.

MCP installation revealed a second failure after native grants were restored:
the new client existed but its tool was unknown. Both installation checks queried
the old pending grant state. The SkillManager now consults its owned prepared
activation during synchronous installation and publication, then clears that
context in `finally`. Ordinary dispatch still depends on committed authority.
Failed preparation leaves the skill pending with no client or executable grant;
it does not partially reactivate the package. Prospective tool discovery also
excludes revoked activations so restored capabilities can be announced again.

The retained native regression failed for the intended pending-discovery reason
before the repair. It now exercises actual tool execution after reload, repeated
load idempotence, a single projected manual, and dependency reactivation. The
loopback HTTP regression checks failed preparation without partial authority,
then successful reload and a real remote call, followed by another clean unload.
The final candidate passes eight focused skill checks, three HTTP MCP checks,
and nine separate MCP process/package checks. The final full native suite also
passed: 407 checks, zero failures, with a clean process exit. No installation or
host restart was done, and live acceptance of the repaired application remains
separate.

The construction rules are integrated into Chapters 9 and 11: immutable text,
current discovery, and executable authority are related but distinct. Compaction
is not a prerequisite for reactivating a deliberately revoked skill.

## Loading an active skill now restarts it

After the immediate-reload repair, Bill observed that models still forgot the
separate unload step. He requested that `load_skill` perform it automatically.
This intentionally supersedes the earlier active-load idempotence contract;
it is not another failure of pending-load detection.

The load control now delegates an active nonprimary skill to a small restart
operation: execute the existing unload path, await joined server teardown, check
cancellation, then execute the normal load path. Reusing those operations keeps
revocation, rediscovery, dependency resolution, and transactional activation in
one implementation. Independently active dependencies remain untouched. Primary
skills retain their existing unload protection. If preparation fails after
teardown, the selected skill remains pending/unloaded with no old client or grant;
there is no silent rollback to the old server. Remote effects already accepted
cannot be undone by unloading. The public tool description and Chapters 9 and 11
now teach these consequences.

The retained native test failed on the old no-op behavior, then passed after the
change. Tests require a fresh activation with one current manual, preserved
independent dependencies, and primary protection. The loopback HTTP test requires
a distinct replacement client and actual tool execution, then deliberately changes
the package to force an active-restart failure and verifies no surviving authority
or client before recovery. The clean build has zero warnings or errors. All
407 full native checks, three focused HTTP checks, and nine separate process/package
checks passed. Additional dependency-preservation assertions were added after the
full run started; the final eight-check focused skill suite passed with those
assertions, without further runtime changes. No installation, restart, or live
acceptance is implied by these source tests.


## Frontier model catalog refresh

Bill requested the latest OpenAI and Gemini frontier choices. Official model
pages identify GPT-6.3 Astra (`gpt-6.3-astra`) and Gemini 4 Carbon
(`gemini-4-carbon`). Google's migration guide describes Carbon as Argon's
replacement without request-schema changes, while warning of potentially greater
thinking-token use. This refresh therefore changes recommendations and capability
metadata, not reasoning defaults, output limits or existing Agent selections.
Anthropic's newer models were checked but not added to this scoped refresh.

The cause of the stale picker was its deliberately curated list; recommendations
are not dynamically discovered. A second exact table supplies protocol and media
capabilities. Both must be updated together: without an Astra 6.3 record, the new
ID lacked its Responses-only restriction. Retained model-selection regressions
failed before the records were added, then all six focused checks passed. The
GUI header fixture now expects the new IDs rather than rejecting Carbon by name.
Older exact capability records remain usable, and unknown models remain
conservative. Chapter 28 teaches this catalog/state boundary.

The final offline build and full native suite passed (408 checks, zero failures).
The static GUI header fixture did not pass: the transcript intercepted pointer
events while the fixture hovered the Create Agent button. The unchanged HEAD
fixture reproduced the same timeout against the same GUI assets. Catalog
assertions precede that hover, but this is not full GUI certification; no layout
repair or weakening of the hover assertion was included.

Sources: https://developers.openai.com/api/docs/models/gpt-6.3-astra,
https://aistudio.google.com/docs/models/gemini-4-carbon, and
https://aistudio.google.com/docs/whats-new-gemini-4-carbon. These documentation
checks are not live inference or account-entitlement tests. No installation,
restart, paid inference, or automatic Agent-model migration was performed for
this refresh. The separately investigated Gemini application failure remains
unreproduced; adding Carbon is not evidence that it is repaired. The earlier
Opus/Gemini streaming correction and provider-loopback tests remain separate
from this catalog refresh, and Opus thinking-policy work is still unresolved.

### New Anthropic capabilities and empty tool arguments

**Problem and cause.** New Anthropic generations require an explicit ephemera
boundary; treating unknown models as compatible silently retained automatic
result stubbing. A real Opus 5.5 Agent probe additionally streamed introductory
text but failed with `JsonReaderException` before executing its empty-argument
tool. Synthetic wire capture showed valid `input: {}` followed by an empty
`partial_json` delta. The parser incorrectly treated the empty accumulator as a
JSON document.

**Correction.** Normalize ephemera capability using the actual wire identity,
fail closed for newer/unknown Claude models, reject concrete ephemera producers
before effects, and disable automatic result stubbing. Rendering and completion
checks provide backstops. This is deliberately not a general context-immutability
rule: skills, handoffs, manual clearing, goals and memory handling remain normal.
The parser preserves initial input when no argument characters arrive, while
still parsing and rejecting malformed nonempty JSON. New exact Anthropic picker
entries expose only verified text streaming and no ephemera.

A focused model-domain regression exposed a separate lifecycle edge: calling the
validating `Configuration()` accessor from History-stub cleanup threw after the
selected Model had been destroyed. The commit guard instead reads the Agent's
mailbox-owned immutable configuration projection. It still sees selection changes
but does not require a live inference relationship during local History cleanup.
The existing model-loss test failed before this correction and passed afterward.

**Checks and limits.** The final candidate passed all 410 native checks after the
cleanup correction. Focused groups also passed: six model-selection, eight model-domain,
twelve transport, five ephemera/parser and two retention checks. The empty-delta
fixture failed before the parser repair and passed afterward. Narrow capability tests cover direct input/render refusal,
automatic snapshot refusal before external execution, normal handoff continuation,
manual clearing, and full-result retention across ordinary turns and restore.
Six bounded live configured-Agent probes verified streamed replies and exactly
one harmless local tool continuation for Fable 5.2, Opus/Sonnet/Haiku 5.5,
GPT-6.3 Astra and Gemini 4 Carbon. Dedicated late-switch snapshot and staged-cut
race coverage remains a limitation. No media support is inferred. The earlier
Gemini in-app report remains unreproduced; visible Anthropic thinking-summary
policy is separate and unchanged. These are source and test results, not an
installation, restart or live GUI acceptance.

**Catalog availability correction.** Bill observed that GPT-6 Astra had disappeared
from the picker. Replacing its recommendation with Astra 6.3 also removed its
built-in offering because GUI registration consumes that list. The capability row
remaining in source preserved recognition, not picker availability. Both versions
are now explicit recommendations, with Astra 6.3 first; the ordered selection
regression requires both. Bill reported that Codex corrected minor Agent-restart
blockers and that the application now looks good; this is human feedback, not a
claim that the earlier automated run covered those subsequent corrections.

### Pricing the request rather than the session

The new picker entries lacked rates and the four Claude entries lacked context
sizes. A flat price lookup also lost information: two short requests could cross
a long-prompt threshold in aggregate. The first rate-table check passed but an
Opus loopback still had no estimate. The parser read a top-level field instead
of `usage.service_tier`; Gemini streaming also discarded `serviceTier`.
Responses counted cache writes as ordinary input. A missing or inconsistent
retention breakdown does not tell us which write price to use.

Chapters 15 and 28 now distinguish advertised limits from output policy and
per-request rate selection from the later summation. Preserve the price band
on each meter row, retain the verified longer-write subset and never store a
running dollar balance. The pricing, Responses and memory-accounting regressions
cover thresholds, provider stream metadata, mixed lifetimes, missing evidence,
auxiliary imports and old receipts. These are local checks against published
standard rates, not confirmation of account charges, live tiers or GUI acceptance.

## Recovering from refused exact edits

Cadence's mismatched indentation was correctly refused. The problem was the
cost of recovering: the old result distinguished missing from repeated text
but didn't locate either. The dispatcher regression first failed because the
refusal had no candidate lines. Chapter 3 now separates bounded, read-authorized
suggestions from exact matching. Shared lines can be misleading or absent;
no candidate grants permission to write.

Scripts doing several guarded changes also need one original snapshot. The
native batch plans exact sites before mutation, reports all rejected guards
and checks overlapping ranges. Dispatcher tests compare bytes after refusal,
including two overlapping matches in `aaa`, and check original coordinates,
adjacency, deletion and evidence with and without a reader. The guarantee is
all-or-none guard validation for one file, not recovery after a failed write.

## The stale enabled-tools list

After unloading `work-products`, the native `offer_work_product` declaration
was gone but loading `code-tools` advertised it in prose. The authority test
already checked declarations and denied execution; it failed when we checked
the generated list too. One activation path included pending grants. Even
with that corrected, replaying frozen instructions could repeat a stale list.

Chapters 9 and 14 separate recorded substitutions from their current display.
Keep the manual, mark pending status and project the generated ranges only.
Tests exercise load, unload, later activation, repeated lists, shared grants,
ordinary bullets, frozen requests and restored snapshots across providers.
Older saves lack ranges: recognize the shipped `Enabled tools:` bullet format
as a compatibility heuristic, not arbitrary custom headings. Old examples or
past dialogue can still name a revoked tool; neither grants permission.

## A silent provider stream after sleep

An Agent kept accepting hints hours after its provider stream stopped during
a tool argument. No completed call followed. Sleep preceded the observation;
the logs did not establish whether the network or the provider stalled.
The reader could wait indefinitely without EOF or an explicit interrupt.

Chapter 6 now bounds each pending SSE body read instead of imposing a limit
on the whole turn. A loopback Responses peer held the connection open after
partial arguments. Before the fix the test had to cancel the read itself.
With a short test deadline the exchange instead returned a provider failure
without a callable result. Separate cases preserve caller cancellation and
allow one line to take longer than the limit while bytes keep arriving.
This reproduces silence, not a physical laptop sleep or a particular network
failure. A timer cannot run while the machine is suspended.

## The cache missed a whole manual

An unchanged Codex Astra 6.3 conversation still missed 17,169 tokens per
turn. Removing tool shortening didn't help. Moving the same filler to user
text isolated the placement effect but gave it the wrong authority. Chapter
24 §24.5 now builds a developer prefix, leaving temporary guidance outside
it. The previous-input shortfall fell to three tokens on unchanged turns.
Explicit marker probes failed with HTTP 400. CP24 checks placement and
replay offline; only the live synthetic runs measured reuse. Neither proves
what the service stores internally.

A confined student starting with the pre-change library passed all ten CP24
cases on the first run. Two offerings with the same wire name but different
capabilities caught a model-name shortcut in a deliberately faulty copy.
The trial covered this increment, not a reconstruction of the whole book.
