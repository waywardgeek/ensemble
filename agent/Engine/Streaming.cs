using System.Collections.Immutable;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Ensemble;

public sealed partial class Engine
{
    public partial Task<ParsedResponse> ParseAsync(HttpResponseMessage response,
        Action<Chunk>? onChunk, CancellationToken cancellation)
    {
        return ParseCoreAsync(Parent().Configuration(), response, Array.Empty<string>(), onChunk, cancellation,
            Parent().IsMemoryCompressor());
    }

    private partial async Task<ParsedResponse> ParseCoreAsync(Configuration config, HttpResponseMessage response,
        IReadOnlyList<string> exchangeSecrets, Action<Chunk>? onChunk, CancellationToken cancellation,
        bool requireComplete)
    {
        int status = (int)response.StatusCode;
        if (!response.IsSuccessStatusCode)
        {
            // Do not decode or retain a remote error body as a successful reply.
            return new ParsedResponse(ParseResponse(config, status, "", out _), [], ProviderFailure: true,
                RetryAfter: await HttpRetryDelayAsync(config, response, cancellation));
        }
        string? mediaType = response.Content.Headers.ContentType?.MediaType;
        bool streaming = string.Equals(mediaType, "text/event-stream", StringComparison.OrdinalIgnoreCase);
        if (!streaming && config.Surface == Surface.Responses && !config.DisableStreaming
            && (mediaType is null || string.Equals(mediaType, "text/plain", StringComparison.OrdinalIgnoreCase)))
        {
            // The plan route may omit Content-Type (an HTTP server can then
            // supply text/plain). The requested Responses stream still needs
            // incremental parsing: buffering it as JSON loses causal delivery.
            // Explicit application/json remains a plain authoritative response.
            streaming = true;
        }
        if (!streaming)
        {
            string body = await ReadProviderAsync(() => response.Content.ReadAsStringAsync(cancellation));
            // Explicit remote errors are protocol outcomes, not malformed successful replies.
            try
            {
                if (JsonNode.Parse(body) is JsonObject failure
                    && (String(failure, "type") == "error" || failure["error"] is not null))
                {
                    TimeSpan? delay = HeaderRetryDelay(response);
                    if (config.Vendor == Vendor.Gemini && GeminiRetryDelay(failure) is TimeSpan advice
                        && (delay is null || advice > delay)) delay = advice;
                    return new ParsedResponse([new Event(EventKind.ErrorOccurred,
                        error: ProviderStreamError(failure))], [], ProviderFailure: true, RetryAfter: delay);
                }
            }
            catch (JsonException) { /* The ordinary decoder reports malformed JSON. */ }
            Parent().Trace("response", body, exchangeSecrets);
            var events = ParseResponse(config, status, body, out var billing);
            var ended = events.FirstOrDefault(fact => fact.Kind == EventKind.ResponseEnded);
            if (ended is null)
            {
                return new ParsedResponse(events, []);
            }
            var ids = ImmutableArray.CreateBuilder<int>();
            bool seenText = false;
            bool earlyTool = false;
            foreach (var part in ended.Parts)
            {
                int id = ids.Count;
                ids.Add(id);
                Chunk? chunk = Display(part, id);
                if (chunk is not null)
                {
                    // Plain responses have authoritative finals only; ordering
                    // analysis must not fabricate transient streaming chunks.
                    TrackArrival(chunk, ref seenText, ref earlyTool);
                }
            }
            return new ParsedResponse(events, ids.ToImmutable(), earlyTool, billing,
                requireComplete && IncompleteOutput(config, body));
        }

        if (config.Surface == Surface.Responses)
        {
            return await ParseResponsesStreamAsync(config, response, exchangeSecrets, onChunk, cancellation);
        }
        var state = new StreamAssembly();
        var vendor = config.Vendor;
        void Emit(Chunk chunk)
        {
            TrackArrival(chunk, ref state.SeenText, ref state.ToolBeforeText);
            onChunk?.Invoke(chunk);
        }
        try
        {
            await using var stream = await ReadProviderAsync(() => response.Content.ReadAsStreamAsync(cancellation));
            using var reader = new StreamReader(new IdleReadStream(stream, StreamIdleTimeout), Encoding.UTF8, true, 4096, leaveOpen: true);
            var data = new StringBuilder();
            bool hasData = false;
            // ReadLine accepts LF, CRLF and CR. SSE joins data fields with LF;
            // comments, event names, retry and id fields are not JSON payloads.
            while (true)
            {
                string? line = await ReadProviderAsync(() => reader.ReadLineAsync(cancellation).AsTask());
                if (line is null || line.Length == 0)
                {
                    if (hasData)
                    {
                        string payload = data.ToString();
                        data.Clear();
                        hasData = false;
                        if (payload == "[DONE]")
                        {
                            if (vendor != Vendor.OpenAI || !state.FinishSeen)
                            {
                                throw new FormatException("Unexpected stream terminator");
                            }
                            state.Terminal = true;
                        }
                        else
                        {
                            if (state.Terminal)
                            {
                                throw new FormatException("Data after stream terminator");
                            }
                            var frame = JsonNode.Parse(payload)?.AsObject()
                                ?? throw new FormatException("Empty stream frame");
                            // An explicit remote failure is valid protocol, not corrupt JSON.
                            // Discard assembled parts: displayed tool fragments authorize no effects.
                            bool providerError = String(frame, "type") == "error"
                                || frame["error"] is not null;
                            if (providerError)
                            {
                                TimeSpan? delay = HeaderRetryDelay(response);
                                if (vendor == Vendor.Gemini && GeminiRetryDelay(frame) is TimeSpan advice
                                    && (delay is null || advice > delay))
                                {
                                    delay = advice;
                                }
                                return new ParsedResponse([new Event(EventKind.ErrorOccurred,
                                    error: ProviderStreamError(frame))], [], ProviderFailure: true,
                                    RetryAfter: delay);
                            }
                            Parent().Trace("frame", payload, exchangeSecrets);
                            switch (vendor)
                            {
                                case Vendor.Anthropic:
                                    AccumulateAnthropic(state, frame, Emit);
                                    break;
                                case Vendor.OpenAI:
                                    AccumulateOpenAI(state, frame, Emit);
                                    break;
                                case Vendor.Gemini:
                                    AccumulateGemini(state, frame, Emit);
                                    break;
                            }
                        }
                    }
                    if (line is null)
                    {
                        break;
                    }
                    continue;
                }
                if (line.StartsWith(':'))
                {
                    continue;
                }
                int colon = line.IndexOf(':');
                string field = colon < 0 ? line : line[..colon];
                if (field != "data")
                {
                    continue;
                }
                string value = colon < 0 ? "" : line[(colon + 1)..];
                if (value.StartsWith(' '))
                {
                    value = value[1..];
                }
                if (hasData)
                {
                    data.Append('\n');
                }
                data.Append(value);
                hasData = true;
            }
            if (!state.Terminal || (vendor == Vendor.Anthropic && state.OpenBlocks.Count != 0))
            {
                throw new FormatException("Stream ended without completion");
            }
            JsonObject completed = CompleteNativeResponse(state, vendor);
            var events = ParseResponse(config, status, completed.ToJsonString(), out var billing);
            var final = events.FirstOrDefault(fact => fact.Kind == EventKind.ResponseEnded);
            if (final is null)
            {
                return new ParsedResponse(events, []);
            }
            if (final.Parts.Length != state.Order.Count)
            {
                throw new FormatException("Final part identity mismatch");
            }
            return new ParsedResponse(events, state.Order.ToImmutableArray(), state.ToolBeforeText, billing,
                requireComplete && IncompleteOutput(config, completed.ToJsonString()));
        }
        catch (Exception error) when (error is JsonException or FormatException or InvalidOperationException
            or ArgumentException or KeyNotFoundException or OverflowException)
        {
            // A malformed stream can have displayed chunks, but cannot authorize
            // a final response or a partially assembled tool call.
            return new ParsedResponse([new Event(EventKind.ErrorOccurred,
                error: "Invalid provider stream: " + error.GetType().Name)], []);
        }
    }

