using System.Text.Json;
using System.Text.Json.Nodes;
namespace Ensemble;

public sealed partial class Engine
{
    public partial JsonObject Render(Context context, string requestInstruction)
    {
        return Render(context, requestInstruction, false);
    }

    internal partial JsonObject Render(Context context, string requestInstruction, bool automaticGoalReminder)
    {
        return RenderConfigured(context, Parent().Configuration(), requestInstruction, automaticGoalReminder, documentary: false);
    }

    private partial JsonObject RenderConfigured(Context context, Configuration config,
        string requestInstruction, bool automaticGoalReminder, bool documentary)
    {
        if (!config.Features.Ephemera && context.Ephemeral.Length > 0)
            throw new InvalidOperationException("This model does not support ephemera.");
        var entries = Project(context, config, out var cacheBoundary, out var ephemeral);
        var imageBudget = new ImageRequestBudget();
        var request = config.Vendor switch
        {
            Vendor.Anthropic => RenderAnthropic(entries, config, cacheBoundary, ephemeral, imageBudget),
            Vendor.OpenAI => config.Surface == Surface.Responses ? RenderResponses(entries, config, imageBudget) : RenderOpenAI(entries, config, imageBudget),
            Vendor.Gemini => RenderGemini(entries, config, imageBudget),
            _ => throw new ArgumentException("Unknown vendor")
        };
        // Memory writing is bounded by requests and tool batches, not by a
        // small ordinary-chat output cap which could truncate a durable note.
        if (Parent().IsMemoryCompressor())
        {
            if (config.Vendor == Vendor.Anthropic)
            {
                request["max_tokens"] = Math.Max(config.MaxOutputTokens ?? 16384, 16384);
            }
            else if (config.Surface != Surface.Responses)
            {
                request.Remove("max_completion_tokens");
            }
        }
        AddStreamingOptions(request, config);
        var skills = context.Dialogue.SelectMany(entry => entry.Parts).OfType<SkillPart>().ToArray();
        var enabled = context.EnabledTools(config);
        var eager = context.Dialogue.FirstOrDefault(entry => entry.Parts.Any(part => part is SkillPart))?
            .Parts.OfType<SkillPart>().Where(skill => !skill.Pending && config.AllowsSkill(skill.Name))
            .SelectMany(skill => skill.Tools).ToHashSet(StringComparer.Ordinal) ?? enabled.ToHashSet(StringComparer.Ordinal);
        bool deferred = config.DeferredTools && skills.Length > 0 && Parent().SkillManager() is not null;
        var tools = RequestTools(context, config);
        if (tools.Length > 0)
        {
            var declarations = new JsonArray();
            foreach (var tool in tools)
            {
                var declaration = tool.Declaration(config.Vendor, config.ToolSchemas);
                if (config.Surface == Surface.Responses)
                {
                    declaration = declaration["function"]!.DeepClone().AsObject();
                    declaration["type"] = "function";
                    // Responses may normalize omitted strict into required optional fields.
                    // Preserve our schema; Ensemble still validates arguments before effects.
                    declaration["strict"] = false;
                }
                if (deferred && !eager.Contains(tool.Name()))
                {
                    declaration["defer_loading"] = true;
                }
                declarations.Add(declaration);
            }
            request["tools"] = config.Vendor == Vendor.Gemini
                ? new JsonArray(new JsonObject { ["functionDeclarations"] = declarations })
                : config.Billing is BillingMode.ChatGptPlan or BillingMode.Codex
                    ? new JsonArray(new JsonObject
                    {
                        ["type"] = "namespace",
                        ["name"] = "ensemble",
                        ["description"] = "Ensemble tools",
                        ["tools"] = declarations
                    })
                    : declarations;
        }
        if (tools.Length > 0 || skills.Length > 0)
        {
            string instructions = ProjectInstructions(context, config, tools.Length > 0);
            if (config.Vendor == Vendor.Anthropic)
            {
                request["system"] = instructions;
            }
            else if (config.Surface == Surface.Responses)
            {
                request["instructions"] = instructions;
            }
            else if (config.Vendor == Vendor.OpenAI)
            {
                request["messages"]![0]!["content"] = instructions;
            }
            else
            {
                request["systemInstruction"] = new JsonObject
                {
                    ["parts"] = new JsonArray(TextBlock(instructions, false))
                };
            }
        }
        string goal = Parent().GoalInstruction(automaticGoalReminder);
        if (goal.Length != 0)
        {
            requestInstruction = requestInstruction.Length == 0 ? goal : requestInstruction + "\n\n" + goal;
        }
        // Codex Astra 6.3 puts top-level instructions beyond the reusable prefix.
        // Move only the selected durable guidance, never user data or a goal.
        // A saved configuration describes that guidance, not its wire position.
        if (!documentary && config.Surface == Surface.Responses
            && config.Billing == BillingMode.Codex && config.Features.CodexDeveloperPrefix)
        {
            string stable = request["instructions"]!.GetValue<string>();
            if (stable.Length > 0)
            {
                var block = new JsonObject { ["type"] = "input_text", ["text"] = stable };
                var prefix = new JsonObject
                {
                    ["type"] = "message",
                    ["role"] = "developer",
                    ["content"] = new JsonArray(block)
                };
                request["input"]!.AsArray().Insert(0, prefix);
            }
            request["instructions"] = requestInstruction;
        }
        else if (requestInstruction.Length > 0)
        {
            // Append to the already-selected primary/tool guidance. No entry is
            // inserted into dialogue, so signed/opaque blocks remain untouched.
            if (config.Vendor == Vendor.Anthropic)
            {
                request["system"] = request["system"]!.GetValue<string>() + "\n\n" + requestInstruction;
            }
            else if (config.Surface == Surface.Responses)
            {
                request["instructions"] = request["instructions"]!.GetValue<string>() + "\n\n" + requestInstruction;
            }
            else if (config.Vendor == Vendor.OpenAI)
            {
                var primary = request["messages"]![0]!;
                primary["content"] = primary["content"]!.GetValue<string>() + "\n\n" + requestInstruction;
            }
            else
            {
                request["systemInstruction"]!["parts"]!.AsArray().Add(TextBlock(requestInstruction, false));
            }
        }
        if (config.CacheBreakpoints)
        {
            // Select only after the final deferred catalog and SYSTEM content.
            // A deferred tool cannot legally carry an Anthropic cache marker.
            var lastEager = request["tools"]?.AsArray().OfType<JsonObject>()
                .LastOrDefault(tool => tool["defer_loading"]?.GetValue<bool>() != true);
            if (lastEager is not null)
            {
                MarkCache(lastEager);
            }
            string instructions = request["system"]!.GetValue<string>();
            if (instructions.Length > 0)
            {
                var system = TextBlock(instructions, true);
                MarkCache(system);
                request["system"] = new JsonArray(system);
            }
        }
        if (config.Billing == BillingMode.Codex)
        {
            // Required by this endpoint; no media/reasoning capability is inferred.
            request["stream"] = true;
            request["prompt_cache_key"] = config.PromptCacheKey.Length == 0
                ? codexSessionID : config.PromptCacheKey;
        }
        else if (config.PromptCacheKey.Length > 0)
        {
            request["prompt_cache_key"] = config.PromptCacheKey;
        }
        return request;
    }

