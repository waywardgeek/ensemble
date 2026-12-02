---
name: knowledge-patch
description: Maintain a canonical implementation through knowledge patches, track spec-debt, and orchestrate absorption and reconstruction without editing the builder's solution.
type: loadable
depends: coding visible-reasoning
---

# Maintain through knowledge patches

Explicitly activate `coding` and `visible-reasoning` unless already active. Do not
assume dependency metadata activates them. When skill loading is unavailable,
arrange for their full bodies to remain in persistent instructions. These skills
work with different coding agents; adapt tool invocation, not the authority or
verification rules, to the host.

## 1. Establish the owner, phase, and authority

A knowledge patch is an accepted unit of learning and change, not merely a source
diff. It connects the observed problem or proposed capability, reasons, contract,
implementation changes, checks, and teaching. The library or project owner decides
its scope, compatibility policy, and release authority. An agent may maintain the
project under an explicit policy; being capable of editing is not release authority.

Agree which phase is authorized:

- **Current-system maintenance:** investigate and improve the canonical source,
  checking affected behavior and recording the learning. Direct pair-programming
  is permitted within that assignment.
- **Absorption and reconstruction:** prepare an executable construction sequence,
  align graders at chapter entry, supervise the builder, and compare results.
  The builder owns candidate implementation edits; the orchestrator does not.

Do not switch phases silently. A patch request is not authorization to reconstruct
the whole book, launch agents, publish a release, or reorganize every earlier
chapter. Agree the execution range, resources, delegation, and completion boundary.
Preserve unrelated work and the existing accepted implementation.

## 2. Keep three linked records

Maintain the canonical source, the executable codebook, and the verification record
as distinct versioned artifacts. Code is an execution result worth retaining, not
a disposable binary. Nondeterministic reconstruction produces a candidate; it does
not automatically replace the accepted implementation.

Use the project's existing Git and documentation conventions. Keep a small patch
record with a stable identifier, problem/requirement, rationale, source commits,
checks and limits, teaching destination or unresolved placement, and current state.
Do not build a management framework to record a patch. Keep these facts distinct:

- proposal approved;
- implementation verified and merged;
- release published;
- knowledge absorbed into construction teaching;
- reconstruction verified.

One knowledge patch may own multiple implementation commits or change lists; each
such change list belongs to exactly one patch. Split mixed changes rather than give
one change list competing owners. Existing accepted history remains immutable:
absorption revises a new construction sequence, not enterprise merge ancestry.
Keep accepted source generations and consequential experimental candidates reachable
through explicit refs or equivalent archives; an unreferenced object hash is not
an archive. Record exact input/output revisions, toolchain, agent harness/model
where known, assistance, failed/interrupted checks, and acceptance decisions.

For a library, identify the owner, codebook revision, canonical source/release,
upstream versions and licenses, supported environments, last reconstruction, and
outstanding spec-debt. Distinguish the agent used for maintenance from the one used
for full reconstruction. Require whatever execution evidence the owner's policy
specifies, not an exclusive tool vendor or exclusively AI-written source. A usable
release need not require its users to execute the codebook themselves.

## 3. Accept knowledge, not an unexplained source merge

Under a knowledge-patch contribution policy, a code-only PR is not independently
mergeable. Candidate code, tests, benchmarks, and existing chapter edits are useful
evidence, not automatic authority to update a different construction generation.
Accept simple bug reports and proposals; contributors need not rewrite the book to
report a problem. Establish the intended contract and active target before editing.

Preserve attribution and license obligations when reusing contributions. Closing
or converting a code PR does not mean discarding its useful knowledge. Do not close
remote requests, merge, push, or publish without authorization. For native wrappers
and translated libraries, track upstream fixes and intentional differences; an
upstream update is input to review, not an instruction to accept it.

Enforce the policy at the boundary the project actually controls. Repository checks
and branch protection help, but an owner can bypass their own rules. An official
library index can admit only pinned releases with source-to-patch coverage,
verification records and declared spec-debt; repository HEAD movement must not
silently publish a new official release. Structural checks cannot establish that
the teaching is sufficient. Review and periodic reconstruction remain necessary.
Initial imports need an accepted baseline, not fabricated attribution for all old
history. Do not build a registry or change repository permissions without authority.

## 4. Improve the current system without compulsory chapter surgery

Inspect the actual implementation and demonstrate the problem where possible.
Make small checked changes to the canonical source within maintenance authority.
Develop or adjust the checks needed to establish the current fix; do not defer
current-system regression protection until a future reconstruction. Distinguish
an intended rejection from a crash or setup failure. Preserve useful mutation or
sensitivity checks when adapting graders to a changed environment.

Record each accepted correction in prose: the observed problem, cause or remaining
uncertainty, correction, reason, and actual verification. Use a **fix-it chapter**
for a substantial architectural correction and a **crossover chapter** for small
changes discovered through use, or the project's existing equivalent. A patch can
be implemented and released while its lessons await redistribution. Label that
state **spec-debt** rather than claiming the current sequence reconstructs the
current release. An implementation without its explanation is not a completed
knowledge patch.

Do not make every small upgrade pay the cost of rebuilding all historical chapter
endpoints. Integrate cheap teaching corrections immediately when useful; retain
larger repairs explicitly until the next reconstruction boundary. Append-only
learning records are legitimate staging material, not the permanent construction
plan. Owner approval and release checks still apply to current-system upgrades.

