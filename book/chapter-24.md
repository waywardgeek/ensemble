# Chapter 24: While the Cache Is Broken — Measure Before Taking the Detour

## Why this chapter exists

I wanted to give OpenAI credit. Letting people use their ChatGPT subscription
with somebody else's agent is exactly the right direction. Then I tested it.
Same model, same request bytes, same minute: API key, fifteen cache hits out
of fifteen; OAuth, five out of fifteen. I sent the reproduction to support,
case 16440622. The answer explained that caching was not guaranteed.

Frankly, that answer made me angry. A coding agent sends its working context
over and over. Getting the answer right while repeatedly charging the ordinary
input rate does not make the integration usable. I want to work on Ensemble,
not argue with support about whether the problem in the reproduction counts
as a problem. Fix the cache, OpenAI.

Hopefully this chapter is obsolete by the time you reach it. That hope is an
engineering requirement: test the current integration before implementing yesterday's
workaround. The measurements below explain why the earlier implementation took a
detour. They do not establish that today's public OAuth cache is still broken.

**C# execution status — October 29, 2026:** public login and model discovery
succeeded. A separately authorized comparison justified the optional Codex-backed
path now implemented in core, CLI and GUI. The measurements below include a
real cache miss; they do not promise universal reuse or dollar savings.

## TL;DR

**The live detour is optional.** Exercise CP24 in §24.5 is offline and graded.
The built-in Codex Astra 6.3 offering opts in. Put reusable instructions first
in each eligible request, not once in History. Keep the temporary note at the
top level. A change of manual can change the prefix. If the public OAuth
route gives satisfactory measured reuse for your workload, keep it. For the
failure observed here, Edition 3 now has an explicit Codex-backed C# path in
both CLI and GUI. This is a separate grant, not a way to send Ensemble's public
OAuth token to another endpoint.

1. Select `--billing codex` (or `EN_BILLING=codex`) and an explicitly approved
   `--codex-auth-file FILE` (or `EN_CODEX_AUTH_FILE`). There is no home-directory
   search, no copied token store, and no silent API-key or public-plan fallback.
2. One optional `CodexCredentials` child belongs to Ensemble. Engine reaches it
   through Agent → Ensemble immediately before sending. One bounded file read
   returns the access token and account together. Codex alone owns login and
   renewal; Ensemble neither refreshes nor writes that file.
3. Use OpenAI streaming Responses at the pinned
   `https://chatgpt.com/backend-api/codex/responses` endpoint. Reject incompatible
   configuration before reading credentials. Disable redirects and cookies.
   Send the paired bearer/account and a stable `session-id`; keep the normal
   Engine, actor, History, Jobs and usage accounting.
4. Send `store:false`, `stream:true`, top-level instructions and local input.
   A supplied `--prompt-cache-key` also supplies the session-affinity header;
   otherwise one Engine-lifetime key serves both. Neither is a hit guarantee.
5. Require terminal completion before treating a response as successful. Safe
   credential failure tells the user to repair the Codex sign-in; it does not
   expose the path, token, parser exception or provider body in History.
6. Verify boundaries with fakes, then measure reuse through the actual application
   using the bounded procedure below. A successful answer alone is insufficient.

Work in `agent`; the source-only reader endpoint is
`solutions/ch24`. This optional integration was finished after Gateway
and Goals, so that endpoint also includes their already completed foundation.
Earlier preserved endpoints were not rewritten. The source map below follows
Common declarations and real parent relationships, not a second transport agent.

### What we actually measured

On October 29, 2026 Bill authorized a new private `~/.en/oauth` store and completed
Ensemble's real public login. Redacted status confirmed plan access and model
discovery listed `gpt-6-astra`. Three CLI requests on the documented public
Responses route completed normally, each reporting zero cache reads and writes.

Bill then explicitly approved read-only use of `~/.codex/auth.json` for a bounded
comparison. The temporary Python probe sent the same body to Codex. Its first
attempt returned HTTP200 without a `Content-Type`; the probe refused before
reading the stream. **That completion and usage are unknown, not a cache miss.**
After correcting the probe, its two remaining attempts both reported 3,456 cache
reads. No replacement fourth request was sent. That experiment justified the
integration; it did not itself implement or test the C# path.

