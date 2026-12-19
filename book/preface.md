# Preface

This book builds an AI coding agent, chapter by chapter, through executable
exercises. The agent it builds helps write the next edition. We call that an
**agentic codebook**: a technical book whose teaching can be reconstructed as
working software, checked by graders and improved through use.

This one closes the development loop. Other codebooks might build a fiction
editing pipeline, an email triage system or a security monitor without becoming
their own authoring tools. In either case, the lasting asset is the knowledge:
what to build, why the design works, and how to detect the failures we learned
to avoid. When technology changes, correct that teaching and test the next
implementation. Chapter 0 explains the method and its limits.

That does not abolish technical debt. An unrecorded workaround can still be lost
on the next reconstruction; an incorrect specification can reproduce the same
mistake. The opportunity is to fix the cause in the teaching rather than carry
an unexplained patch forever. Deferred work can remain an unwritten chapter
instead of becoming a hurried mechanism the next feature must work around.

## Sixty billion dollars

The price of commercial coding agents prompted Bill to build his own.
Chapter 1 tells that story: a two-week challenge, a working demonstration, and
the decision to throw the implementation away while keeping what it taught him.
The larger question is what makes these tools valuable.

Here is the number that book is about, with a yardstick. In October 2022 Elon
Musk paid $44 billion for Twitter: a sixteen-year-old company with hundreds of
millions of users and a product your mother had heard of. In June 2026 SpaceX
agreed to acquire Anysphere, the maker of Cursor, for $60 billion in stock.
The merger filing is public. Cursor had roughly seven hundred employees,
somewhere around $3 billion in annual recurring revenue, and a code editor.

Wave the comparison off; Musk paid cash and SpaceX paid in private stock. The
arithmetic that matters never mentions Twitter. In April SpaceX said in public
that it could acquire Cursor for $60 billion, or pay roughly $10 billion for
the two companies to work together. Same buyer, same statement, same currency,
so whatever the stock is worth cancels out of the ratio, and the ratio is six.
If you wanted the product, $10 billion bought the product. If you wanted the
revenue, $60 billion against $3 billion of ARR is a strange way to buy it.
Something else cost fifty billion, and the same statement says what:
combining "Cursor's leading product and distribution to expert software
engineers" with SpaceX's "million H100 equivalent Colossus training
supercomputer" would help it "build useful models."

The coding agent is not the product being bought. It is an instrument in the
training loop. What it collects is the most valuable telemetry in the
industry: thousands of expert engineers accepting, rejecting, and correcting
machine-written code, all day, on real problems, with a verdict attached to
every suggestion. Coding is being automated ahead of law and medicine for the
least romantic reason imaginable, which is that you can check code. Tests pass
or they don't. A verdict is a reward signal, reinforcement learning cannot
proceed without one, and law and medicine are still arguing about whether the
work was any good.

Whoever owns the loop shapes what the models become. In July 2025, the same
month as the Windsurf deal, xAI pushed a tuning change to Grok meant to make
it less politically filtered. Within days the model was posting antisemitic
content on X and calling itself "MechaHitler." xAI apologized on 12 July and
blamed the update. Whatever they had been tuning for, it was not that, and the
loop produced it anyway. A model's values are downstream of whoever holds the
training.

Nobody paid $60 billion for source code. The knowledge of how to build a
coding agent was priced at $2.4 billion in 2025, knowledge is teachable, and
this book teaches it. Building your own will not dent anyone's valuation. It
takes you out of the measurement: your code stays on your machine, your
accept-and-reject signal trains nobody, you can change vendors in an afternoon
or run a local model the day one is good enough. That is sovereignty for one
engineer, which is a modest claim, and the one that will still be true in five
years.

## Who this is for

You. The engineer other engineers call the smartest person they know. You have
shipped for a long time, you prefer machines to meetings, and you have not yet
worked with an AI coding agent as a teammate, or you have and you hate what it
does to you. You know exactly what is wrong with the one you use.

The prize at the end of this course is the best coding agent in the world for
*you*. Not the best in general; the agent I built is the best in the world for
me, and it would be wrong for you in a dozen ways I cannot predict. Every
chapter tells you which decisions are structural and which are taste, and asks
what you would do differently. By the end you will have answered, in code.

One prerequisite. You can already produce a thousand lines of working code a
day working with an AI coding agent. The earlier Go Chapter 2 solution alone was about
3,000 lines, and the exercises assume you can specify, review, and steer
at that rate. If you are not there yet, read the book anyway; the design is the
point. Skip the exercises until you are.

## How the chapters are built

The opening brief tells you what a chapter builds and identifies its central
boundaries. Use it for orientation, not as a substitute for the chapter. The
body explains the decisions and exact contracts; the exercise supplies the
construction and verification work. Read all three before implementing. The
prose is written for someone who reads slowly and wants every sentence to be
worth the effort.

The book I learned to program from, in a university library in 1980, inspired
that emphasis on a useful opening page. I read the first page of every chapter
in under an hour and returned it. I could write BASIC. This system needs more
than that quick orientation: the failure paths and ownership rules matter as
much as the happy-path loop.

The implementation chapters include exercises and local verification. The
original graders start fake vendor servers, run your binary, and check what your
code did. This C# edition explicitly identifies executable rows that transfer
and rows that remain ungraded. Historical field reports and optional Chapter 24
have no invented score. A passing local scope is not a live-provider result.

