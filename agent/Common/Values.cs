using System.Collections.Immutable;
using System.Text.Json;

namespace Ensemble;

// These are closed vocabularies. Zero is never a valid recorded enum value.
public enum Vendor
{
    Anthropic = 1, OpenAI, Gemini
}
public enum Surface
{
    Messages = 1, ChatCompletions, GenerateContent, Responses
}
/// <summary>An expected, token-free refusal at the plan-credential boundary.
/// It remains an InvalidOperationException for direct Engine callers. The actor
/// recognizes this type, not arbitrary implementation exceptions, for narration.</summary>
public sealed partial class PlanAuthorizationException : InvalidOperationException
{
    public partial PlanAuthorizationException();
}

// Payment authority is independent of the wire surface; there is no fallback.
public enum BillingMode { ApiKey = 1, ChatGptPlan, Codex, None }
public enum Actor
{
    Human = 1, Agent, System, Tool
}
public enum Phase
{
    Idle = 1, InputPending, InFlight, ToolsPending
}
public enum EventKind
{
    MessageReceived = 1, RequestSent, ResponseStarted, ResponseEnded, ToolCalled, ToolReturned, Redacted, ErrorOccurred, JobKilled, HintReceived, TurnInterrupted, TurnEnded, ToolObserved, ToolStarted, AgentPaused, AgentResumed, AgentShutdown, SkillLoaded, SkillUnloadPending, RuntimeConfigured, HandoffRecorded, MemoryPopulated, MemoryRetired, CompressionLaunched, CompressionFinished, RecallAdded
}
public enum Redaction
{
    Result = 1, Tool, Dialogue, Summary
}
public enum RefKind
{
    Path = 1, Uri, Handle
}

/// <summary>Immutable request settings. The Agent publishes the current value;
/// each send freezes it before transport. Configured projections reference the
/// credential owner rather than copying its secrets. Credentials are not logged.</summary>
public sealed partial class Configuration
{
    // Frozen request facts. Configured offerings supply their own capabilities;
    // legacy construction resolves the catalog once, not separately per consumer.
    public readonly ModelFeatures Features;
    public readonly ToolSchemaPolicy ToolSchemas;
    public readonly long? MaxOutputTokens;
    public readonly long? ServingContextTokens;
    public readonly ModelIdentity? Offering;
    internal readonly ModelAuthentication? Authentication;
    internal partial Configuration(Configuration policy, Model model);
    private partial Configuration(Configuration source, string instructions, bool compressor);
    // Explicit provider capability assertion; default full-declaration mode is portable.
    public readonly bool DeferredTools;
    // Explicit selected-model policy, not guessed from a provider/name prefix.
    // Off by default: ordinary configurations retain whole results until the
    // byte ladder or an explicit clearing operation selects them.
    public readonly bool StubsToolResults;
    // Launch policy narrows recorded grants without editing historical manuals.
    // Safe mode removes shell access, not file access. Web permission controls
    // the named web-search skill; it is not a general network firewall.
    public readonly bool SafeMode;
    public readonly bool EnableWebSearch;
    // Requested launch boundary. Empty means full access. The Agent's Sandbox
    // opens and retains the effective physical root; model selection preserves it.
    public readonly string SandboxRoot;
    // Value-like host policy for confined processes only. Null means inherit;
    // an explicit empty list drops external reads. Native file tools stay rooted.
    // Sandbox resolves existing physical targets before admitting any process.
    public readonly ImmutableArray<string>? ProcessReadPaths;
    internal partial bool AllowsTool(string name);
    internal partial bool AllowsSkill(string name);
    // Explicit caller assertion of Anthropic block-cache support. Never inferred
    // from a model-name prefix; ordinary/unknown configurations stay unchanged.
    public readonly bool CacheBreakpoints;
    // Optional OpenAI routing namespace, not a cache handle or a hit guarantee.
    public readonly string PromptCacheKey;
    public readonly Surface Surface;
    public readonly BillingMode Billing;
    // Host-only, credential-free announcement; never part of provider input.
    public partial string FundingDescription();
    // Local credential-store label, never projected or saved in History.
    public readonly string Account;
    public readonly Vendor Vendor;
    // Model is the routing name. ResolvedModel identifies opaque replay material.
    public readonly string Model;
    public readonly string ResolvedModel;
    public readonly string BaseUrl;
    public readonly string ApiKey;
    // Caller-supplied role instructions live once in immutable configuration.
    public readonly string PrimaryInstructions;
    // Selected-model policy, not an inference from a provider name.
    public readonly bool RequireToolExplanation;
    // Validated effective request options. Empty means omit the provider field.
    // These are immutable per Agent, so another Agent's selection cannot leak in.
    public readonly string ReasoningEffort;
    public readonly string ReasoningSummary;
    // Delivery override; canonical response content must not depend on it.
    public readonly bool DisableStreaming;
    public const int DefaultToolRoundLimit = 500;
    // Zero selects the default; a positive value caps tool batches; negative is unlimited.
    public readonly int ToolRoundLimit;
    public partial Configuration(
        Vendor vendor,
        string model,
        string baseUrl,
        string apiKey = "",
        string resolvedModel = "",
        bool requireToolExplanation = false,
        int toolRoundLimit = DefaultToolRoundLimit,
        string primaryInstructions = "You are a helpful assistant.",
        bool disableStreaming = false,
        bool deferredTools = false,
        bool stubsToolResults = false,
        bool cacheBreakpoints = false,
        string promptCacheKey = "",
        Surface? surface = null,
        BillingMode billing = BillingMode.ApiKey,
        string account = "",
        string reasoningEffort = "",
        string reasoningSummary = "",
        bool safeMode = false,
        bool enableWebSearch = false,
        string sandboxRoot = "",
        ImmutableArray<string>? processReadPaths = null);
    // A fresh value for the same route. Resolve the new identity and reasoning
    // defaults afresh; never borrow opaque provenance from the old selection.
    public partial Configuration WithModel(string model);
    // Copy an already validated value, replacing only the security policy.
    // In particular, an explicit reasoning-summary "off" must remain off.
    internal partial Configuration(Configuration source, bool safeMode, bool enableWebSearch, string sandboxRoot,
        ImmutableArray<string>? processReadPaths = null);
    // Derive the replay identity from the configured vendor, surface, and exact model.
    public partial Provenance Target();
}