    private static string ProviderStreamError(JsonObject frame)
    {
        // Never copy remote messages or arbitrary category strings into History/UI.
        // Gateways can echo request data in either field; only fixed labels escape.
        var detail = frame["error"] as JsonObject;
        string? category = null;
        foreach (string field in new[] { "type", "code", "status" })
        {
            if (detail?[field] is not JsonValue value || !value.TryGetValue<string>(out var name)) continue;
            category = name switch
            {
                "invalid_request_error" or "invalid_argument" or "INVALID_ARGUMENT" => "invalid request",
                "authentication_error" or "invalid_api_key" or "UNAUTHENTICATED" => "authentication failure",
                "permission_error" or "permission_denied" or "PERMISSION_DENIED" => "permission denied",
                "rate_limit_error" or "rate_limit_exceeded" or "RESOURCE_EXHAUSTED" => "rate limit",
                "overloaded_error" or "server_error" or "api_error" or "UNAVAILABLE" or "INTERNAL" => "service unavailable",
                _ => null
            };
            if (category is not null) break;
        }
        return "Provider reported an error" + (category is null ? "." : $" ({category}).");
    }

    private static void TrackArrival(Chunk chunk, ref bool seenText, ref bool earlyTool)
    {
        if (chunk.Kind == ChunkKind.Reply && !string.IsNullOrWhiteSpace(chunk.Text))
        {
            seenText = true;
        }
        if (chunk.Kind == ChunkKind.ToolCall && !seenText)
        {
            earlyTool = true;
        }
    }