    internal partial string ProjectInstructions(Context context)
    {
        var config = Parent().Configuration();
        return ProjectInstructions(context, config, RequestTools(context, config).Length > 0);
    }

    private partial string ProjectInstructions(Context context, Configuration config, bool hasTools)
    {
        var skills = context.Dialogue.SelectMany(entry => entry.Parts).OfType<SkillPart>().ToArray();
        // Retained manuals replace primary/tool guidance exactly as in Render.
        // Pending manuals remain readable even when their grants are revoked.
        if (skills.Length > 0)
        {
            var enabled = context.EnabledTools(config);
            return string.Join("\n\n", skills.OrderByDescending(skill => skill.Primary)
                .Select(skill => (skill.Pending
                    ? $"[Pending unload: {skill.Name}. This manual grants no tools; use current tool declarations.]\n"
                    : "") + skill.ProjectBody(enabled)));
        }
        if (!hasTools)
        {
            return config.PrimaryInstructions;
        }
        return config.PrimaryInstructions
            + "\n\nBefore each tool batch, give a concise user-visible explanation of what you will do and why. "
            + "Use the declared tools to inspect and change the workspace. "
            + "Report tool failures honestly; do not invent results. "
            + "Shell state does not persist between calls. "
            + "Every ordinary tool returns a job report. "
            + "A running job is not failure: retain its handle and use wait_for_job. "
            + "Polling delay never cancels work. "
            + "send_input submits a line to a PTY and adds newline if missing. "
            + "Only kill_job or shutdown cancels work. "
            + "tool_limits sets observation options for the very next call, including controls, which reports consumption. "
            + "Full output is retained at output_path; inline truncation does not stop the job.";
    }

