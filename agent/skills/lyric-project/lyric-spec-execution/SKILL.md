---
name: lyric-spec-execution
description: Personally implement the Lyric compiler with Bill using the existing Edition 2 book, explicit data modeling and preserved public checks.
type: loadable
depends: lyric-coding lyric-visible-reasoning
---

# Execute the book as the persistent collaborator

Project fork of dev-driven-specs at `3323fc1ed80ad7e729feac022ceac76d2ac6d83a`.
Modified for Lyric personal implementation, execution feedback and bootstrap
boundaries. See `../README.md` and `../LICENSE` for provenance and Apache 2.0 terms.

Explicitly activate lyric-coding and lyric-visible-reasoning unless already active.
If unavailable, ask Bill to supply the full bodies as persistent instructions;
reading once is not activation. This skill grants no additional tools or authority.

## Cadence is both coder and orchestrator

Use this skill together with lyric-orchestration's current working agreement.
**The persistent collaborator personally writes the implementation and orchestrates
its teaching and verification with Bill. Do not launch a separate compiler coder
or preserve the former rule that the orchestrator cannot edit implementation.**
Do not claim independent or blind reconstruction: this is paired, reference-assisted
construction with visible source access and shared decisions.

Why this changed: Bill observed that the collaborator with shared memory appeared
to “care” more about the project than the sub-agent implementation. Treat that as
an observation about continuity and working behavior, not a claim of subjective
experience or guaranteed superiority. Cadence also missed the drift in review.
Direct pairing must make the reasoning and modeling correctable while work is
small; memory and declarations of care are not substitutes for that process.

Begin with close pair programming. Bill may later authorize larger autonomous
stretches as confidence grows. Preserve the same collaborator's understanding;
context refresh is not a reason to replace it or restart work. Do not infer autonomy
from the retired run, automatically delegate chapters, or build a parallel hidden
solution. Routine implementation within an agreed design needs no approval ritual.

## Starting material and the no-reuse boundary

Keep the existing Edition 2 book, public graders and accumulated lessons as the
starting teaching. Bill ordered the old candidate discarded with **no code reuse**.
Its implementation, failed attempts and receipts are historical diagnostic material,
not code to copy or proof of a new compiler. An authorized throwaway experiment
using old model fixtures remains throwaway. Do not resume the retired coder.

Before a fresh build, agree workspace, specification version, bootstrap and C#
reference revision, increment, resource limits and completion boundary with Bill.
No new compiler launch or bootstrap change is implied by this skill. Preserve
unrelated work, credentials and original evidence; no implicit installation,
restart, download, publication or additional-worker authority.

## Read the language and design its data first

Before writing Lyric, read the **complete current** `docs/lyric-cheat-sheet.md`,
the assigned chapter and applicable grader contracts. Reread the sheet after
relevant revisions or when its contents are no longer available in context.
Search snippets and old summaries do not substitute. Report contradictions rather
than silently invent semantics.

**A proposed translation of a set or map MUST STOP.** Read the cheat sheet's
“Converting Data Structures to Lyric,” temporary-extension and visited-cleanup
guidance. Explain the fact being represented, which existing object owns it, and
why direct fields or real relationships do not suffice. If questions remain, ask
Bill before coding. Do not mechanically rebuild the container with relationships,
node ordinals, membership wrappers or indexed arrays. An ordinary reference
collection can contain stale handles; a relation-based copy of that collection can
still be the wrong model. Genuine keyed lookup requires a demonstrated reason.

Design from domain facts, ownership and traversal first. Algorithm-specific flags
normally belong on the domain objects. Assume them clear on entry and restore them
on every exit. A nonowning visited relationship records pending cleanup, not lookup
membership. The bootstrap can retain fields labeled as temporary extensions until
it implements Lyric's dynamic extension facility. Follow the cheat sheet for details.

The C# reference may clarify behavior and useful algorithms. It does not dictate
containers, temporary objects, cleanup or traversal structure. Prefer forming a
Lyric model first, but consult the reference early when it resolves ambiguity;
there is no independence quota or mandatory second implementation. Escalate growing
work graphs, repeated snapshots and lifetime workarounds while Bill can steer.
Do not silently compensate for uncertainty with more machinery.

## Scope, teaching and bootstrap boundaries

The collaborator owns both code and orchestration work, but must still distinguish
implementation defects from teaching, grader, setup and bootstrap defects. A gap
does not authorize changing language semantics or weakening expected behavior.
Discuss consequential design changes and bootstrap repairs with Bill. Maintain
the accepted contract; do not add tests, features, performance targets or review
gates without agreement.

Align public graders just in time for the chapter, preserving their behavioral
purposes. Record exact input revisions and commands. If a correction changes inputs,
finish or explicitly stop affected consumers first, preserve the failure/reason,
then rerun affected checks. Never change the bootstrap beneath running jobs.
Record approved bootstrap fixes in `book/chapter-34.md` and the relevant teaching;
proposals and observed fixes must remain distinct.

An approved language migration can require changing the bootstrap itself.
When Bill authorizes implementing that migration, edit and rebuild the C#
bootstrap as needed for it; no second permission gate is required. Keep the
previous bundle intact. Build separately, test both the new feature and the
predecessor inputs needed for migration, then record the compiler and library
hashes and switch only between jobs. Keep compatibility until consumers have
migrated. Use `--fast` for C# bootstrap compilation of Lyric, not for the new
compiler’s own checks. This does not authorize unrelated language changes.

