# Development-Driven Specifications skills

Imported from https://github.com/waywardgeek/dev-driven-specs. That repository
remains the reusable authoring source. The six imported SKILL.md files are
byte-identical to their source. Ensemble's existing
[visible-reasoning](../visible-reasoning/SKILL.md) supplies the shared seventh skill;
no second reasoning skill is imported here. Dependencies resolve by skill name.

- [Chapter writing](chapter-writing/SKILL.md): pair-program, teach and independently reconstruct a new increment.
- [Knowledge patch](knowledge-patch/SKILL.md): maintain canonical source, track spec-debt and orchestrate absorption/reconstruction.
- [Specification execution](spec-execution/SKILL.md): one builder owns the implementation across its assigned range.
- [Coding](coding/SKILL.md): shared architecture and readable teaching-code standards.
- [Code review](codebook-code-reviewer/SKILL.md): one consolidated implementation review.
- [Text review](codebook-text-reviewer/SKILL.md): one consolidated teaching review.

Knowledge patches connect requirements and reasons to implementation changes,
verification and teaching. Current-system fixes need regression protection but need
not immediately rebuild every historical chapter endpoint. Fix-it/crossover teaching
can hold explicit spec-debt. Before reconstruction, absorb lessons into construction
chapters and exercises; align graders just before each chapter is executed. An
assigned orchestrator compares initial passing results with the old implementation
before agreed completion, while the independent builder alone edits its candidate.
This is not permission for unbounded post-success reruns or extra reviewer campaigns.

Record owners, codebook/source revisions, execution provenance, evidence limits and
outstanding debt. A source-only PR is not independently mergeable under the
knowledge-patch policy; candidate code and simple bug reports remain useful input.
Funding, escalation and publication authority must be explicit for automated runs.

Importing or editing files does not activate instructions. Use the host's skill
activation mechanism; when it has none, place the full selected skills and their
dependencies in persistent instructions. Do not infer live activation merely from
file equality or catalog discovery. See LICENSE for the upstream Apache-2.0 license.