    private partial Tool[] RequestTools(Context context, Configuration config)
    {
        var skills = context.Dialogue.SelectMany(entry => entry.Parts).OfType<SkillPart>().ToArray();
        var enabled = context.EnabledTools(config);
        bool deferred = config.DeferredTools && skills.Length > 0 && Parent().SkillManager() is not null;
        IReadOnlySet<string> declared = deferred
            ? Parent().SkillManager()!.CatalogTools(context).ToHashSet(StringComparer.Ordinal)
            : enabled;
        return Parent().Tools().Where(tool => (tool.Name() != "goal_control" || Parent().GoalAvailable(context))
            && config.AllowsTool(tool.Name())
            && (tool.Name() is not ("list_displays" or "screenshot" or "offer_work_product") || enabled.Contains(tool.Name()))
            && !Parent().IsAutomaticTool(tool.Name())
            && ((skills.Length == 0 && Parent().SkillManager() is null) || declared.Contains(tool.Name()))).ToArray();
    }

    // Correlate occurrences, not globally unique IDs: vendors may reuse an ID in a
    // later completed exchange. Refuse ambiguous/foreign results instead of guessing.
    // This disposable projection moves complete result groups ahead of interleaved
    // human messages. Neither the entries nor their immutable parts are changed.
    private List<Entry> Project(Context context, Configuration config, out Entry? cacheBoundary, out Entry? ephemeral)
    {
        var entries = context.Dialogue.Where(entry => !entry.Parts.Any(part => part is SkillPart)).ToArray();
        var revoked = context.RevokedTools(config);
        var pending = new Dictionary<string, (int Index, ToolCallPart Call)>(StringComparer.Ordinal);
        var results = new Dictionary<(int Index, string ID), ToolResultPart>();
        for (int i = 0; i < entries.Length; i++)
        {
            CheckMedia(entries[i].Parts, config, actor: entries[i].Actor);
            foreach (var part in entries[i].Parts)
            {
                if (part is ToolCallPart call)
                {
                    if (entries[i].Actor != Actor.Agent || !pending.TryAdd(call.CallID, (i, call)))
                    {
                        throw new FormatException("Ambiguous tool call identity");
                    }
                }
                if (part is ToolResultPart result)
                {
                    if (!pending.Remove(result.CallID, out var match))
                    {
                        throw new FormatException("Tool result has no unambiguous preceding call");
                    }

                    // A historical discovery result is evidence, not a permanent
                    // capability. Filter only the disposable request projection.
                    // Work-product, directory and file display evidence stay in History,
                    // not in provider requests or their model output budget.
                    var projectedResult = new ToolResultPart(result.CallID, result.Parts,
                        result.IsError, result.Job, result.ToolReferences.Where(name =>
                            config.AllowsTool(name)
                            && (name != "goal_control" || Parent().GoalAvailable(context))
                            && !revoked.Contains(name)));
                    results.Add((match.Index, result.CallID), projectedResult);
                }
            }
        }
        var projected = new List<Entry>();
        foreach (var memory in context.Memories)
        {
            // Disk and model-authored text is DATA. Never raise it to system or
            // developer authority, and never interpret it as declarations/grants.
            string label = memory.Band switch
            {
                MemoryBand.Soul => "SOUL",
                MemoryBand.Memory => "MEMORY",
                MemoryBand.Archive64 => "64x",
                MemoryBand.Archive8 => "8x",
                MemoryBand.Session => "session",
                _ => throw new InvalidOperationException("Unknown memory band")
            };
            string stamp = memory.Timestamp.ToString("O", System.Globalization.CultureInfo.InvariantCulture);
            string header = $"[Memory data: {label}; {stamp}]\n";
            projected.Add(new Entry(0, Actor.Human, [new TextPart(header + memory.Text)]));
        }
        // The newest surviving checkpoint wins; without one, the last
        // projected memory block is the stable-prefix boundary. Both are
        // temporary Entry identities, not extra canonical marker state.
        cacheBoundary = projected.LastOrDefault();
        ephemeral = null;
        for (int i = 0; i < entries.Length; i++)
        {
            var entry = entries[i];
            var retained = entry.Parts.Where(p => p is not ToolResultPart)
                .Select(p => p switch
                {
                    // The cut removes the successful tool receipt but keeps
                    // earlier narration. Preserve completion semantics so an
                    // "I will checkpoint" promise cannot masquerade as pending work.
                    HandoffPart note => new TextPart(
                        "[Completed micro_handoff checkpoint]\n"
                        + "This checkpoint has already been recorded and its context cut applied. "
                        + "Continue from the note below; do not repeat the handoff merely to carry it out.\n\n"
                        + note.Text),
                    RecallPart recall => new TextPart(recall.Attachment.Text),
                    _ => p
                }).ToArray();
            if (retained.Length > 0)
            {
                var retainedEntry = new Entry(entry.Seq, entry.Actor, retained);
                projected.Add(retainedEntry);
                if (entry.Parts.Any(part => part is HandoffPart))
                {
                    cacheBoundary = retainedEntry;
                }
            }

            var group = new List<Part>();
            foreach (var call in entry.Parts.OfType<ToolCallPart>())
            {
                if (!results.TryGetValue((i, call.CallID), out var result))
                {
                    result = new ToolResultPart(call.CallID,
                        [new TextPart("No result was recorded; execution outcome unknown.")],
                        isError: true);
                }
                group.Add(result);
            }

            if (group.Count > 0)
            {
                projected.Add(new Entry(entry.Seq, Actor.Tool, group));
            }
        }
        CheckMedia(context.Ephemeral, config);
        if (context.Ephemeral.Length > 0)
        {
            ephemeral = new Entry(0, Actor.Human, context.Ephemeral);
            projected.Add(ephemeral);
        }

        return projected;
    }