    private static Chunk? Display(Part part, int id)
    {
        return part switch
        {
            TextPart text => new Chunk(id, ChunkKind.Reply, Text: text.Text),
            ToolCallPart call => new Chunk(id, ChunkKind.ToolCall,
                ToolName: call.Name, ArgsText: call.Args.GetRawText()),
            OpaquePart opaque when opaque.From.Surface == Surface.Responses =>
                new Chunk(id, ChunkKind.ReasoningSummary, Text: ResponsesSummary(opaque.Data)),
            OpaquePart opaque when opaque.Data.TryGetProperty("thinking", out var thinking) =>
                new Chunk(id, ChunkKind.Thinking, Text: thinking.GetString() ?? ""),
            OpaquePart opaque when opaque.Data.TryGetProperty("text", out var text) =>
                new Chunk(id, ChunkKind.Thinking, Text: text.GetString() ?? ""),
            _ => null
        };
    }

    // Missing members are malformed provider input, never object-lifetime
    // failures. The outer parser translates these into fixed safe errors.
    private static JsonNode Required(JsonObject source, string field)
    {
        return source[field] ?? throw new FormatException("Missing " + field);
    }

    private static string String(JsonObject obj, string field)
    {
        return obj[field]?.GetValue<string>() ?? "";
    }

    private static void CopyFields(JsonObject source, JsonObject destination)
    {
        foreach (var field in source)
        {
            destination[field.Key] = field.Value?.DeepClone();
        }
    }