/// <summary>Value-like origin, captured when content arrives. Routing aliases are not identities.</summary>
public sealed partial class Provenance
{
    public readonly Vendor Vendor;
    public readonly string Model;
    public readonly Surface Surface;
    public readonly ModelIdentity? Offering;
    public partial Provenance(Vendor vendor, string model, Surface surface);
    public partial Provenance(Vendor vendor, string model, Surface surface, ModelIdentity? offering);
    // Wire identity and configured offering must agree. Legacy unknown offering
    // matches only another legacy origin, never a newly configured destination.
    public partial bool Matches(Provenance target);
}

/// <summary>Value-like location only. Request projection reads local paths without changing the locator.</summary>
public sealed partial class BlobRef
{
    public readonly RefKind Kind;
    public readonly string Locator;
    public partial BlobRef(RefKind kind, string locator);
}

/// <summary>Value-like measured counts, not prices. Null is unknown, not zero.
/// Addition propagates unknown independently for each disjoint category.</summary>
public sealed partial class Usage
{
    public readonly long? Input;
    public readonly long? CacheWrite;
    public readonly long? CacheRead;
    public readonly long? Output;
    // Subset of CacheWrite, never additional input. Null if the split is unknown.
    public readonly long? LongCacheWrite;
    public partial Usage(long? input = 0, long? cacheWrite = 0, long? cacheRead = 0, long? output = 0,
        long? longCacheWrite = null);
    // Unknown or overflowing sums remain unknown in that category only.
    public partial Usage Add(Usage other);
}

// Parts are immutable values, not owned runtime children. Inheritance models the
// actual alternatives of this closed union, not containment or service wiring.
public abstract partial class Part
{
    protected partial Part();
}
// Value-like continuation note, explicitly marked so replacement never relies
// on matching prose. It has no permission or ownership of its own.
public sealed partial class HandoffPart : Part
{
    public readonly string Text;
    public partial HandoffPart(string text);
}

