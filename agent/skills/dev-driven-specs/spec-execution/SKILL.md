---
name: spec-execution
description: Execute one chapter, a chapter range, or an entire development-driven specification using visible independent graders and retained regressions.
type: loadable
depends: coding visible-reasoning
---

# Execute the specification

Explicitly load [coding](../coding/SKILL.md) and
`visible-reasoning` unless already active. Do not
assume dependency metadata activates them. If loading is unavailable, ask the human
to add their bodies to persistent instructions; reading once is not activation.

You are the implementation builder for the assigned execution. Keep your work and
understanding across chapters; do not create a fresh builder or orchestration
process for each chapter. Follow the agreed scope and keep the human/orchestrator
informed about consequential choices, failures, and evidence.

## Establish scope and access

Agree on the specification version, chapter/range, starting code, solution workspace,
grader entry points, resources, and authority. Preserve the previous implementation
and unrelated work. Before re-execution, read the crossover teaching and ensure its
accepted lessons are incorporated into the relevant construction requirements;
ask about missing or conflicting corrections rather than inventing a redesign.

You may inspect grader source, flags, fixtures, input snippets, expected outputs,
and comparison rules. You may read your own solution and authorized prerequisite
code. You must not inspect existing target solutions or private solution/repair
history. Test data is not a reference solution. A separate directory alone is not
an access sandbox; respect read-only grader and solution boundaries.

The orchestrator may consult an existing solution for clarification, but that does
not authorize you to inspect it or receive a replacement implementation. Ask the
orchestrator questions whenever requirements, diagnostics, or test expectations
are unclear. Record assistance accurately.

## Build the real increment

Read the chapter in full, including plain-language teaching and exercises. Inspect
your permitted earlier implementation and extend it, rather than build a parallel
fixture-shaped system. You own solution-code changes. The orchestrator edits
teaching and grader code/fixtures, not your implementation; ask for clarification
rather than a patch from a hidden target solution.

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
when its requirements are met. Routine progress reports do not require a stop.
A separate-context [code reviewer](../codebook-code-reviewer/SKILL.md) may be called
once when useful and authorized; incorporate feedback without a reviewer loop.
Ask when ambiguity, a design/scope change, missing authority, or resource limits
require a decision. A new attempt does not reset budgets or permissions.

An explicitly authorized older-solution comparison belongs to the orchestrator.
The orchestrator can turn accepted ideas into revised chapters and graders and
request a new execution within the human's authority. Do not copy the old solution
or silently blend its code into your independent result.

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

Before another book execution, incorporate those lessons into the appropriate
construction chapters, exercises, and graders. Preserve a useful experience record,
but do not leave the next builder to reverse-engineer a patch list. Human acceptance
and installation remain separate decisions. During orchestrated execution, you
remain the implementation editor; the orchestrator does not patch your solution.