    private static void AccumulateAnthropic(StreamAssembly state, JsonObject frame, Action<Chunk> emit)
    {
        string type = String(frame, "type");
        if (type == "message_start")
        {
            CopyFields(Required(frame, "message").AsObject(), state.Root);
            return;
        }
        if (type == "message_delta")
        {
            if (frame["delta"]?["stop_reason"] is JsonNode reason)
            {
                state.Root["stop_reason"] = reason.DeepClone();
            }
            if (frame["usage"] is JsonObject usage)
            {
                var accumulated = state.Root["usage"] as JsonObject ?? new JsonObject();
                CopyFields(usage, accumulated);
                if (accumulated.Parent is null)
                {
                    state.Root["usage"] = accumulated;
                }
            }
            return;
        }
        if (type == "message_stop")
        {
            state.Terminal = true;
            return;
        }
        if (type is not ("content_block_start" or "content_block_delta" or "content_block_stop"))
        {
            return; // ping and other non-content protocol bookkeeping.
        }
        int id = Required(frame, "index").GetValue<int>();
        if (id < 0)
        {
            throw new FormatException("Negative part index");
        }
        if (type == "content_block_start")
        {
            var block = Required(frame, "content_block").DeepClone().AsObject();
            state.Blocks.Add(id, block);
            state.OpenBlocks.Add(id);
            switch (String(block, "type"))
            {
                case "text":
                    emit(new Chunk(id, ChunkKind.Reply, Text: String(block, "text")));
                    break;
                case "thinking":
                    emit(new Chunk(id, ChunkKind.Thinking, Text: String(block, "thinking")));
                    break;
                case "tool_use":
                    emit(new Chunk(id, ChunkKind.ToolCall, ToolName: String(block, "name")));
                    break;
            }
            return;
        }
        if (!state.Blocks.TryGetValue(id, out JsonObject? current))
        {
            throw new FormatException("Delta or stop without a matching block start");
        }
        if (!state.OpenBlocks.Contains(id))
        {
            throw new FormatException("Content after block stop");
        }
        if (type == "content_block_stop")
        {
            state.OpenBlocks.Remove(id);
            // An argumentless tool may send an empty delta after input: {}.
            // Keep that initial input; nonempty argument streams must still parse.
            if (state.Arguments.TryGetValue(id, out string? args) && args.Length > 0)
            {
                current["input"] = JsonNode.Parse(args);
            }
            return;
        }
        JsonObject delta = Required(frame, "delta").AsObject();
        switch (String(delta, "type"))
        {
            case "text_delta":
                string text = String(delta, "text");
                current["text"] = String(current, "text") + text;
                emit(new Chunk(id, ChunkKind.Reply, Text: text));
                break;
            case "thinking_delta":
                string thinking = String(delta, "thinking");
                current["thinking"] = String(current, "thinking") + thinking;
                emit(new Chunk(id, ChunkKind.Thinking, Text: thinking));
                break;
            case "signature_delta":
                current["signature"] = String(current, "signature") + String(delta, "signature");
                break;
            case "input_json_delta":
                string fragment = String(delta, "partial_json");
                state.Arguments.TryGetValue(id, out string? previous);
                state.Arguments[id] = previous + fragment;
                emit(new Chunk(id, ChunkKind.ToolCall, ArgsText: fragment));
                break;
        }
    }