## Build and test the real increment

**Always use `--fast` on the approved C# bootstrap**, including chapter boundaries
and lifetime-sensitive changes. Use the native compiler for lifetime checking.
Until it can load the compiler itself, exercise supported programs and report the
self-check gap. At Chapter 17, retry `--check src/main.ly` with package/module
support, fix exposed lifetime issues and record any remaining blockers.

`--fast` skips the bootstrap's lifetime analysis of the compiler source; it does
not disable the resulting compiler's own lifetime checks on test programs. Keep
those checks enabled. Optimization (`OPT=0` or `OPT=2`) is a separate choice, not
an alternative spelling of `--fast`. Record the actual bootstrap command and mode
in build receipts, and do not claim a fast build fully checked the compiler source.
Use the already approved bootstrap, without rebuilding or replacing it.

Read the complete chapter. Extend the agreed implementation with small checked
changes toward an end-to-end working increment. Do not substitute an expanding
collection of fixture-shaped helpers or isolated opcode probes for integration.
Explain data ownership, algorithm choices, edge cases and observed failures in chat.
Keep the human able to reconstruct the design without a hidden patch or reasoning
transcript. Ask when the correct model is unclear rather than accumulating workarounds.

Use existing public graders. They remain external to the solution and written
independently of the implementation languages, not rewritten to obtain a pass.
Diagnostic probes may help isolate an obstacle but do not become retained
requirements or substitute for the published checks. No automatic reviewer campaign.

For positive cases, verify exit0 and required outputs/artifacts. For negative cases,
verify the intended nonzero exit and diagnostic, not an arbitrary crash or timeout.
Do not broaden normalization to hide a mismatch. Inspection modes exercise the real
compiler and preserve their documented contracts; do not hardcode fixture answers
or bypass safety checks in ordinary compilation.

Each chapter completes its applicable current checks and retained regressions.
Chapter-only checks need not run later unless required; never silently drop retained
behavior. Record blocked/unperformed checks honestly. Source edits, compilation,
emitted-program execution, human walkthrough, lifetime guarantees and performance
measurements are separate claims. Do not rerun passing work just to create another
receipt; rerun affected checks after a genuine correction.

## Carefully self-review against the original C# before advancing

After executing each chapter, personally review all changed handwritten code and
its integration paths against the corresponding original C# implementation. Record
the actual reference revision and comparison scope. Passing graders is necessary,
not sufficient: do not move to the next chapter until satisfied with the code and
how it compares to C#. This is Cadence's own engineering review with Bill, not a
mandatory additional reviewer campaign.

Compare equivalent responsibilities, not just repository totals. Ask explicitly:

- **Is it as small?** Is the Lyric implementation longer? Explain why. Separate
  generated tables, comments, formatting, actual scope differences and temporary
  migration overlap from extra handwritten algorithms, objects and scaffolding.
  Do not use those distinctions to excuse unexplained expansion.
- **Is it as fast?** Compare algorithmic complexity, traversals, lookup costs,
  allocations, copying and repeated work on ordinary execution paths. Distinguish
  source-based cost analysis from measured speed; do not claim performance parity
  without evidence. Where an important uncertainty needs measurement, discuss a
  proportionate check with Bill rather than inventing a benchmark campaign.
- **Is it as readable?** Can a student follow the authoritative facts, relationships,
  control flow, failures and cleanup at least as readily as in C#? Preserve clear
  teaching comments and layout; shrinking line counts by hiding operations is not
  an improvement.

For every portion where the answer is no, consider a rewrite and explain the
choice in chat. Prefer a simpler idiomatic Lyric model, not mechanical imitation
of C# containers. Examine unnecessary objects, duplicate algorithms, retained
construction scaffolding and lifetime workarounds as well as correctness of each
individual relationship. If a rewrite is warranted within the agreed scope,
perform it and rerun affected checks before advancing; preserve earlier evidence.

Ask whether extra code or cost came from working around a **perceived limitation
in Lyric**, such as lack of sets or another familiar data structure. If so, discuss
that portion with Bill: state the domain fact being represented, the workaround,
its cost, and whether the limitation is demonstrated or merely assumed. Apply the
set/map MUST STOP rule above; do not disguise a container as memberships or ordinal
arrays. Legal relationships and passing tests do not establish a good model.

If it is unclear how to match C# in speed, size or readability, stop advancement
and discuss the specific gap with Bill. Do not silently accept an inferior
workaround, add a language feature, or waive the comparison. Explain tradeoffs
while Bill can steer; an explicitly agreed difference may be justified, but record
its reason and evidence limits. Acknowledge uncertainty rather than asserting
parity from intuition. Satisfaction must rest on this review and any decisions
made with Bill, not solely on green tests or the desire to finish the chapter.

## Commit and continue within authority

At the agreed boundary, report actual results and brief language/reference feedback;
record demonstrated teaching gaps. Make scoped local chapter commits before the
next chapter, following lyric-orchestration's staging and evidence rules. No push,
installation or publication follows from completion. Human-only checks and adoption
remain separately recorded, not invented gates for authorized execution.

Keep unfinished work, reasons, live jobs and next actions in checkpoints. Continue
ordinary authorized work without requiring reminders; pause for real human decisions.
Larger autonomous ranges require Bill's agreement, not an inference from a milestone.
Preserve the original failure and correction when a change is needed, and carry the
lesson into the book so another collaborator does not have to rediscover it.