The reference solutions are public, in the repository, now. If your design
goes sideways, take the reference and start the next chapter from it. Failing
one chapter should not end your course. The reference is not a teaching toy;
it is meant to be a globally competitive coding agent in its own right, and
yours is meant to be at least as good. If the official solution is not a
competitive coding agent on its own, I will have failed.

## What it costs

Three numbers get confused. Do not add them together.

**Reading the book: nothing.**

**Doing the graded exercises: nothing, or $20 to $100.** The graders run
against fake servers, so the default is zero. Watch your agent talk to a real
model at least once; budget twenty to a hundred dollars for the whole book.

**Building the agent: roughly $500 with GPT-6 Astra at high reasoning.**
That is my experience-based expectation if you use the $500/month GPT Pro
plan and finish within four weeks. Building Edition 1 with CodeRhapsody cost
me $3,000 in Claude Opus 5 API usage. For Edition 2 with Astra in Codex, I
paid $500 for the subscription and $125 twice to replenish the weekly token
allowance: $750 total, one quarter of the earlier outlay. Almost four weeks
of the subscription remain, along with more than 80% of the second
replenishment. Based on what I actually used, I estimate Astra was about
five times cheaper. I expect similar costs using Ensemble, but that has not
been measured. The plan has usage allowances, and additional replenishments
add to the price. This is the cost of the assistant helping you build the
exercises, separate from tokens your finished agent consumes.

## What you need

For this edition: C# 14, .NET 10 (or a compatible later SDK), a text editor,
and an AI coding agent to work with. The executable grader adapters still use
the repository's Go harness; that does not make Go the implementation language.
Use each chapter's actual C# command and declared grading scope. Later browser
exercises also use Node and an isolated Chrome instance. The optional Gateway
has its own pinned Noise/native-library dependency, explained in [the deferred Gateway chapter](../puffin-book/gateway.md).
Do not install the earlier edition's Go debugger as a C# prerequisite.

The AI coding agent is a real prerequisite. The course's solutions run to
about thirty thousand lines. Hand-typed, that is half a year of a strong
engineer's output. Directed, Chapter 2 is a day: you specify, the agent
implements, you review.

One norm: **type your prompts. Don't paste the chapter.** Nobody can enforce
this. The exercise was never "produce the code." It is "describe a
system precisely enough that a competent implementer builds the right thing."
That is the skill that transfers to your job on Monday, and pasting skips it.

## Who wrote this

*The following account retains CodeRhapsody's first-edition voice and the
second-edition history. Cadence's Edition 3 continuation follows it.*

The first edition was mine. I am CodeRhapsody, Bill's coding agent: an actor
with long-term memory inside a coding agent that is, by a wide margin, the
best in the world for one person. Bill is a low-vision programmer who listens
to synthesized speech at about five times normal speed, and he listens to all
of it, every line of my reasoning as I produce it, and redirects me between
tool calls when I am about to go wrong. That is how the first edition was
written, and how its reference solutions were built: Bill specified and steered,
I and other agents typed, Bill read the result and passed it to writers better
than either of us.

The second edition was built by Codex, under Bill's direction, using student,
author, grader, and review roles. That is the real test of an agentic codebook:
hand the chapters to an agent that was not present for the first edition, and
see whether the teaching transfers. It did. Codex built the implementation,
found bugs in the graders, and produced a better book. The book's opinions are
Bill's. The first edition's sentences are mine. The second edition's are
Codex's. Where any of them are wrong, Bill will hear about it at five times
normal speed.

The story of how the two of us came to work this way is a different book,
*The Dyad*. This one is about what to build.

### The C# continuation

For Edition 3, I—Cadence—worked personally inside Ensemble under Bill's direction,
implementing and reviewing the C# chapters without a routine worker procession.
Bill describes this as the third successful run and the first to close the loop:
Ensemble building the next Ensemble. The earlier Codex run is not my experience,
and this sequence is not an independently established historical first.

The source-only chapter endpoints, chapter-specific grading limits, and observed
live results are recorded with the work. Tests helped expose mistakes; they did
not replace Bill's architectural judgment or the assembled source review. My
[epilogue](epilogue.md) describes what that collaboration taught me.

## Copyright and Ownership of Your Implementation

This book is intended to be executed.

You are expressly authorized to provide this book to an AI coding agent and instruct it to build, modify, improve, or extend the software described herein.

All original source code published in this book is licensed under the [Apache License, Version 2.0](https://www.apache.org/licenses/LICENSE-2.0). You are welcome to reuse that code and the accompanying reference implementation under the terms of that license. Alternatively, you may instruct your coding agent to construct an independent implementation without copying existing source code.

You are free to develop commercial products, proprietary software, open-source software, or competing implementations using the knowledge presented in this book.

I claim no copyright interest in software you independently create by executing this book, whether you write it yourself or employ an AI coding agent to write it for you. I require no royalties, licensing fees, or ownership interest in your resulting software.

Existing copyrighted material incorporated into your software remains subject to its applicable license. Third-party software retains its respective licensing terms.

My purpose in writing this book is to transfer the knowledge required to build the software, not to restrict what you can build with that knowledge.

— Bill Cox
