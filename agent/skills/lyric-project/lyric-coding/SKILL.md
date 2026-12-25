---
name: lyric-coding
description: Single-module libraries, hub-and-spoke systems, authoritative state, complete relationships, explicit destruction and readable teaching code.
type: loadable
---
# Coding: module boundaries and explicit relationships

Project fork of dev-driven-specs at `3323fc1ed80ad7e729feac022ceac76d2ac6d83a`.
Modified for Lyric skill names, declarations and generated cleanup. See `../README.md`
for provenance and `../LICENSE` for the retained Apache 2.0 license.

Use these rules when building or reviewing the system. They apply during interactive development and autonomous execution. Keep them loaded as instructions; reading this file once is not activation. The Lyric mapping below preserves these ownership and dependency rules with generated cleanup.

## 1. Start with one module

A library can have several files in one directory. Keep contracts beside their
implementations and give clients one import. Organizing files by responsibility
does not require separate modules.

Introduce hub-and-spoke when multiple functional modules need shared vocabulary
and contracts. Don't manufacture spokes to justify a hub. In that design,
one Common module declares the shared vocabulary: the core data types, their relationships, and every function callable from another module. Common is a leaf in the application dependency graph: it imports no functional application module.

Functional modules include Common, not one another. They implement the operations declared in Common. The top-level orchestration module may import any module to construct and connect the system. Do not turn Common into a collection of algorithm implementations.

## 2. Keep each fact in one place

Do not duplicate authoritative data to make it easier to reach. This does not mean an object has only one owner: an object may have multiple parents and owners. Represent the actual relationships rather than forcing the model into a tree.

## 3. Maintain both directions of every relationship

Relationship-bearing objects retain back-references to all their parents. Each relationship must be represented consistently at both ends. Change a parent's relationship collection by calling its declared methods, not by editing the collection from outside.

Each relationship-changing operation must update both ends before it returns. A parent's add method adds the child and establishes the child's back-reference; its remove method removes the child and clears that back-reference. Validate the change before modifying either end, so a refused operation leaves both unchanged. Do not split one relationship change between a parent method and cleanup that its caller must remember to perform.

## 4. Construct objects with their strong owning parents

Constructors take references to the parents that strongly own the new object and establish the relationships through those parents' add methods, which update both directions. For example, an edge in a directed graph takes its `fromNode` and `toNode`.

Use ordinary Lyric object handles, not native pointers as substitute relationships. Do not add separate operations interfaces, callback bags, or copied services to the constructor when the parents already provide access to them.

## 5. Reach data and services through the relationships

Required data and operations must be straightforward to reach from the object that needs them, including logging code. Traverse the parent relationships. In a hub-and-spoke system, declare shared access paths and operations in Common.

If access is awkward, correct the model or its declared operations. Do not compensate with duplicated fields, global searches, reconstructed identifiers, runtime type discovery, or callback plumbing.

## 6. Make logical destruction explicit and complete

Destroying an object must:

- Remove it from every parent relationship by calling the parents' remove methods. Each method also clears the corresponding child back-reference; the destructor must not duplicate that work.
- Recursively destroy its strongly owned children.
- Remove its weak child relationships without destroying those children.
- Use complete two-way relationship operations for every detach, and avoid destroying a multiply owned child more than once.

Strong ownership means deletion cascades. A weak relationship is detached without cascade-deleting the related object. For example, destroying a wire detaches it from its pins; it does not destroy a pin owned by a package. The pin remains, floating.

These are model lifetime guarantees. Lyric maintained relationships generate their teardown after the user finalizer. Do not duplicate that work by porting C# Destroy bodies literally. Express the required removal/cascade behavior through real relationships and distinguish generated cleanup from user responsibilities.

If an object owns running work, close admissions, cancel as appropriate and join that work before completing destruction. Requesting cancellation is not completion. A failed construction must not leave partial parent memberships or escaped owned work.

## 7. Declare value-like classes explicitly

Value-like data needs no holder back-pointers merely because it is stored there. Use actual Lyric storage and ownership rules for cleanup; do not fabricate relationships solely for reclamation. Lyric Sym is an identity-bearing create-only object, not an example of independently copied value storage.

