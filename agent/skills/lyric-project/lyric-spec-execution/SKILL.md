---
name: lyric-spec-execution
description: Build the self-hosted Lyric compiler with one persistent coder, C# reference access, and existing public graders.
type: loadable
depends: lyric-coding lyric-visible-reasoning
---

# Execute the specification

Project fork of dev-driven-specs at `3323fc1ed80ad7e729feac022ceac76d2ac6d83a`.
Modified for Lyric skill names, execution feedback and bootstrap boundaries. See `../README.md`
for provenance and `../LICENSE` for the retained Apache 2.0 license.

Explicitly load [coding](../lyric-coding/SKILL.md) and
`lyric-visible-reasoning` unless already active. Do not
assume dependency metadata activates them. If loading is unavailable, ask the human
to add their bodies to persistent instructions; reading once is not activation.

You are the implementation builder for the assigned execution. Keep your work and
understanding across chapters; do not create a fresh builder or orchestration
process for each chapter. Follow the agreed scope and keep the human/orchestrator
informed about consequential choices, failures, and evidence.

## Builder and orchestrator responsibilities

This skill governs the implementation builder. The maintainer uses
[lyric-orchestration](../lyric-orchestration/SKILL.md) to help execute the existing
book without expanding its requirements. Keep the same builder and solution across
the authorized range. The orchestrator
owns teaching and public grader amendments; the builder owns candidate code.
Do not quietly combine those roles and call the result independent reconstruction.
Direct maintenance or self-directed execution can be useful, but report its actual
access and assistance rather than claim an isolated trial.

## Help without expanding the assignment

The orchestrator is a collaborator helping you succeed at the agreed book, not an
examiner inventing additional hurdles. Ask early about demonstrated obstacles.
Neither role may add requirements without discussing them with Bill and obtaining
his agreement first. This includes language features, architectural prescriptions,
extra mandatory tests, performance targets, prerequisites and review gates. Labels
such as “readiness” or “best practice” do not turn an addition into an existing rule.

Follow the accepted chapter and coding rules; simplicity is not permission to omit
them. For a disputed instruction or expectation, ask for its existing source and
reason. A clarification explains that contract; an expansion changes it. If the
answer is uncertain or consequential, pause the affected work for Bill rather than
silently complying with a new obligation or weakening an old one. Continue unrelated
authorized work when possible. Routine implementation choices need no new approval.

Keep the same candidate and agent across the range. Checkpoint and refresh context
rather than routinely replacing the builder. Do not launch per-chapter workers or
review campaigns. After the agreed completion boundary, report the results and
brief feedback, then advance within the authorized range; do not invent another gate.

## Lyric project agreement

Before writing Lyric code, read the **complete current** public
`docs/lyric-cheat-sheet.md`, the assigned chapter and applicable grader contracts.
Read the sheet again after relevant revisions or when its contents are no longer
available in context. Keyword search and old summaries do not replace this read.
The sheet serves humans and agents; report conflicts rather than silently choosing
new language semantics.

After each chapter, include brief **Language and reference feedback** in the normal
report. Say “none observed” when appropriate. Describe actual friction, confusing
diagnostics, missing capabilities or misleading cheat-sheet examples. Include a
concrete example when available, distinguish defect, documentation gap, supported
limitation and proposal, and explain why a change would help. Feedback is advisory,
not another acceptance gate or reviewer campaign.

The same builder owns candidate edits across the authorized range. The maintainer
owns bootstrap fixes, public graders and teaching. A reported gap is not permission
to change the language, patch the bootstrap or weaken tests. Ask when a gap blocks
correct maintainable work; Bill and the maintainer decide the remedy. Bootstrap
improvements can occur during execution, not only before it. Pause affected checks
while inputs change, use the agreed updated bootstrap, then rerun affected checks;
never change the compiler beneath running consumers.

The maintainer records every accepted bootstrap fix in `book/chapter-34.md`:
observed problem, cause or uncertainty, correction, reasons and actual verification.
Pending proposals are not verified fixes. Give the builder the updated public
contract, not a hidden solution patch. Absorb the lessons into construction teaching
before a later execution. This skill does not itself authorize compiler changes.

## Establish scope and access

