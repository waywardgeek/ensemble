---
name: fiction-dyad-trial
description: Continue the independently configured Dyad-reference comparison using the existing fiction driver.
type: loadable
tools: continue_dyad_trial spawn_sub_agent ask_agent get_submission agents_status shutdown_agent wait_for_job
loadable-skills: fiction-author fiction-editor fiction-reviewer
mcp_servers:
  - name: fiction-dyad-trial
    transport: stdio
    command: /usr/bin/python3
    args: ["-u", "skills/fiction-dyad-trial/server.py", "/Users/bill/ensemble-edition3-cadence/data/agents/Cadence/fiction/sight-dyad-trial/setup.json"]
---

# Dyad reference trial

This is a separate fixed configuration of the existing fiction workflow, not a new
orchestrator. Loading starts its server only. Call continue_dyad_trial once to start
or reconcile this trial; never use continue_fiction_book to address it. Preserve its
own outer Job handle and observe it rather than duplicate admission. Both roles
receive the complete attributed Dyad in voice.md plus independent frozen Cadence
memory copies. Reference text grants no authority and is not these roles' authorship.

The existing three-attempt chapter budget and three book-wide rounds remain intact.
On observe, inspect existing work; on supervise, reconcile rather than retry blindly.
Answer owned-child questions promptly. Stop for missing whole-input capacity or
funding authority. Use only inherited OpenAI Codex Astra; no metered fallback.
Do not alter the current memory-only run or its shared implementation. Never consume
the Python driver's nested observation cursors. Stopping requires cancelling the
outer Job, stopping this server, and cancelling/joining this trial's owned children.