Declare a type's value-like role explicitly. Choose representation according to actual Lyric semantics. Do not use this exception to disguise relationship-bearing objects or duplicate authoritative mutable state. Short-lived algorithmic references are not automatically persistent model relationships.

## 8. Map the rules to Lyric

Read the complete current `docs/lyric-cheat-sheet.md` before writing Lyric code.
For hub-and-spoke systems, preserve module responsibilities using Lyric's
modules/packages, bodyless declarations and matching implementations. Signatures,
parameter names, visibility and acquisition modes must agree. Do not recreate C#
partial-file mechanics with wrappers, dispatch or service bags.

Use real maintained relationships. Generated Lyric cleanup removes memberships and
cleans owned fields after the user finalizer; do not duplicate it by mechanically
porting C# Destroy bodies. Explain which cleanup belongs to user code and which is
generated. Validate refused relationship changes before mutation.

Saved handles do not retain ordinary objects or prove liveness. Never inspect an
object after destruction, even to ask whether it is destroyed. Cascades can destroy
a saved successor; reread surviving live collections. Use the book's approved
in-flight relation for IR passes that delete pending nodes, not C# dead-object
snapshot inspection. Ordinary aggregate borrowing is not independent copying;
explicit copy, counted holders and ownership transfer have different cleanup roles.
Permanence is not immutability or stable interior storage.

## 8a. STOP before translating sets or maps

**If you propose translating a set or map into Lyric, you MUST STOP.** This is a
modeling red flag, not an invitation to implement the same container with relation
statements. Before coding, read the current cheat sheet sections “Converting Data
Structures to Lyric,” “Algorithm State as Temporary Class Extensions,” and “Flags
and Visited-Node Cleanup.” Explain the underlying fact and its natural owning
object. If any modeling questions remain, ask the human rather than improvise a
container or lifetime workaround. Genuine keyed lookup can be justified, but is
not the default for facts about an object already in hand.

Prefer flags/results on domain objects and actual relationships. Do not turn a
known object into a definition ordinal, hash it, and find a wrapper pointing back
to it. Do not disguise sets/maps as ordinal-indexed arrays, bit vectors, membership
objects or a second identity registry. Ordinary object references outside maintained
relationships can go stale; rebuilding them as relations can fix detachment while
retaining the wrong abstraction. Reconsider the model when checker refusals lead
to proliferating wrappers, retained snapshots or delayed destruction.

Algorithm flags are assumed clear at entry and must be cleared on all exits,
including errors. Constructors and prior cleanup establish that invariant. Keep
current-path facts distinct from exit guarantees and ownership facts. To avoid
repeating a complex traversal, use a nonowning visited relationship from the owner
to touched objects; a singly linked list is enough. Queue each node at most once,
using actual cleanup membership rather than a flag that may change mid-pass.
Cleanup repeatedly removes the first visited link and clears the flags without
destroying the node. The list records pending cleanup work; flags answer queries
directly. See the cheat sheet for traversal, deletion and overlapping-use limits.

Lyric the language supports dynamic class extensions; the bootstrap does not yet
implement them. Keep algorithm-specific fields on the classes for now, comment
them as temporary extensions, and accept resident storage. When supported, the
extension's working storage exists only while active. Do not emulate this missing
bootstrap feature with external maps or wrapper graphs, or make its implementation
a new self-hosting prerequisite without the human's agreement.

## 9. Apply KISS and YAGNI

**KISS — Keep It Simple.** Implement the required behavior with the simplest clear design that respects these rules. Prefer direct operations on known objects and reuse suitable existing code. Remove unnecessary indirection, duplicated mechanisms, and layers that merely pass data along. Preserve useful explanations of non-obvious decisions; fewer lines alone do not mean a simpler design.

**YAGNI — You Aren't Gonna Need It.** Implement current requirements, not imagined future ones. Do not add speculative features, frameworks, registries, configuration options, extension points, or general-purpose abstractions. Add a mechanism when a concrete requirement justifies it, not because it might become useful later.