The later integrated check used the **actual C# CLI and Engine**, with explicit
Codex funding and the approved read-only source. Its existing Responses parser
already accepted the absent-header stream shape. All three requests returned
`OK`, and the second was a genuine measured cache miss:

| Route and implementation | Input per response | Cached reads | Output per response | Cache writes |
| --- | ---: | --- | ---: | ---: |
| Public OAuth, C# CLI, three completed requests | 3,641 | 0 / 0 / 0 | 5 | 0 each |
| Codex, temporary probe, two measured responses | 3,641 | 3,456 / 3,456 | 5 | 0 each |
| Codex, integrated C# CLI, three completed requests | 3,641 | 3,456 / 0 / 3,456 | 5 | 0 each |

The refused probe attempt is additional, unmeasured traffic, not part of the
table's measured responses. The integrated Codex series reused about 94.9% of
input twice and none once. These provider usage reports are not an invoice or
a measurement of dollars saved.

The wire bodies were byte-identical, using fixed harmless text, low reasoning,
no summaries, recall, memory or tool calls. Credential source, endpoint and
headers changed; the temporary probe also used Python rather than the C#
application. The body already used top-level instructions. The
[progress record](../docs/edition-3-csharp-progress.md) retains the detailed
evidence locations. Process durations included startup and were not a controlled
latency comparison.