/// <summary>Value-like retrieved data, distinct from the user's words. The
/// immutable attachment owns its recorded bytes and complete-source hashes;
/// removing this part from retained context removes its suppression identities.</summary>
public sealed partial class RecallPart : Part
{
    public readonly RecallAttachment Attachment;
    public partial RecallPart(RecallAttachment attachment);
}

// Ordinary readable content, including a genuinely empty answer.
public sealed partial class TextPart : Part
{
    public readonly string Text;
    // Optional provider material stays attached to this exact text part.
    public readonly Provenance? From;
    public readonly JsonElement? Opaque;
    public partial TextPart(string text, Provenance? from = null, JsonElement? opaque = null);
}
// A MIME type and locator, not loaded media bytes. Rendering checks model capabilities.
public sealed partial class BlobPart : Part
{
    public readonly string Mime;
    public readonly BlobRef Ref;
    public partial BlobPart(string mime, BlobRef reference);
}
// Provider-owned replay data. Clone the JSON and preserve its origin; never
// reinterpret this as readable reasoning for another model.
public sealed partial class OpaquePart : Part
{
    public readonly Provenance From;
    public readonly JsonElement Data;
    public partial OpaquePart(Provenance from, JsonElement data);
}
// A requested call, not proof of dispatch. Opaque material belongs to this call
// occurrence; Args retains exact JSON numbers rather than floating-point copies.
public sealed partial class ToolCallPart : Part
{
    public readonly string CallID;
    public readonly string Name;
    public readonly Provenance From;
    public readonly JsonElement Args;
    public readonly JsonElement? Opaque;
    public partial ToolCallPart(string callID, Provenance from, string name, JsonElement args, JsonElement? opaque = null);
}
// A recorded result is content even when IsError is true. Infrastructure failures
// instead use ErrorOccurred. Nested parts keep the original payload structure.
public sealed partial class ToolResultPart : Part
{
    public readonly string CallID;
    public readonly ImmutableArray<Part> Parts;
    public readonly bool IsError;
    public readonly JobInfo? Job;
    public readonly WorkProductInfo? WorkProduct;
    public readonly DirectoryListing? DirectoryListing;
    public readonly FileEvidence? FileEvidence;
    public readonly SearchEvidence? SearchEvidence;
    // Discovery evidence; only the deferred adapter emits provider references.
    public readonly ImmutableArray<string> ToolReferences;
    public partial ToolResultPart(string callID, IEnumerable<Part> parts, bool isError = false, JobInfo? job = null, IEnumerable<string>? toolReferences = null, WorkProductInfo? workProduct = null, DirectoryListing? directoryListing = null, FileEvidence? fileEvidence = null, SearchEvidence? searchEvidence = null);
}
// A safe replacement in derived context. Ref preserves a blob locator internally;
// text projection must not disclose that locator to the model.
public sealed partial class RedactedPart : Part
{
    public readonly string Kind;
    public readonly string Reason;
    public readonly long Bytes;
    public readonly BlobRef? Ref;
    public partial RedactedPart(string kind, long bytes, string reason, BlobRef? reference = null);
}

