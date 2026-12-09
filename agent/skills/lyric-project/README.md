# Lyric execution skills

Choose the role; do not load an authoring campaign merely to execute the book:

- **Builder:** activate `lyric-spec-execution`, `lyric-coding`, and
  `lyric-visible-reasoning`.
- **Orchestrator:** activate `lyric-orchestration`, `lyric-coding`, and
  `lyric-visible-reasoning`.

Keep these full bodies as persistent instructions. Explicitly load dependencies;
on hosts without activation, supply the selected role and dependency bodies in
persistent instructions. Reading a file once is not activation. Supply the canonical
public cheat sheet at `docs/lyric-cheat-sheet.md`; no private author records are
builder prerequisites.

Use one persistent builder and candidate across the authorized chapters. The
orchestrator helps it succeed at the existing requirements. Neither role adds
requirements, prerequisites or acceptance gates without Bill's prior agreement.
Feedback and optional diagnostics do not silently become mandatory retained tests.

This is **reference-assisted construction of the self-hosted compiler**, not proof
of blind book execution. The coder may read the supplied C# implementation. Use it
for behavior, algorithms and rationale, not as a mandate for mechanical translation.
Report reference use accurately; it is intended assistance, not a failed trial.

Bill chose **no agent sandboxes**. All participating agents work without agent
sandbox confinement; a separate candidate directory organizes work but is not an
access-control boundary. The coder owns candidate edits and must not modify the C#
reference, bootstrap or graders. Those are instruction boundaries. Unrelated private
data and credentials remain outside the assignment. No agents are launched by this
agreement.

Ensemble recursively discovers SKILL.md files under its host-selected directory
(`--skills-dir`); it does not automatically scan the workspace. The operator must
include this directory in the host catalog. Replacing the configured root may hide
other skills, so do not change it silently. These files are not installed or
live-load tested. Discovery grants no tools or filesystem authority: supply the
assignment's file/process permissions separately. No execution launch is implied.

Per-chapter language/reference feedback is advisory, not a new pass criterion.
The builder owns candidate code; Bill and the maintainer decide bootstrap changes.
Record actual accepted repairs and their evidence in `book/chapter-34.md`.

## Provenance

Forked from waywardgeek/dev-driven-specs revision
`3323fc1ed80ad7e729feac022ceac76d2ac6d83a`: spec-execution, coding and visible-reasoning.
The original Apache 2.0 license is retained in LICENSE. Changes use distinctive names,
add the cheat-sheet/feedback/bootstrap agreement and adapt C# mapping to Lyric.
The shared language reference stays outside the skill folder to avoid divergent
human and agent copies. These skills add no language features or student gates.

`lyric-orchestration` is project-specific guidance encoding Bill's agreed execution
roles and scope boundary, not a fork of an additional upstream authoring workflow.
It uses the same local coding and visible-reasoning dependencies and is distributed
under the accompanying Apache 2.0 license.