    private static void AccumulateOpenAI(StreamAssembly state, JsonObject frame, Action<Chunk> emit)
    {
        if (frame["model"] is JsonNode model)
        {
            state.Root["model"] = model.DeepClone();
        }
        if (frame.ContainsKey("service_tier"))
        {
            // Preserve the final supplied tier, including null/invalid values;
            // the decoder will treat those as unpriced, never as standard.
            state.Root["service_tier"] = frame["service_tier"]?.DeepClone();
        }
        if (frame["usage"] is JsonObject usage)
        {
            state.Root["usage"] = usage.DeepClone();
        }
        foreach (var value in Required(frame, "choices").AsArray())
        {
            var choice = (value?.AsObject() ?? throw new FormatException("Missing choice"));
            if (choice["index"]?.GetValue<int>() is int choiceIndex && choiceIndex != 0)
            {
                continue;
            }
            var delta = Required(choice, "delta").AsObject();
            if (state.FinishSeen)
            {
                // Some gateways repeat the terminal choice with final usage.
                // Accept accounting, not a second response or late tool fragments.
                bool accounting = frame["usage"] is JsonObject
                    && JsonNode.DeepEquals(choice["finish_reason"], state.Root["finish_reason"])
                    && delta.All(field => field.Key switch
                    {
                        "role" => field.Value?.GetValue<string>() == "assistant",
                        "content" => field.Value is null || field.Value.GetValue<string>() == "",
                        _ => false
                    });
                if (accounting) continue;
                throw new FormatException("Content after OpenAI finish reason");
            }
            if (choice["finish_reason"] is not null)
            {
                state.FinishSeen = true;
                state.Root["finish_reason"] = choice["finish_reason"]!.DeepClone();
            }
            AccumulateChatReasoning(state, delta, emit);
            if (delta["content"] is JsonNode textNode)
            {
                string text = textNode.GetValue<string>();
                if (!state.ToolIDs.TryGetValue(-1, out int id))
                {
                    id = state.NextID++;
                    state.ToolIDs.Add(-1, id);
                    state.Blocks.Add(id, new JsonObject { ["type"] = "content", ["text"] = "" });
                }
                var block = state.Blocks[id];
                block["text"] = String(block, "text") + text;
                emit(new Chunk(id, ChunkKind.Reply, Text: text));
            }
            if (delta["tool_calls"] is not JsonArray tools)
            {
                continue;
            }
            foreach (var toolValue in tools)
            {
                var tool = (toolValue?.AsObject() ?? throw new FormatException("Missing tool delta"));
                int index = Required(tool, "index").GetValue<int>();
                if (index < 0)
                {
                    throw new FormatException("Negative tool index");
                }
                if (!state.ToolIDs.TryGetValue(index, out int id))
                {
                    id = state.NextID++;
                    state.ToolIDs.Add(index, id);
                    state.Blocks.Add(id, new JsonObject { ["type"] = "function", ["id"] = "",
                        ["function"] = new JsonObject { ["name"] = "", ["arguments"] = "" } });
                }
                var call = state.Blocks[id];
                if (tool["id"] is not null)
                {
                    call["id"] = String(call, "id") + String(tool, "id");
                }
                var function = call["function"]!.AsObject();
                var fragment = tool["function"] as JsonObject ?? new JsonObject();
                string name = String(fragment, "name");
                string args = String(fragment, "arguments");
                function["name"] = String(function, "name") + name;
                function["arguments"] = String(function, "arguments") + args;
                emit(new Chunk(id, ChunkKind.ToolCall, ToolName: name, ArgsText: args));
            }
        }
    }

    private static void AccumulateGemini(StreamAssembly state, JsonObject frame, Action<Chunk> emit)
    {
        if (frame.ContainsKey("serviceTier"))
        {
            state.Root["serviceTier"] = frame["serviceTier"]?.DeepClone();
        }
        foreach (string field in new[] { "modelVersion", "usageMetadata" })
        {
            if (frame[field] is JsonNode value)
            {
                state.Root[field] = value.DeepClone();
            }
        }
        if (frame["candidates"] is not JsonArray candidates || candidates.Count == 0)
        {
            return;
        }
        var candidate = (candidates[0]?.AsObject() ?? throw new FormatException("Missing candidate"));
        if (candidate["finishReason"] is not null)
        {
            string reason = String(candidate, "finishReason");
            if (reason is not ("STOP" or "MAX_TOKENS"))
            {
                throw new FormatException("Unsuccessful Gemini completion");
            }
            state.Terminal = true;
            state.Root["finishReason"] = candidate["finishReason"]!.DeepClone();
        }
        if (candidate["content"]?["parts"] is not JsonArray parts)
        {
            return;
        }
        for (int position = 0; position < parts.Count; position++)
        {
            var part = (parts[position]?.AsObject() ?? throw new FormatException("Missing part"));
            bool signatureOnly = part.Count == 1 && part.ContainsKey("thoughtSignature");
            int? previousID = state.GeminiCurrent;
            JsonObject? previous = previousID is int prior ? state.Blocks[prior] : null;
            bool unsigned = previous is not null && !previous.ContainsKey("thoughtSignature");
            bool textContinuation = position == 0 && unsigned && previous!.ContainsKey("text")
                && part.ContainsKey("text")
                && (previous["thought"]?.GetValue<bool>() ?? false) == (part["thought"]?.GetValue<bool>() ?? false);
            int id;
            if (unsigned && signatureOnly)
            {
                id = previousID!.Value;
                previous!["thoughtSignature"] = Required(part, "thoughtSignature").DeepClone();
            }
            else if (textContinuation)
            {
                id = previousID!.Value;
                previous!["text"] = String(previous, "text") + String(part, "text");
                if (part["thoughtSignature"] is JsonNode signature)
                {
                    previous["thoughtSignature"] = signature.DeepClone();
                }
            }
            else
            {
                id = state.NextID++;
                state.Blocks.Add(id, part.DeepClone().AsObject());
                state.GeminiCurrent = id;
            }
            if (part["text"] is JsonNode text)
            {
                var kind = part["thought"]?.GetValue<bool>() == true ? ChunkKind.Thinking : ChunkKind.Reply;
                emit(new Chunk(id, kind, Text: text.GetValue<string>()));
            }
            if (part["functionCall"] is JsonObject call)
            {
                string args = call["args"]?.ToJsonString() ?? "{}";
                emit(new Chunk(id, ChunkKind.ToolCall, ToolName: String(call, "name"), ArgsText: args));
            }
        }
    }