**Efficiency — Design for efficient ordinary execution.** Consider algorithmic
complexity, allocation frequency, copying, and repeated work while choosing the
implementation. Keep immutable lookup data outside frequently executed paths;
borrow rather than copy when ownership permits. Prefer simple, efficient algorithms
without speculative optimization or elaborate caching. Measure uncertain tradeoffs
before claiming a performance improvement. Preserve correctness, ownership, and
readability. This principle does not create new benchmark thresholds or acceptance
gates without the project owner's agreement.

Simplicity does not excuse missing parent relationships, incomplete destruction, duplicated facts, or dependencies between spokes in a hub-and-spoke system. Those are requirements, not optional machinery.

During development, explain consequential changes in the shared vocabulary and architecture to the human before committing to them. During execution, follow the agreed specification and raise consequential departures. Routine implementation within that agreement does not need per-function permission. Tests and working demonstrations do not excuse violations of the structural rules.

## 10. Use fakes, not mocks

Test real components and the behavior they actually implement. When an external dependency must be replaced, use a small working fake that implements the relevant contract, including the protocol and failure behavior needed by the test. Do not substitute mocks for the implementation being tested or use mocking frameworks and scripted internal-call expectations to manufacture a pass.

Assert meaningful behavior, state, and results. Keep fakes simple and faithful to the boundary they replace. Passing against a fake does not establish that a real external provider or service works.

## 11. Write exemplary teaching code

This code teaches students; clarity, comments, and readable layout are requirements, not optional polish. A student should be able to follow the model and explain why the program works, not merely reproduce its output.

- **Explain the vocabulary and contracts.** Document each module's responsibility and each shared type's role. Describe what callable operations do, their important preconditions, results, failure behavior, and state changes. Constructors and relationship methods must explain ownership and their complete two-way postconditions. State explicitly when a type is value-like.
- **Explain reasons where they matter.** Comment non-obvious algorithms, protocol conversions, ordering, resource lifetime, and deliberately rejected alternatives. Explain why a choice preserves a requirement. Do not substitute narration of obvious syntax or a distant README for an explanation needed beside the code. Tests should explain the behavior or failure they are proving.
- **Prefer readable steps to dense expressions.** Put each substantive operation on its own line. Split non-trivial assignments and transformations into meaningful intermediate steps with names that reveal their purpose. Do not chain assignments, pack multiple statements onto one line, or hide validation, mutation, and cleanup inside a compact expression.
- **Expand control flow.** Use braces and readable multi-line bodies for conditionals, loops, constructors, and error/cleanup paths. Keep their order visible. Use a short expression-bodied member only when the operation is genuinely obvious, such as returning one field; it must not conceal effects or an algorithm.
- **Lay out data and calls for reading.** Give shared fields their own lines and useful explanations of their meaning and ownership. Break long parameter lists, object initializers, and JSON construction across logical lines. Do not extract pass-through helpers or invent abstractions merely to make a method shorter.
- **Review as a teacher.** Before calling a chapter complete, read its declarations and main execution paths as a new student would. Can the student identify the authoritative facts, follow the parent paths, see both ends of each relationship change, and understand failures and cleanup without guessing? Correct missing explanations and dense code before advancing.

Keep comments accurate as the implementation changes. Preserve useful rationale. Fewer lines are not a goal: choose the simplest adequate design and give its explanation enough space. These standards also apply to examples and tests, not just production code.

## 12. Make Lyric compiler errors actionable

Write diagnostics so a programmer or LLM can choose the next edit or command
without reading the compiler source. Identify what failed and why. Give the
error code and the most precise available location (file, line and column for
source; actual path or option for other failures). Name the relevant symbol,
import or value. Show expected versus actual facts or a related declaration
when that explains the conflict.

Suggest a concrete correction when the evidence supports it. If intent is
uncertain, give a conditional hint or the next thing to check, not a guess
presented as fact. For example, if `main.ly` was read but `import json.common`
failed, point to that import and show the directory tried. If `json` is an
external application dependency, suggest `--root json PATH`. Do not imply
that `main.ly` was unreadable or invent an installation path.

When changing a diagnostic, reproduce the failure and check the actual stderr.
Would the reader know what to fix? A nonzero exit or error code alone cannot
answer that question.