    // Anthropic uses typed blocks; Gemini uses an object with only text.
    private static JsonObject TextBlock(string text, bool anthropic)
    {
        var block = new JsonObject();
        if (anthropic)
        {
            block["type"] = "text";
        }
        block["text"] = text;
        return block;
    }

    private JsonArray AnthropicParts(IEnumerable<Part> parts, Provenance target, ImageRequestBudget budget, bool deferred = false)
    {
        var blocks = new JsonArray();
        foreach (var p in parts)
        {
            switch (p)
            {
                case TextPart t:
                    blocks.Add(TextBlock(t.Text, true));
                    break;
                case BlobPart blob:
                    blocks.Add(AnthropicBlob(blob, budget));
                    break;
                case RedactedPart r:
                    blocks.Add(TextBlock(JsonCodec.Text([r]), true));
                    break;
                case OpaquePart o when o.From.Matches(target):
                    blocks.Add(JsonCodec.Canonical(o.Data));
                    break;
                case ToolCallPart t:
                    var call = new JsonObject
                    {
                        ["type"] = "tool_use",
                        ["id"] = t.CallID,
                        ["name"] = t.Name,
                        ["input"] = JsonCodec.Canonical(t.Args)
                    };
                    CopyOpaque(t, target, call);
                    blocks.Add(call);
                    break;
                case ToolResultPart t:
                    // Canonical results remain intact. Even old/replayed discovery
                    // metadata cannot advertise automatic tools to the model.
                    var references = t.ToolReferences.Where(name => !Parent().IsAutomaticTool(name)).ToArray();
                    blocks.Add(new JsonObject
                    {
                        ["type"] = "tool_result",
                        ["tool_use_id"] = t.CallID,
                        ["content"] = deferred && references.Length > 0
                            ? new JsonArray(references.Select(name => (JsonNode)new JsonObject
                            {
                                ["type"] = "tool_reference",
                                ["tool_name"] = name
                            }).ToArray())
                            : AnthropicParts(t.Parts, target, budget),
                        ["is_error"] = t.IsError
                    });
                    break;
            }
        }
        return blocks;
    }