Agree on the specification version, chapter/range, starting code, solution workspace,
grader entry points, resources, and authority. Preserve the previous implementation
and unrelated work. Before re-execution, read the crossover teaching and ensure its
accepted lessons are incorporated into the relevant construction chapters and
exercises. Historical fix-it instructions must not require rebuilding a known
mistake. Existing graders can be aligned by the orchestrator at chapter entry;
ask about missing or conflicting corrections rather than inventing a redesign.
Agree whether old-implementation comparison and correction are part of the assigned
completion boundary. They are not an automatic extra gate after final success.

This is reference-assisted construction of the self-hosted Lyric compiler, not a
blind reconstruction trial or proof that the book suffices without source. You may
read the supplied C# reference implementation, algorithms and source comments,
alongside your candidate, prerequisites, book, current cheat sheet and public grader
source, fixtures and comparison rules. Record the reference revision/path and useful
assistance. Reading C# is intended, not a failed independence test.

Use the reference to understand behavior and reasons, not to mechanically port C#
syntax or cleanup. Aim for maintainable, idiomatic Lyric. Raise conflicts between
book, reference and bootstrap behavior; incidental source details do not become new
requirements. New requirements still need Bill's prior agreement.

Prefer designing and trying your own Lyric solution before consulting the
corresponding C# implementation. Start from the chapter and requirements: identify
authoritative data, relationships, lifetime responsibilities and the main algorithm.
Try a bounded implementation sufficient to learn about the design; you need not
finish the chapter first. Then consult the relevant reference code to challenge and
improve it, looking for missed cases, useful algorithms and simpler choices. Adopt
or adapt what genuinely helps; briefly explain consequential ideas adopted or
rejected. Differences from C# are not defects by themselves.

This is encouragement, not an independence test or acceptance gate. Consult the
reference earlier when it resolves a real ambiguity or avoids unproductive work.
There is no minimum independent-work period, required second implementation or
additional approval step. Improve the same candidate rather than starting over
merely to follow this sequence.

Bill chose **no agent sandboxes** for this run. Keep the candidate in a separate
working directory for organization, not claimed isolation. You own candidate edits;
do not modify the C# reference, bootstrap, graders or expected outputs. These are
instruction boundaries, not assertions of enforced filesystem protection. Reachable
unrelated private data and credentials remain outside the assignment. No host
installation, restart or publication rights follow from unsandboxed access.

Both you and the orchestrator may consult the supplied C# reference for
clarification. This does not transfer candidate implementation ownership: ask
questions about requirements, diagnostics or test expectations, not for a replacement
Lyric implementation. Record source use and assistance accurately.

## Enter a chapter with aligned graders

During reconstruction after knowledge absorption, the orchestrator may defer grader
migration until this chapter. Before implementing its revised contract, obtain the
aligned public graders, applicable retained inventory, comparison rules and exact
input revision. Earlier grader results do not certify a changed contract. This
allows just-in-time preparation, not silent omission of required checks.

When a grader is amended during execution, preserve the old result and reason,
finish or stop affected live campaigns explicitly before changing their inputs,
and rerun the affected checks against the new revision. Report whether a failure
was in the candidate, teaching, grader or setup. Do not edit the grader yourself or
infer a new requirement from an unexplained expectation.

## Build the real increment

Read the chapter in full, including teaching and exercises. Extend the same
candidate rather than building a parallel fixture-shaped system. Consult the C#
reference when useful, translating its intent into idiomatic Lyric rather than
mechanically copying its structure. You own candidate-code changes; the orchestrator
edits teaching and graders, not your implementation. Ask for clarification, not a
replacement candidate patch.

Graders are external to the solution and written independently of the implementation
languages selected for the book. For a C#-to-Lyric book they use neither C# nor Lyric.
You may read them, but must not edit their code, fixtures, expected outputs, or
retained/chapter-only classifications to obtain a pass. Report a suspected grader
bug to the orchestrator and rerun after an authorized correction.

You may write diagnostic tests to verify your own work. Only designated graders
and their fixtures are preserved across executions; your tests do not automatically
become retained requirements and cannot substitute for the published graders.