/// <summary>Value-like canonical fact. Payload fields are discriminated by Kind;
/// the codec and History validate them before admission. Seq is assigned by History.</summary>
public sealed partial class Event
{
    public readonly long Seq;
    public readonly EventKind Kind;
    public readonly DateTimeOffset? Time;
    public readonly TimeSpan? ObservationDuration;
    public readonly Actor? Actor;
    public readonly ImmutableArray<Part> Parts;
    public readonly Provenance? From;
    public readonly Usage? Usage;
    public readonly string CallID;
    public readonly string Name;
    public readonly string Error;
    public readonly string Reason;
    public readonly JsonElement? Args;
    public readonly bool IsError;
    public readonly long RedactFrom;
    public readonly long RedactTo;
    public readonly Redaction? Level;
    public readonly JobInfo? Job;
    public readonly WorkProductInfo? WorkProduct;
    public readonly DirectoryListing? DirectoryListing;
    public readonly FileEvidence? FileEvidence;
    public readonly SearchEvidence? SearchEvidence;
    public readonly ImmutableArray<string> ToolReferences;
    // Display identity is independent of provider call IDs and opaque payloads.
    // ResponseID is the durable RequestSent sequence; IDs are parser-local,
    // including zero. Empty metadata means a historical/non-response event.
    public readonly long ResponseID;
    public readonly ImmutableArray<int> PartIDs;
    // Captured data, never re-read from disk during pure reduction.
    public readonly MemoryEntry? Memory;
    public readonly MemoryRetirement? Retirement;
    // Empty is an independent legacy fact. Explicit IDs never borrow another
    // launch or fall back to an uncorrelated cut/population during replay.
    public readonly string TaskID;
    public readonly CompressionLaunch? Compression;
    public readonly CompressionOutcome? Outcome;
    public partial Event(EventKind kind, long seq = 0, DateTimeOffset? time = null,
        Actor? actor = null, IEnumerable<Part>? parts = null, Provenance? from = null,
        Usage? usage = null, string callID = "", string name = "", JsonElement? args = null,
        bool isError = false, string error = "", long redactFrom = 0, long redactTo = 0,
        Redaction? level = null, string reason = "", JobInfo? job = null,
        long responseID = 0, IEnumerable<int>? partIDs = null, IEnumerable<string>? toolReferences = null,
        MemoryEntry? memory = null, MemoryRetirement? retirement = null, string taskID = "",
        CompressionLaunch? compression = null, CompressionOutcome? outcome = null, TimeSpan? observationDuration = null, WorkProductInfo? workProduct = null, DirectoryListing? directoryListing = null, FileEvidence? fileEvidence = null, SearchEvidence? searchEvidence = null);
    // Attach finalized parser identities without altering canonical parts.
    public partial Event WithDisplay(long responseID, IEnumerable<int> partIDs);
    // Copy with History-assigned ordering; the original value is unchanged.
    public partial Event Numbered(long seq, DateTimeOffset time);
}

/// <summary>Value-like projection of one contribution, not another authoritative log.</summary>
public sealed partial class Entry
{
    // Derived once from immutable Parts, never serialized as another authority.
    // Count the actual retained wire representation, not a stub's original Bytes.
    public readonly long ToolBytes;
    public readonly bool HasWholeToolResults;
    public readonly long Seq;
    // Original recorded fact time; null means legacy or synthetic, never now.
    public readonly DateTimeOffset? Time;
    public readonly TimeSpan? ObservationDuration;
    public readonly Actor Actor;
    public readonly ImmutableArray<Part> Parts;
    public readonly long ResponseID;
    public readonly ImmutableArray<int> PartIDs;
    public partial Entry(long seq, Actor actor, IEnumerable<Part> parts, long responseID = 0, IEnumerable<int>? partIDs = null, DateTimeOffset? time = null, TimeSpan? observationDuration = null);
}

/// <summary>Immutable replay result. History replaces this value after each event.
/// Pending ephemera is a replaceable one-request slot, never retained dialogue.</summary>
public sealed partial class Context
{
    public readonly ImmutableArray<Entry> Dialogue;
    public readonly ImmutableArray<Part> Ephemeral;
    public readonly Phase Phase;
    public readonly Usage Usage;
    // Canonical band/chronological order, independent of dialogue/event order.
    public readonly ImmutableArray<MemoryEntry> Memories;
    // Replay receipt, not a live worker. Committed replacement and removal
    // identity stay here until disk promotion/archival reaches a terminal outcome.
    public readonly PendingCompression? Compression;
    public readonly CompressionOutcome? CompressionOutcome;
    // Derived permission, not another registry. Without policy these queries
    // describe recorded grants. Admission/projection supply current launch policy
    // to narrow them. Pending or disabled manuals retain their historical bodies
    // but grant nothing; another permitted manual may still grant the same name.
    public partial ImmutableHashSet<string> EnabledTools(Configuration? policy = null);
    public partial ImmutableHashSet<string> RevokedTools(Configuration? policy = null);
    public partial Context(IEnumerable<Entry>? dialogue = null, IEnumerable<Part>? ephemeral = null,
        Phase phase = Phase.Idle, Usage? usage = null, IEnumerable<MemoryEntry>? memories = null,
        PendingCompression? compression = null, CompressionOutcome? compressionOutcome = null);
}

// Value-like atomic read, not another authoritative transcript.
public sealed record HistorySnapshot(
    ImmutableArray<Event> Events,
    Context Context,
    long Sequence = 0,
    long LatestHandoff = 0,
    long PreviousHandoff = 0);