    // Extra provider fields may accompany a matching call, but cannot override
    // its semantic ID, name, or arguments. Gemini's scalar signature is handled
    // separately because it belongs beside functionCall, not inside it.
    private static void CopyOpaque(ToolCallPart call, Provenance target, JsonObject into)
    {
        if (!call.From.Matches(target) || call.Opaque is not JsonElement opaque)
        {
            return;
        }

        if (opaque.ValueKind != JsonValueKind.Object)
        {
            throw new FormatException("Per-call opaque material must be an object");
        }

        foreach (var field in opaque.EnumerateObject())
        {
            if (into.ContainsKey(field.Name))
            {
                throw new FormatException("Opaque material conflicts with semantic call fields");
            }

            into[field.Name] = JsonCodec.Canonical(field.Value);
        }
    }

    // Anthropic places tool results in user messages. Merge adjacent same-role
    // entries while preserving the required result-before-text order.
    private JsonObject RenderAnthropic(List<Entry> entries, Configuration config, Entry? cacheBoundary, Entry? ephemeral, ImageRequestBudget budget)
    {
        var messages = new JsonArray();
        var target = config.Target();
        // These tags are temporary projection identities, not canonical data or
        // provider fields. Moving nodes during merging keeps the tags accurate.
        var transientBlocks = new HashSet<JsonObject>();
        var boundaryBlocks = new HashSet<JsonObject>();
        foreach (var entry in entries)
        {
            var blocks = AnthropicParts(entry.Parts, target, budget, config.DeferredTools);
            if (blocks.Count == 0)
            {
                continue;
            }
            foreach (var block in blocks.OfType<JsonObject>())
            {
                if (ReferenceEquals(entry, ephemeral))
                {
                    transientBlocks.Add(block);
                }
                if (ReferenceEquals(entry, cacheBoundary))
                {
                    boundaryBlocks.Add(block);
                }
            }
            var role = entry.Actor == Actor.Agent ? "assistant" : "user";
            if (messages.LastOrDefault() is JsonObject previous && previous["role"]!.GetValue<string>() == role)
            {
                var content = (JsonArray)previous["content"]!;
                foreach (var block in blocks.ToArray())
                {
                    blocks.Remove(block);
                    content.Add(block);
                }
                if (role == "user")
                {
                    // All results precede ordinary text in a merged user turn.
                    // Sort the actual nodes, not copies that lose boundary tags.
                    var sorted = content.OrderBy(block =>
                        block?["type"]?.GetValue<string>() == "tool_result" ? 0 : 1).ToArray();
                    content.Clear();
                    foreach (var block in sorted)
                    {
                        content.Add(block);
                    }
                }
            }
            else
            {
                messages.Add(new JsonObject { ["role"] = role, ["content"] = blocks });
            }
        }
        if (config.CacheBreakpoints)
        {
            JsonObject? lastStable = null;
            JsonObject? lastBoundary = null;
            var finalBlocks = messages.OfType<JsonObject>().SelectMany(message =>
                message["content"]!.AsArray().OfType<JsonObject>());
            foreach (var block in finalBlocks)
            {
                // Markers cover prefixes. If sorting moved transient content
                // earlier, no later stable block is a safe cache boundary.
                if (transientBlocks.Contains(block))
                {
                    break;
                }
                if (CacheableBlock(block))
                {
                    lastStable = block;
                    if (boundaryBlocks.Contains(block))
                    {
                        lastBoundary = block;
                    }
                }
            }
            if (lastBoundary is not null)
            {
                MarkCache(lastBoundary);
            }
            if (lastStable is not null)
            {
                MarkCache(lastStable);
            }
        }
        return new JsonObject
        {
            ["model"] = config.Model,
            // Thinking consumes this allowance too; leave room to finish an answer or tool call.
            ["max_tokens"] = config.MaxOutputTokens ?? 16384,
            ["system"] = config.PrimaryInstructions,
            ["messages"] = messages
        };
    }