The public [inference guidance](https://developers.openai.com/siwc/token-sharing-open-source/models-and-inference)
checked for this exercise specifies `https://api.openai.com/v1/responses`,
`store:false`, streaming and terminal completion, and explicitly excludes
ChatGPT backend endpoints **for the public grant**. The
[Codex authentication guidance](https://developers.openai.com/codex/auth) and
[current upstream provider source](https://github.com/openai/codex/blob/main/codex-rs/model-provider-info/src/lib.rs)
describe a separate access path. Neither account was logged out or renewed by
the Codex comparison. This sample does not identify a service-side cause,
establish a universal hit rate, or explain an internal product decision.

## Implementation status

The core, both host selectors, local failure checks, isolated GUI display and
bounded live CLI path were verified. The final 310-group shared suite includes
overlapping focused checks, not an additional independent total. There is no
separate Chapter24 score. Live GUI inference, renewal/revocation and subscription
billing were not established. The [progress record](../docs/edition-3-csharp-progress.md)
retains failures and exact evidence locations.

## 24.1 In plain language

A coding agent may send thirty thousand tokens of instructions and working
context on every turn. Most of that context stays the same while the agent
reads a file, makes an edit, runs a test and examines its failure. Prompt
caching lets the provider reuse the unchanged beginning of the request.
Ensemble still sends the context; the response tells it how much was reused.

The answer can be perfect while that reuse fails. Nothing on the screen has
to look broken. An agent can finish the task and consume substantially more
input budget than expected, which is why the cache meter matters independently
of the answer.

For a historical price illustration, the GPT-5.6 Sol rates recorded on October 11,
2026 are $4 per million ordinary input tokens and $0.40 per million cached
input tokens. Fifty repetitions of a 30,000-token prefix amount to 1.5 million
input tokens: $6 at the ordinary rate or $0.60 if all those tokens received
the cached rate. In practice the first request needs warming and changing
input still costs separately. These are API-rate illustrations, not a
measurement of a ChatGPT subscription invoice. The tenfold difference applies
to the affected input tokens. These recorded rates are not a current quotation or
a complete model of newer cache-write charges. [Model pricing](https://developers.openai.com/api/docs/models/gpt-5.6-sol).

The fifteen-request comparison in the opener is Bill's reported experiment.
A paired probe in that earlier implementation on October 11 used the same GPT-5.6 Sol request body
with Ensemble's public OAuth credential and with Codex's credential at its
own endpoint. Both completed public requests reported zero cached tokens out
of 4,998. Both completed Codex requests reported 4,864 cached tokens out of
4,998, about 97.3%. A third request on each route failed with an overload
error; those failures supplied no cache measurement. The [probe record](../docs/codex-endpoint-probe.md)
contains the receipts and reproduction details. That retest gave no evidence
that the problem had been fixed then; it says nothing about a later service revision.

**December 23, 2026 — public OAuth recheck.** An initial CLI trial showed
one cache hit, but extra requests and changing instructions made the comparison
inconclusive. We then sent ten streaming requests to the public Responses
endpoint with `gpt-6.3-astra` in one growing synthetic conversation. We kept
`store: false` and the same `prompt_cache_key`, verified that each request
preserved the previous input prefix, and waited three seconds between turns.

All ten completed. Each reported **zero cached tokens**. Input grew from
21,067 to 80,854 tokens. Each of the last three turns added just 19 tokens,
yet none reported reuse of the preceding 80,000-plus tokens. Look for sustained
reuse across turns, not just an occasional hit. We did not retest Codex or
establish why the public route reported no reuse in this run.

Changing the address alone is insufficient. Ensemble's public OAuth grant
and Codex's sign-in belong to different access paths. The documented third-party
flow uses the public Responses endpoint. The earlier workaround used a separate
Codex sign-in with Codex's endpoint; it did not send Ensemble's public grant there.
That distinction is a security boundary, not a URL substitution trick.
[Public OAuth inference](https://developers.openai.com/siwc/token-sharing-open-source/models-and-inference).

The useful ownership boundary already exists in C#. Credentials belongs to
Ensemble; Engine reaches it through its Agent immediately before sending. The
Agent owns scheduling and conversation, History records the durable facts, and
Jobs owns tool work. A justified transport change should not introduce a second
agent loop or duplicate the credential store. Explicit funding remains explicit:
a failed plan request never silently falls back to an API key.

## 24.2 Taking the detour in C#

Keep two credential owners distinct. Chapter16's `Credentials` owns Ensemble's
public registration, protected storage, selected account and renewal protocol.
`CodexCredentials` is a separate optional child of the same Ensemble root. It
selects exactly one path; construction performs no discovery or credential I/O.
Its parent add/remove operations maintain both ends under the root's existing
credential relationship gate. Destruction cancels and joins reads, then detaches;
it does not delete or rewrite somebody else's sign-in.

A request walks Engine → Agent → Ensemble → CodexCredentials. The reader accepts
one JSON object of at most 1 MiB and rejects duplicate properties, malformed data
and missing/unsafe header values. It reads `tokens.access_token` and
`tokens.account_id` together from that one document. An omitted legacy
`auth_mode` is accepted; a supplied mode must be `chatgpt`. It does not reconstruct
identity from a JWT or use `OPENAI_API_KEY` as a substitute. The exchange-local
pair is value-like, not a second mutable token store or relationship object.

This is deliberately inconvenient: Codex must repair an expired or rejected
sign-in. Ensemble reads again on each send, so a renewed pair is picked up
without restart. A Codex HTTP401 produces a safe failure and **no renewal or
second request**. Chapter16's public-plan one-retry renewal remains specific to
that different grant. Quota, redirect and interrupted-stream failures likewise
do not choose a different payer. API keys inherited in the environment are
excluded when either plan route is explicitly selected.

Configuration appends `BillingMode.Codex` without renumbering existing values.
It requires OpenAI, Responses, streaming, no API key and no public account label.
The only accepted endpoints are the exact pinned service base or its Responses
endpoint. An explicit public/loopback/other URL is refused; there is no test-only
production endpoint exception. Tests substitute a boundary HTTP handler while
exercising the real Engine construction, headers, JSON, parser and accounting.
The normal client disables redirects and cookies for both plan routes.

The HTTP exchange sends bearer authorization, `ChatGPT-Account-ID` and
`session-id`. A configured prompt-cache key is frozen in the request and used by
the header. Otherwise Engine creates one key for its lifetime; restarting the
Engine does not promise the same fallback identity. Top-level instructions use
the existing Responses projection and namespaced tool vocabulary. The credential
file path, account and bearer are not copied into documentary configuration or
History. Exchange diagnostics mask the paired secrets. Successful provider text
is still canonical content; masking diagnostics is not a claim to detect every
possible secret an application might put in a prompt.

### CLI and GUI selection

Select a source explicitly **only with the account holder's permission**. These
commands illustrate an approved file-backed Codex sign-in; do not assume that a
file exists or that another application's private store is yours to read. Perform
login or renewal with Codex itself, following its current documentation. Do not
paste credentials into chat, a shell argument, or the book's exercises.

From the repository root, build the actual host:

```sh
dotnet build agent/Cli/Ch04.csproj
```

Then, after approving that exact credential path, launch a fresh owned workspace:

```sh
work=$(mktemp -d)
env -u LLM_BASE_URL -u EN_ACCOUNT -u LLM_API_KEY \
  LLM_VENDOR=openai LLM_MODEL=gpt-6-astra \
  dotnet agent/Cli/bin/Debug/net10.0/ch04.dll \
  --billing codex --codex-auth-file "$HOME/.codex/auth.json" \
  --data-dir "$work" chat
```

`gpt-6-astra` was verified in this exercise; the name is not a promise of future
availability or entitlement. Explicit model IDs do not require a discovery
request. The chapter's ordinary model policy and capability checks still apply.
For an isolated cache exercise, additionally use a minimal primary skill and
disable recall/memory in that temporary Agent's settings so they do not add
requests or alter the prefix. Chapter16's `auth models` lists the public account's
models, not a new Codex entitlement service.

`EN_BILLING=codex` and `EN_CODEX_AUTH_FILE=/approved/file` are the equivalent
environment selections. Explicit flags win. Supplying only a file path does
**not** select Codex funding. There is no `CODEX_HOME` or `~/.codex` search and
no persisted Codex funding choice. The CLI announces the selected funding before
inference; GUI shows the same source in its normal funding display.

The GUI uses the same selectors and pinned default:

```sh
dotnet build agent/Examples/Gui/Gui.csproj
work=$(mktemp -d)
env -u LLM_BASE_URL -u EN_ACCOUNT -u LLM_API_KEY \
  LLM_VENDOR=openai LLM_MODEL=gpt-6-astra \
  dotnet agent/Examples/Gui/bin/Debug/net10.0/Gui.dll \
  --billing codex --codex-auth-file "$HOME/.codex/auth.json" \
  --data-dir "$work" --port 8099
```

Choose an unused owned port; do not replace a running application. In Codex mode,
public account controls are disabled and explain that Codex owns renewal. Guarded
server routes refuse those operations too: disabling a button is not a security
boundary. Explicit Codex startup skips the public credential store entirely,
even if the process inherited an unrelated `EN_CREDENTIALS_DIR`. It neither reads
that store's saved selection nor mutates the running actor when login state changes.
The existing CLI `auth` commands remain public-OAuth commands, not Codex operations.

To leave the detour, explicitly launch with `--billing chatgpt`, your public
`--credentials-dir` and `--account`, and no Codex base-URL override. That keeps
Chapter16's public flow and store. Select `--billing api` only when you intend
API-key funding. Neither direction copies credentials between applications.

### Source map

| Responsibility | C# source under `agent` |
| --- | --- |
| Shared credential owner, pair and safe failure | `Common/Codex.cs` |
| Fresh reads, endpoint validation, relationships and cleanup | `Auth/Codex.cs` |
| Billing vocabulary and configuration/funding contract | `Common/Values.cs`, `Serialization/Values.cs` |
| HTTP ownership, paired headers and retry separation | `Common/Owners.cs`, `Engine/Engine.cs` |
| Responses projection and terminal parsing | `Engine/Render.cs`, `Engine/Responses.cs`, `Engine/Streaming.cs` |
| Safe actor narration and root teardown | `Agent/Actor.cs`, `Application/Ensemble.cs` |
| Human selection and account display | `Cli/Program.cs`, `Examples/Gui/Program.cs`, `Gui/Server/Auth.cs`, `Gui/wwwroot/auth.js` |
| Real components with a boundary handler fake | `Tests/CodexTests.cs` |

There is no new model scheduler, History owner, usage meter or tool loop. The
request remains a frozen value passed to the existing Engine. The source split
makes the shared contract inspectable in Common and the implementation inspectable
in its responsible module, rather than hiding policy in UI glue.

## 24.3 Taking a measurement in C#

Do this with the account holder, not as an unattended credential-discovery task.
Chapter 16 supplies the human `auth status`, `auth login` and `auth models`
commands and their private-directory setup. Use those commands to establish the
approved account and discover a model actually visible to it. A model name in an
old table is neither current availability nor permission to use it.

For the joint probe, agree on a small request budget before sending. Three
attempts are a useful first observation: one candidate warm-up and two repeats.
An incomplete or unmeasured attempt still consumes that agreed request budget.
They are not enough to establish a service-wide guarantee. Use one model, fixed
reasoning/settings, a fixed harmless reference prefix, and a short requested
answer. Meet the selected model's documented minimum cacheable length; do not
assume that a byte count or the old 4,998-token example establishes eligibility.
Keep message boundaries and any tool definitions stable. Append changing text
after the reusable material rather than inserting it ahead of the prefix.

Use `--billing chatgpt --surface responses`, the explicitly approved
`--credentials-dir` and account, and a fresh owned data directory. Leave the
public base URL at its default. Do not use `--no-stream` for this OAuth route.
The CLI already accepts `--cache-lens DIR` and `--prompt-cache-key KEY`; a stable,
nonsecret key can make the comparison reproducible, but the current guide says
its routing role varies by model. It is not a cache switch or a hit guarantee.
A clean probe should not activate recall, compaction or tools that unexpectedly
change the prefix. It need not repeat all earlier chapter exercises.

Keep the measurement record small:

| Record | Why it matters |
| --- | --- |
| Actual model, route, funding mode and request settings | Avoid comparing different configurations. Never record the bearer. |
| Stable-prefix bytes and message boundaries | Explain what was held constant; bytes are not tokens. |
| Terminal success or explicit failure | Only completed requests supply successful usage observations. |
| Total input and reported cached-read tokens | Compute reuse from provider counts, not a predicted prefix ratio. |
| Any reported cache-write fields and latency | Distinguish warming, reuse and elapsed time without inventing cost. |

The existing Engine-owned `CacheLens` saves the current and previous wire/body
projections and logs byte-prefix predictions separately from measured reuse.
Those captures can contain prompt content: use harmless test material and an
owned private output directory. They are not a credential store. Missing usage
remains unknown. A failed or interrupted stream must not become a fabricated
zero-hit successful request.

There is a specific limit in the current C# parser. `Engine/Responses.cs` splits
`input_tokens_details.cached_tokens` from total input, but does not separately
classify the newer `cache_write_tokens` and per-lifetime write fields. The lens
therefore does **not** establish their absence. For a model reporting them, retain
only the relevant raw terminal usage fields in the bounded probe record; do not
claim the existing price estimate is a complete bill. Plan usage is not an API
invoice in any case. This is a documented measurement limitation, not a reason
to guess prices or expand this optional chapter into a pricing-system rewrite.

The current [prompt caching guide](https://developers.openai.com/api/docs/guides/prompt-caching)
describes model-dependent minimums, message-boundary matching, cache writes and
key behavior. Recheck it when running the exercise. `store:false` does not by
itself establish whether prompt caching works. Conversely, a high byte-prefix
prediction does not establish that provider cache routing reused that prefix.

If the two warm repeats miss, preserve the request settings and terminal usage,
check eligibility and stability, and decide with the human whether another small
probe is justified. Do not retry indefinitely or treat one small sample as proof
that every public OAuth request is broken. If the test cannot run, write
**untested**, not **fixed**, **broken**, or **passed**.

## 24.4 What the earlier detour taught us

The following is historical implementation evidence, not the C# exercise above.
The Go adapter selected a separate `codex` connection, reread a human-selected
Codex credential file before each request, and left renewal to Codex. It refused
redirects and incompatible requests and did not fall back to another payer.
Its old environment variables and file-discovery defaults are not C# features.
No authorization to access those files follows from reading this account.

The first implementation answered correctly and still missed the cache. An
actual terminal session created a Python function, ran its assertion and
submitted the result. All three requests reported zero cached tokens. A second
run carried a longer stable reference and also reported zero. Merely having a
`prompt_cache_key` in the JSON was insufficient for those runs.

In that implementation, Codex's client source supplied the missing detail:
the backend derived cache affinity from the HTTP `session-id` header. The corrected adapter sent the same stable
identity in that header and in the body. The identity was derived from the
Agent's data directory and model, hashed so the directory itself stays local.
It needs to remain the same across calls; generating a fresh identity for every
request defeats its purpose.

The corrected terminal run used GPT-6 Astra at high reasoning, with a
200-row inert reference to exercise a substantial stable prefix. The task was
to create `triple.py`, assert that `triple(14) == 42`, and submit `LONG_OK`.
The real tool loop made these requests on October 11:

| Requested action | Total input tokens | Cached input tokens |
| --- | ---: | ---: |
| Write the function | 8,241 | 0 |
| Run the assertion | 8,297 | 8,064 |
| Submit the result | 8,351 | 8,192 |

The last two requests reused about 97.2% and 98.1% of their input. The session
finished normally in 7.844 seconds, and a separate execution verified the
generated function. These are measured cache grants during tool use. The
earlier misses remain part of the [implementation record](../docs/edition-2-notes/codex-endpoint-chapter.md),
including the source of the header requirement. This is a bounded successful
run, not a promise of that hit rate on every request.

The lesson is not “always use this private route.” It is that a plausible request
and a correct answer were inadequate evidence. The missing affinity detail only
became visible because we measured the real tool loop. The reverse lesson matters
just as much: once the supported route works, stop maintaining an unnecessary
detour.

## 24.5 The missing seventeen thousand tokens

Suppose we spend most of a turn reading yesterday's instructions. We send them
again, word for word. Why did the cache miss them?

Bill suspected the service left room at the end in case we changed a tool
result. That's a good guess. Ensemble can shorten an old tool result after the
model has read it once. To test the guess we turned that feature off. We still
lost exactly 17,169 tokens on each of five turns. We didn't change a single
item in the old conversation.

Here's how to repeat the arithmetic. In a six-request synthetic Codex run,
subtract the **next** request's cached tokens from the **previous** request's
input tokens. The first request had 67,805 input tokens. The next reported
50,636 cached. Don't subtract from the new input count. That would charge the
cache for missing words it had never seen.

Then we moved a 17,000-word block from `instructions` to the beginning of the
user's text. The difference fell to 168 tokens. That experiment tells us
something about placement. It gives us a terrible implementation. The user
doesn't write the Agent's rules.

### Who said it, and for how long?

OpenAI's [prefix guide](https://developers.openai.com/api/docs/guides/keep-prefix-unchanged)
and [caching guide](https://developers.openai.com/api/docs/guides/prompt-caching)
explain a change beginning with GPT-6.2. The service appends top-level
`instructions` after the input, beyond the reusable part. Moving a key to the
front of a JSON object won't move a token. Put reusable application guidance in
the first **developer** message in the ordered `input` array. Keep the note
for this turn in `instructions`.

Try this small example on paper. The manual says “Report distances in miles.”
Today's note says “Include the return trip.” Leave the note out tomorrow.
What should still be there?

```json
{
  "instructions": "Include the return trip.",
  "input": [
    {"type":"message", "role":"developer", "content":[
      {"type":"input_text", "text":"Report distances in miles."}]},
    {"type":"message", "role":"user", "content":[
      {"type":"input_text", "text":"How far to town?"}]}
  ]
}
```

That's a fragment. Tomorrow the first message still belongs to the developer
and `instructions` is the empty string. We tried explicit cache control on
the subscription route. A block marker alone, explicit options alone and the
two together each got HTTP 400. That doesn't diagnose every possible marker
shape. It does tell us not to depend on those fields here. Leave the existing
cache key alone. Don't borrow Anthropic's markers or try another account.

### Exercise CP24: build the prefix

Start with the supplied **pre-change** Edition 3 library (`fa926c91`), not the
historical chapter endpoint. The public entry points are `Engine.Render` and
`Engine.SavedConfiguration`. Work in the library, never in the grader.

1. In `Engine/Render.cs`, follow `RenderConfigured` from the Responses
   envelope through the choice of primary instructions, tool guidance or
   skill manuals. Use the text **already selected**. Taking the original
   configuration string would silently drop a loaded manual. Don't promote
   dialogue, a tool result or a reminder into the developer's message.
2. In `Common/Media.cs` append `bool CodexDeveloperPrefix = false` to
   the value-like `ModelFeatures` record. Set it true on `gpt-6.3-astra`
   alone in the built-in table. Find the row by name. Both Astras have the
   same context capacity. A configured offering supplies its own value.
   Read the selected configuration's features on each projection. Don't test
   the name in the renderer or remember the first choice on the Agent.
   Require all three: live Responses, Codex billing and the flag. This flag
   says where the initial prompt goes, not whether later system messages or
   temporary context are legal. For nonempty selected guidance,
   prepend one message with the three fields and single block shown above.
   Omit that message for empty guidance. Keep every original input item in
   order. The Engine builds fresh JSON. The Agent still owns History. Loading
   a new manual can change the prefix; an old prefix never grants a tool.
3. Preserve the existing composition of request guidance and goals, in that
   order, separated by two newlines when both exist. Use just that result as
   `instructions`, including `""` when absent. Don't concatenate and then try
   to split on blank lines. Manuals have paragraphs too. Other routes retain
   the old projection, including its two newlines before a nonempty note.
4. Follow the second caller in `Engine/Persistence.cs`. A saved
   `system_prompt` documents the original guidance. It mustn't go blank
   when the live envelope changes. An empty note doesn't identify a save:
   most ordinary requests have no note. Keep the old documentary projection. If
   you distinguish the two uses with a parameter, change the matching partial
   declaration in `Common/Owners.cs` as well. No new stored state is needed.

**Required offline check.** The isolated increment uses the ten retained
CP24 cases, including the earlier Astra and API-key contracts. There are no
chapter-only cases. This is a library exercise, not a reconstruction of
Chapters 1–23. From the supplied project root, with Python 3, .NET 10 SDK
and the prerequisite NuGet packages already cached, run:

```sh
export DOTNET=dotnet  # or the absolute SDK driver path
python3 scripts/grade-codex-prefix/grade.py agent/Ensemble.csproj
```

The first path may point into a read-only grader directory. Supply your own
project as the last argument. Python judges the result; neither C# nor Lyric
implements the checks. A small C# adapter invokes the public library. Build
and execution must exit zero. The adapter reads one JSON array and writes one
JSON object per fixture, one per line, in order. Its stderr must be empty. Compare parsed JSON, ignoring
object key order and formatting, preserving array order and string content.
Inspect `grade.py` for the exact fields. Four cases switch the same Agent between Astra 6.3, Astra 6 and two
offerings with the same synthetic wire name but opposite flags. Expect ten
`PASS CP24/` lines and
exit zero. An implementation with the new field but the old projection fails with
`wrong message count`. The unmodified starter lacks the new field. A broken build
isn't evidence of that defect. For the shared checkout also run the existing
cumulative `make test` with `DOTNET` and `GO` set for your installation.

### Take it for a Spin

For an external grader, replace `scripts/grade-codex-prefix` in `PYTHONPATH`
with the directory containing `grade.py` and `Adapter.cs`. From the same
project root with `DOTNET` set, look at the actual JSON for an
Agent with a manual. This uses disposable build files, no token and no
provider request. The collector removes its temporary directory on exit.

```sh
PYTHONPATH=scripts/grade-codex-prefix python3 -B - <<'PY'
from grade import collect
from pathlib import Path
turns = collect(Path('agent/Ensemble.csproj'))[1]
for key in ('first', 'second', 'replay'):
    wire = turns[key]
    print(wire['input'][0]['role'], repr(wire['instructions']))
PY
```

Expect `developer` three times. The notes are `''`, `'Only this turn'` and
`''`. Try explaining why the second request didn't alter the third.

The live follow-up used the same wire format before we replaced a model-name
check with the capability. We tested switching offline. With the new developer
message the first
request still took 67,805 input tokens. The next reported 67,802 cached.
Across the five warm requests, total cached divided by total input went from
74.36% to 98.95% with shortening off and from 73.95% to 98.90% with it on.
Shortening two results still cost us reuse at those sites. These are Codex
usage reports for one synthetic workload, not a guarantee about charges,
answer quality or tomorrow's cache.

## 24.6 Where this execution stops, and where the book continues

The optional Codex path is working through the actual C# application. It remains
a separate, explicitly selected grant using a backend that can change; it is not
a replacement for the documented public OAuth contract. A correct answer,
successful login or plausible affinity header remains weaker evidence of reuse
than terminal usage.

Tests also establish the less visible behavior: paired rereads after replacement,
malformed/duplicate/oversized-file refusal, safe cancellation and destruction,
redacted actor errors, no retry on Codex401/429/redirect, and no successful usage
for incomplete streams. Host checks establish selection, public-store separation
and displayed funding. They do not make a security audit, a billing guarantee,
a live GUI test or a claim that every provider will behave well tomorrow.

The chapter's end condition is not “we have a workaround, therefore keep it
forever.” When the public route gives satisfactory measured reuse for the intended
workload, prefer it and retire unnecessary detours. Until then, preserve a clear
escape hatch without silently changing who pays. Chapter30 records a different
kind of failure: the gap between a patch, a passing test and the application a
person actually uses. Gateway and Goals continue on the same ownership model.