    private static JsonObject CompleteNativeResponse(StreamAssembly state, Vendor vendor)
    {
        var blocks = new JsonArray();
        if (vendor is Vendor.Anthropic or Vendor.Gemini)
        {
            foreach (var (id, block) in state.Blocks)
            {
                blocks.Add(block.DeepClone());
                state.Order.Add(id);
            }
            if (vendor == Vendor.Anthropic)
            {
                state.Root["content"] = blocks;
            }
            else
            {
                state.Root["candidates"] = new JsonArray(new JsonObject
                {
                    ["content"] = new JsonObject { ["parts"] = blocks },
                    ["finishReason"] = state.Root["finishReason"]?.DeepClone()
                });
            }
            return state.Root;
        }

        var message = new JsonObject();
        // This is native OpenAI's completed-message order, not arrival order.
        // The independent ID list preserves the mapping across that projection.
        foreach (string field in new[] { "content", "chat_reasoning" })
        {
            foreach (var (id, block) in state.Blocks.Where(pair => String(pair.Value, "type") == field))
            {
                if (field == "chat_reasoning")
                {
                    foreach (string nativeField in ChatReasoningFields)
                    {
                        if (block[nativeField] is JsonNode value) message[nativeField] = value.DeepClone();
                    }
                }
                else message[field] = block["text"]!.DeepClone();
                state.Order.Add(id);
            }
        }
        foreach (var (id, block) in state.Blocks.Where(pair => String(pair.Value, "type") == "function"))
        {
            blocks.Add(block.DeepClone());
            state.Order.Add(id);
        }
        if (blocks.Count > 0)
        {
            message["tool_calls"] = blocks;
        }
        state.Root["choices"] = new JsonArray(new JsonObject
        {
            ["message"] = message,
            ["finish_reason"] = state.Root["finish_reason"]?.DeepClone()
        });
        return state.Root;
    }
}

// Borrowed by StreamReader. The parser's await using owns the HTTP body.
// Time the actual read, not line assembly, callbacks or the entire exchange.
internal sealed class IdleReadStream(Stream source, TimeSpan limit) : Stream
{
    public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
    {
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(limit);
        try
        {
            return await source.ReadAsync(buffer, deadline.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (deadline.IsCancellationRequested)
        {
            cancellationToken.ThrowIfCancellationRequested();
            throw new ProviderStreamIdleException(limit);
        }
    }

    public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken) =>
        ReadAsync(buffer.AsMemory(offset, count), cancellationToken).AsTask();
    public override bool CanRead => true;
    public override bool CanSeek => false;
    public override bool CanWrite => false;
    public override long Length => throw new NotSupportedException();
    public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
    public override void Flush() { }
    public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
    public override void SetLength(long value) => throw new NotSupportedException();
    public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
}

internal sealed class ProviderStreamIdleException(TimeSpan limit)
    : TimeoutException($"Provider stream stalled: no data received for {limit.TotalSeconds:g} seconds.");