    // Chat Completions uses a separate tool role and JSON arguments encoded as
    // a string. Canonical preserves number tokens before that string is produced.
    private JsonObject RenderOpenAI(List<Entry> entries, Configuration config, ImageRequestBudget budget)
    {
        var messages = new JsonArray { new JsonObject { ["role"] = "system",
["content"] = config.PrimaryInstructions } };
        var target = config.Target();
        foreach (var entry in entries)
        {
            foreach (var result in entry.Parts.OfType<ToolResultPart>())
            {
                messages.Add(new JsonObject
                {
                    ["role"] = "tool",
                    ["tool_call_id"] = result.CallID,
                    ["content"] = (result.IsError ? "Tool error: " : "") + JsonCodec.Text(result.Parts)
                });
            }

            var calls = new JsonArray();
            foreach (var call in entry.Parts.OfType<ToolCallPart>())
            {
                var value = new JsonObject
                {
                    ["id"] = call.CallID,
                    ["type"] = "function",
                    ["function"] = new JsonObject
                    {
                        ["name"] = call.Name,
                        ["arguments"] = JsonCodec.Canonical(call.Args)?.ToJsonString() ?? "null"
                    }
                };
                CopyOpaque(call, target, value);
                calls.Add(value);
            }
            var text = JsonCodec.Text(entry.Parts.Where(p => p is not ToolResultPart));
            var opaque = entry.Parts.OfType<OpaquePart>().Where(p => p.From.Matches(target)).ToArray();
            bool hasMedia = entry.Parts.Any(p => p is BlobPart);
            if (text.Length == 0 && calls.Count == 0 && opaque.Length == 0 && !hasMedia && !entry.Parts.Any(p => p is TextPart))
            {
                continue;
            }

            var message = new JsonObject
            {
                ["role"] = entry.Actor == Actor.Agent ? "assistant" : entry.Actor == Actor.System ? "system" : "user",
                ["content"] = text
            };
            if (calls.Count > 0)
            {
                message["tool_calls"] = calls;
            }
            // Reasoning belongs on the assistant message, never in content[].
            var contentOpaque = opaque.Where(part => !ReplayChatReasoning(part, message)).ToArray();
            // Other non-text blocks retain their shape only on their source model.
            if (contentOpaque.Length > 0 || hasMedia)
            {
                var content = new JsonArray();
                foreach (var p in entry.Parts)
                {
                    if (p is TextPart t)
                    {
                        content.Add(new JsonObject
                        {
                            ["type"] = "text",
                            ["text"] = t.Text
                        });
                    }
                    else if (p is RedactedPart redacted)
                    {
                        content.Add(new JsonObject
                        {
                            ["type"] = "text",
                            ["text"] = JsonCodec.Text([redacted])
                        });
                    }
                    else if (p is BlobPart blob)
                    {
                        content.Add(OpenAIBlob(blob, budget));
                    }
                    else if (p is OpaquePart o && contentOpaque.Contains(o))
                    {
                        content.Add(JsonCodec.Canonical(o.Data));
                    }
                }

                message["content"] = content;
            }
            messages.Add(message);
        }
        return new JsonObject
        {
            ["model"] = config.Model,
            // Reasoning and visible completion share this output allowance, not the input window.
            ["max_completion_tokens"] = config.MaxOutputTokens ?? 16384,
            ["messages"] = messages
        };
    }

    // Preserve an object result structurally. Failure wraps rather than edits
    // that object, so an existing field named "error" cannot be overwritten.
    private static JsonObject GeminiResult(ToolResultPart result)
    {
        var text = JsonCodec.Text(result.Parts);
        JsonObject? obj = null;
        try
        {
            obj = JsonNode.Parse(text) as JsonObject;
        }
        catch (JsonException)
        {
            // Plain prose is valid tool output; represent it as a text member.
        }
        if (result.IsError)
        {
            return new JsonObject { ["error"] = obj ?? (JsonNode)new JsonObject { ["text"] = text } };
        }

        return obj ?? new JsonObject { ["text"] = text };
    }

    private static bool GeminiResultHasMedia(IEnumerable<Part> parts)
    {
        foreach (var part in parts)
        {
            if (part is BlobPart)
            {
                return true;
            }
            if (part is ToolResultPart nested && GeminiResultHasMedia(nested.Parts))
            {
                return true;
            }
        }
        return false;
    }