## 5. Absorb knowledge before starting reconstruction

Read the pending knowledge patches, fix-it/crossover teaching, current book, and
accepted source/evidence. Reconcile conflicts with the owner. Distribute lessons
into their original construction points and update examples and exercises before
the builder starts. Remove superseded active instructions; retain the historical
records with links to where their lessons went.

Check real construction prerequisites, not merely import cycles. If an early fix
needs a later capability, move or split teaching, introduce the necessary foundation,
or retain an intentional later integration step. Do not silently change a contract
just to make the dependency order work. A fresh builder should construct the improved
design, not recreate known mistakes and then execute repair archaeology.

Full grader migration may wait until each chapter's entry. Identify stale graders
and intended adaptations; do not claim they already verify the revised exercises.
This is different from omitting graders for a current-system fix. Prepare the revised
teaching sequence first, then resolve its executable grader details just in time.

## 6. Align and execute one chapter at a time

Use `spec-execution` for the builder. Keep the same builder and implementation across
an authorized chapter range; do not create a fresh worker per chapter. Use isolation
appropriate to the trial and explicit read-only public grader access. A single
agent doing maintenance is not independent reconstruction; report the distinction.

At each chapter entry, the orchestrator:

1. Reads the revised chapter and exercises with the accepted predecessor and
   applicable retained checks.
2. Aligns the chapter graders and necessary retained-grader adapters with those
   requirements. Keep grading outside the candidate, in a language independent of
   the implementation languages, with visible fixtures and comparison contracts.
3. Checks harness invocation and important defect sensitivity before handing over
   the chapter. Use prior accepted implementations, boundary fakes, or deliberate
   defects only where appropriate; the predecessor need not pass new requirements.
4. Supplies the builder with the revised public inputs and records their versions.
5. Investigates failures as implementation, teaching, grader, or setup problems.
   The builder changes its implementation; the orchestrator changes teaching and
   graders. Neither changes valid expectations simply to obtain a pass.
6. Records grader amendments and reasons, then has the builder rerun affected
   current/retained checks. Do not modify inputs beneath a live test campaign.

Exercises remain the public contract, not private hints discovered from the old
solution. A grader correction must explain the contract error or invalid assumption.
Preserve behavioral obligations and mutation controls. A legitimate contract change
needs owner agreement and coordinated teaching, fixture, and test-inventory updates.
No crash, unrelated exception, timeout, or arbitrary nonzero exit counts as an
expected rejection. Mark blocked/unperformed checks honestly.

## 7. Compare before declaring the chapter complete

When planned in the authorized reconstruction, comparison with the prior accepted
implementation is part of completion, after the initial required passes and before
advancement. Do not first declare final success and then invent an unbounded rerun
gate. Ordinary isolated chapter trials without this assignment retain their normal
stop-on-success boundary.

The orchestrator may inspect the old implementation within explicit access authority;
the independent builder may not. Compare behavior, architecture, ownership/cleanup,
diagnostics, supported environments, maintainability, and relevant measured resource
costs. Use the corresponding old chapter endpoint where available. If comparing
with later canonical source, separate future capabilities from current obligations.
Old code is evidence, not an unquestionable specification; a different implementation
is not automatically a downgrade. Do not demand byte-identical reconstruction.

For a suspected loss, identify the requirement, reason, and bounded evidence. Ask
the owner about intentional removal, new requirements, or consequential tradeoffs.
For an agreed unintended regression, update the teaching/exercises and graders where
needed, explain the requirement without supplying hidden code, and let the builder
repair its candidate. Rerun affected checks and required cumulative checks before
closing the chapter. Do not generate a solution patch for the builder or use a grader
to rewrite candidate source. Review campaigns remain those explicitly authorized;
comparison is not permission to recruit repeated reviewers or pursue speculative
improvements indefinitely.

Record both the initial pass and post-comparison correction evidence, including any
assistance. If new issues arise after the agreed successful boundary, discuss renewed
execution with the owner rather than silently rerunning a passing student.

## 8. Close the learning loop and hand back authority

At the authorized boundary, reconcile all patch lessons with their teaching and
checks. Mark absorption separately from verified reconstruction. Preserve the
candidate, receipts, remaining limitations, and unresolved spec-debt. A successful
candidate does not automatically replace canonical source: the owner accepts any
promotion, and human use remains distinct from automated results.

Commit scoped completed work according to project policy after inspecting the
staged diff; preserve unrelated work, private agent state, credentials and build
products. Do not push, install, restart, or publish without authority. Retain failed
attempts that explain important decisions without accumulating redundant logs in
student-facing teaching. Return the exact revisions and what was actually verified.

Automated maintenance can wake on upstream releases, scheduled checks, or reports
under a durable owner-approved policy. Specify budgets, permissions and escalation
conditions; do not assume a permanent worker or build an automation service as part
of writing a knowledge patch. The owner arranges funding and an escalation contact
for official runs; questions may pause/checkpoint execution until answered. Do not
silently switch paid routes when a budget or provider fails. Anyone may reconstruct
public inputs with their own resources; official release authority is separate.
Distinguish ordinary build/grader CI from funded agent reconstruction. Untrusted
contributions must not trigger privileged agent runs or expose credentials. Keep
private transcripts/secrets out of public records and retain durable evidence rather
than relying solely on expiring CI logs. The deliverable is maintained functionality and
transferable construction knowledge, not merely an increasing pile of patches.