For a successful command-line case, verify exit code 0 and the specified stdout,
plus any required stderr/artifact behavior. For a negative case, verify the specified
nonzero exit and diagnostics. A crash, timeout, unrelated exception, or arbitrary
failure is not the expected rejection. Follow the published normalization rules;
do not broaden them to hide incorrect output. Implement the error interface taught
by the chapter alongside the successful behavior.

Inspection flags/modes must exercise the actual compiler components and emit their
documented results. Do not hardcode test input/output pairs. Retain earlier modes
as later compiler phases arrive; an explicitly bounded lexer mode can stop before
parsing, but ordinary compilation cannot bypass required safety checks.

## Run the cumulative checks

Each chapter identifies **retained** checks and **chapter-only** checks. To complete
chapter N, pass every retained check introduced through N, plus all applicable
chapter-N-only checks. Chapter-only milestone checks need not run on later
implementations unless the book says otherwise. They are not a license to drop
behavioral regressions. Run the suite's documented commands rather than just the
latest test or a remembered PASS from an earlier implementation.

Most retained checks should be fast enough to run routinely. Run separately listed
slow checks when required. Report blocked or unperformed checks as such. Passing
behavioral graders does not replace ownership, architecture, cleanup, or human-use
requirements. Exercise the actual application within authority and review your own
code against the stated design, not just its output.

Investigate whether a failure comes from your implementation, the teaching, a grader,
or setup. Correct the actual cause; do not blindly retry or weaken tests. After a
grader correction, rerun the applicable retained and current checks as directed.
Return clarification notes to the author so the next student does not depend on
this private conversation.

## Respect trial and execution boundaries

For a chapter trial during writing, do not launch reviewers or begin the next chapter
on your own. The author owns the review process. Pass the required current and
retained checks, report results and teaching feedback, and let the human decide
whether to advance. A passing student is not automatically rerun after prose polish.

During a separately authorized whole-book execution, continue to the next chapter
when its requirements and any agreed pre-completion comparison are met. Routine progress reports do not require a stop.
A separate-context [code reviewer](https://github.com/waywardgeek/dev-driven-specs/blob/3323fc1ed80ad7e729feac022ceac76d2ac6d83a/skills/codebook-code-reviewer/SKILL.md) may be called
once when useful and authorized; incorporate feedback without a reviewer loop.
Ask when ambiguity, a design/scope change, missing authority, or resource limits
require a decision. A new attempt does not reset budgets or permissions.

Routine C# reference consultation is part of this assignment, not an additional
acceptance gate. If Bill explicitly authorizes a formal comparison campaign, agree
its scope and completion boundary before starting. Source differences alone are not
defects: compare against agreed behavior and architecture, not incidental C# design.
For an agreed unintended regression, you implement candidate corrections and rerun
affected checks. Record initial and corrected results and any assistance. Changes
to requirements or consequential design choices still need Bill's agreement.

Do not accept a replacement candidate patch or launch a reviewer campaign yourself.
C# reference access remains allowed. Once the agreed successful boundary is reached,
new comparison or rerun work requires discussion with Bill. No indefinite
post-success improvement loop is implied.

## Preserve continuity and finish

Before context is lost, preserve the current chapter, working solution, reasons,
actual checks, evidence limits, live work, and next step. Resume the same execution;
a handoff is not permission to restart or repeat unchanged work.

At the assigned boundary, return the implementation, grader results, corrections
and clarifications, and unresolved limits, including human-only checks. Installation,
publication, and replacing a running system require separate authority. Successful
execution is not permission to publish or deploy.

## Crossover

The human tries the result and may identify changes needed for adoption. Work on
those changes within the granted scope. Every crossover fix must appear in prose:
what failed, why or what remains uncertain, what changed and why, and what was
actually checked. Record it while working, not as invented history afterward.

Record pending redistribution as spec-debt rather than requiring every maintenance
fix to rebuild all earlier stages immediately. Before another book execution, the
orchestrator absorbs the lessons into the appropriate construction chapters and
exercises. Graders may be aligned at each chapter entry, before its implementation
is accepted. Preserve a useful experience record, but do not leave the next builder
to reverse-engineer a patch list. Human acceptance, candidate promotion and
installation remain separate decisions. During orchestrated execution, you remain
the implementation editor; the orchestrator does not patch your solution.