    private JsonObject GeminiFunctionResponse(ToolResultPart result, string name, ImageRequestBudget budget)
    {
        var response = new JsonObject { ["name"] = name, ["id"] = result.CallID };
        if (!GeminiResultHasMedia(result.Parts))
        {
            // Preserve historical object/string/error projection for text-only results.
            response["response"] = GeminiResult(result);
            return response;
        }
        if (result.Parts.Any(part => part is not TextPart and not BlobPart and not RedactedPart))
        {
            throw new NotSupportedException("Gemini image results require flat text, image and redacted parts.");
        }

        var content = new JsonArray();
        var media = new JsonArray();
        foreach (var part in result.Parts)
        {
            if (part is BlobPart blob)
            {
                // Names are local to this response. Never expose a source path
                // or copy bytes into the response JSON as a text placeholder.
                string displayName = "image-" + media.Count;
                var image = GeminiBlob(blob, budget);
                ((JsonObject)image["inlineData"]!)["displayName"] = displayName;
                media.Add(image);
                content.Add(new JsonObject { ["$ref"] = displayName });
            }
            else
            {
                string text = part is TextPart value ? value.Text : JsonCodec.Text([part]);
                content.Add(new JsonObject { ["text"] = text });
            }
        }
        var valueObject = new JsonObject { ["content"] = content };
        response["response"] = result.IsError
            ? new JsonObject { ["error"] = valueObject } : valueObject;
        response["parts"] = media;
        return response;
    }

    // Gemini requires the function name on a response. Recover it from the
    // correlated call; the call ID itself is not a substitute for that name.
    private JsonObject RenderGemini(List<Entry> entries, Configuration config, ImageRequestBudget budget)
    {
        var contents = new JsonArray();
        var target = config.Target();
        var names = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var entry in entries)
        {
            var parts = new JsonArray();
            foreach (var part in entry.Parts)
            {
                switch (part)
                {
                    case TextPart t:
                        var textPart = TextBlock(t.Text, false);
                        if (t.From is not null && t.From.Matches(target) && t.Opaque is JsonElement textSignature)
                        {
                            textPart["thoughtSignature"] = JsonCodec.Canonical(textSignature);
                        }
                        parts.Add(textPart);
                        break;
                    case BlobPart blob:
                        parts.Add(GeminiBlob(blob, budget));
                        break;
                    case RedactedPart r:
                        parts.Add(TextBlock(JsonCodec.Text([r]), false));
                        break;
                    case OpaquePart o when o.From.Matches(target):
                        parts.Add(JsonCodec.Canonical(o.Data));
                        break;
                    case ToolCallPart call:
                        names[call.CallID] = call.Name;
                        var p = new JsonObject
                        {
                            ["functionCall"] = new JsonObject
                            {
                                ["name"] = call.Name,
                                ["id"] = call.CallID,
                                ["args"] = JsonCodec.Canonical(call.Args)
                            }
                        };
                        if (call.From.Matches(target) && call.Opaque is JsonElement signature)
                        {
                            p["thoughtSignature"] = JsonCodec.Canonical(signature);
                        }

                        parts.Add(p);
                        break;
                    case ToolResultPart result:
                        if (!names.TryGetValue(result.CallID, out var name))
                        {
                            throw new FormatException("No name for Gemini function result");
                        }

                        parts.Add(new JsonObject
                        {
                            ["functionResponse"] = GeminiFunctionResponse(result, name, budget)
                        });
                        break;
                }
            }
            if (parts.Count == 0)
            {
                continue;
            }

            var role = entry.Actor == Actor.Agent ? "model" : "user";
            if (contents.LastOrDefault() is JsonObject last && last["role"]!.GetValue<string>() == role)
            {
                foreach (var part in parts)
                {
                    ((JsonArray)last["parts"]!).Add(part!.DeepClone());
                }
            }
            else
            {
                contents.Add(new JsonObject
                {
                    ["role"] = role,
                    ["parts"] = parts
                });
            }
        }
        return new JsonObject
        {
            ["systemInstruction"] = new JsonObject { ["parts"] = new JsonArray(TextBlock(config.PrimaryInstructions, false)) },
            ["contents"] = contents
        };
    }
}
