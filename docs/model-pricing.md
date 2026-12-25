# Model limits and standard token estimates — December 2026

USD per million tokens. Input excludes reads and writes. The two write columns mean
30 minutes / 12 hours for OpenAI and 5 minutes / 1 hour for Anthropic. Carbon
supports implicit caching, not separately priced explicit writes.

| Wire model | Total input per request | Input | Read | Short write | Long write | Output |
|---|---:|---:|---:|---:|---:|---:|
| `gpt-6.3-astra` | ≤272,000 | 8 | 0.40 | 10 | 20 | 40 |
| `gpt-6.3-astra` | >272,000 | 16 | 0.80 | 20 | 40 | 60 |
| `claude-fable-5-2` | all | 8 | 0.20 | 10 | 16 | 40 |
| `claude-opus-5-5` | all | 4 | 0.20 | 5 | 8 | 20 |
| `claude-sonnet-5-5` | all | 2 | 0.10 | 2.50 | 4 | 10 |
| `claude-haiku-5-5` | ≤100,000 | 0.10 | 0.01 | 0.125 | 0.20 | 0.50 |
| `claude-haiku-5-5` | >100,000 | 0.50 | 0.05 | 0.625 | 1 | 2.50 |
| `gemini-4-carbon` | all | 4 | 0.20 | — | — | 20 |

The threshold includes ordinary input, cache reads and writes. It selects the rate
for the whole request, not just the excess. The Engine classifies before summing;
old totals without a band cannot supply one. A known long-write count is a subset
of writes, not extra input. Unknown or inconsistent splits on positive writes,
missing tiers, unmatched model IDs and subscription billing leave COST unknown.
Rates require an API-key identity and an explicit standard tier (`default` for
OpenAI, `standard` for the others). These are reference estimates, not invoices:
no custom or partner prices, discounts, hosted tool charges, batch, fast, priority
or regional adjustments. They do not establish what an intermediary charges.

## Published limits, not generation settings

- [GPT-6.3 Astra](https://developers.openai.com/api/docs/models/gpt-6.3-astra):
  1,050,000 context, 922,000 maximum input and 128,000 maximum output.
  See [cache accounting](https://developers.openai.com/api/docs/guides/prompt-caching).
- [Claude model overview](https://platform.claude.com/docs/en/models/overview):
  all four above advertise 1M context and 128K maximum output. See
  [prices](https://platform.claude.com/docs/en/about-claude/pricing) and
  [Messages usage](https://platform.claude.com/docs/en/api/messages/create).
- [Gemini 4 Carbon](https://aistudio.google.com/docs/models/gemini-4-carbon):
  unified 1,048,576 input plus output; default synchronous output limit 65,536.
  Long decode shares that same window. Output includes thinking. See
  [GenerateContent response metadata](https://ai.google.dev/api/generate-content).

Existing [GPT-4o](https://developers.openai.com/api/docs/models/gpt-4o) and
[mini](https://developers.openai.com/api/docs/models/gpt-4o-mini) rows remain in
`agent/Engine/Prices.cs`. No rate is inferred from a similar model name.
