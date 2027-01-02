using System.Collections.Immutable;

namespace Ensemble;

// Value-like capability facts. These flags describe attachments independently:
// image support never implies audio, video, or document support.
[Flags]
public enum Media
{
    None = 0,
    Image = 1,
    Audio = 2,
    Video = 4,
    Document = 8
}

// Value-like renderer capabilities and Ensemble policy, not live discovery or
// a claim that an account can access the model.
// Default arrays mean no verified reasoning options. Exact rows avoid prefix guesses.
public readonly record struct ModelFeatures(Media Media, bool Stream = false,
    ImmutableArray<string> ReasoningEfforts = default,
    ImmutableArray<string> ReasoningSummaries = default,
    bool RequireToolExplanation = false, bool ResponsesOnly = false,
    long? ContextWindow = null, bool FunctionResponseImages = false, bool Ephemera = true,
    // On Codex Responses only, stable guidance belongs in the first input message.
    bool CodexDeveloperPrefix = false);

// A request/admission refusal, distinct from malformed media or provider failure.
public sealed class ImageBudgetExceededException : InvalidOperationException
{
    public ImageBudgetExceededException() : base(
        "Image request exceeds 32 images or 32 MiB of image payloads. " +
        "No existing images were removed. Checkpoint with micro_handoff before adding more images. " +
        "If the saved context already exceeds the limit, use Clear tools for tool images before retrying.") { }
}

public sealed partial class Engine
{
    // One immutable, value-like capability table. This is application knowledge,
    // not account discovery, pricing, or a guarantee of current availability.
    private static readonly ImmutableArray<(Vendor Vendor, string Name, ModelFeatures Features)> modelCatalog =
    [
        // Exact-model text streaming verified with bounded provider controls.
        // No media, context-window or account-entitlement claim is implied.
        (Vendor.Anthropic, "claude-opus-5", new(Media.None, Stream: true)),
        // New-model context limits: https://platform.claude.com/docs/en/models/overview
        // Published media support does not enable unverified renderer paths.
        (Vendor.Anthropic, "claude-fable-5-2", new(Media.None, Stream: true, ContextWindow: 1_000_000, Ephemera: false)),
        (Vendor.Anthropic, "claude-opus-5-5", new(Media.None, Stream: true, ContextWindow: 1_000_000, Ephemera: false)),
        (Vendor.Anthropic, "claude-sonnet-5-5", new(Media.None, Stream: true, ContextWindow: 1_000_000, Ephemera: false)),
        (Vendor.Anthropic, "claude-haiku-5-5", new(Media.None, Stream: true, ContextWindow: 1_000_000, Ephemera: false)),
        (Vendor.Gemini, "gemini-3.8-flash", new(Media.None, Stream: true)),
        // Historical launch window, not current availability or a beta limit.
        // https://www.anthropic.com/news/claude-3-family
        (Vendor.Anthropic, "claude-3-haiku-20240307", new(Media.Image, Stream: true, ContextWindow: 200_000)),
        // https://developers.openai.com/api/docs/models/gpt-4o
        (Vendor.OpenAI, "gpt-4o", new(Media.Image, Stream: true, ContextWindow: 128_000)),
        // Documented 128,000-token window (not availability or entitlement):
        // https://developers.openai.com/api/docs/models/gpt-4o-mini
        (Vendor.OpenAI, "gpt-4o-mini", new(Media.Image, Stream: true, ContextWindow: 128_000)),
        // Ordinary pre-tool explanation is Ensemble policy. Human image input
        // follows the documented Responses contract; tool media is separate.
        // https://developers.openai.com/api/docs/guides/images-vision
        // Advertised total context, not account-specific serving capacity:
        // https://developers.openai.com/api/docs/models/gpt-6-astra
        (Vendor.OpenAI, "gpt-6-astra", new(Media.Image, Stream: true,
            ReasoningEfforts: ["low", "medium", "high", "xhigh", "max"],
            ReasoningSummaries: ["auto"], RequireToolExplanation: true, ResponsesOnly: true,
            ContextWindow: 1_050_000)),
        // Current frontier recommendation; retain Astra 6 for existing selections.
        // https://developers.openai.com/api/docs/models/gpt-6.3-astra
        (Vendor.OpenAI, "gpt-6.3-astra", new(Media.Image, Stream: true,
            ReasoningEfforts: ["low", "medium", "high", "xhigh", "max"],
            ReasoningSummaries: ["auto"], RequireToolExplanation: true, ResponsesOnly: true,
            ContextWindow: 1_050_000, CodexDeveloperPrefix: true)),
        // GenerateContent input capabilities do not certify tool-response images.
        // https://aistudio.google.com/docs/models/gemini-4-carbon
        (Vendor.Gemini, "gemini-4-carbon",
            new(Media.Image | Media.Audio | Media.Video | Media.Document,
                Stream: true, ContextWindow: 1_048_576)),
        // Preserve Sol's supported text-streaming selection on subscription routes.
        // This declares no media, reasoning options, context limit or entitlement.
        (Vendor.OpenAI, "gpt-5.6-sol", new(Media.None, Stream: true)),
        // GenerateContent function-response image placement was verified with
        // this exact model. No prefix inference or account entitlement implied.
        // https://ai.google.dev/gemini-api/docs/function-calling
        (Vendor.Gemini, "gemini-3-flash-preview",
            new(Media.Image, Stream: true, ContextWindow: 1_048_576,
                FunctionResponseImages: true)),
        // Documented input-token limit, not a combined input/output allowance.
        // https://ai.google.dev/gemini-api/docs/models/gemini-2.5-flash
        (Vendor.Gemini, "gemini-2.5-flash",
            new(Media.Image | Media.Audio | Media.Video | Media.Document,
                Stream: true, ContextWindow: 1_048_576))
    ];

    // Human-curated recommendations, not media capability, pricing, entitlement,
    // or automatic vendor discovery. Order is deliberate; Astra remains primary.
    public static ImmutableArray<(Vendor Vendor, string Name, string Label)> RecommendedModels { get; } =
    [
        (Vendor.OpenAI, "gpt-6.3-astra", "GPT-6.3 Astra"),
        (Vendor.OpenAI, "gpt-6-astra", "GPT-6 Astra"),
        (Vendor.OpenAI, "gpt-5.6-sol", "GPT-5.6 Sol"),
        (Vendor.Anthropic, "claude-fable-5-2", "Claude Fable 5.2"),
        (Vendor.Anthropic, "claude-opus-5-5", "Claude Opus 5.5"),
        (Vendor.Anthropic, "claude-sonnet-5-5", "Claude Sonnet 5.5"),
        (Vendor.Anthropic, "claude-haiku-5-5", "Claude Haiku 5.5"),
        (Vendor.Anthropic, "claude-opus-5", "Claude Opus 5"),
        (Vendor.Anthropic, "claude-sonnet-5", "Claude Sonnet 5"),
        (Vendor.Anthropic, "claude-opus-4-6", "Claude Opus 4.6"),
        (Vendor.Gemini, "gemini-3.8-flash", "Gemini 3.8 Flash"),
        (Vendor.Gemini, "gemini-4-carbon", "Gemini 4 Carbon")
    ];

    // Preserve current selection (including unknown IDs), then offer compatible,
    // same-vendor recommendations. Never silently change a running configuration.
    public static partial ImmutableArray<string> ModelChoices(Configuration configuration);

    // Request-time bytes use the actual Agent boundary. BlobRef stays a
    // value-like locator; it neither owns nor carries a filesystem service.
    public const int MaximumImageBytes = Agent.MaximumImageOutputBytes;
    // Per-render payload ceilings, independent of per-input admission limits.
    // They are application safeguards, not provider limits or a wire-size cap.
    public const int MaximumRequestImages = 32;
    public const long MaximumRequestImageBytes = 32L * 1024 * 1024;

    private sealed class ImageRequestBudget
    {
        internal int Images;
        internal long Bytes;
    }

    private partial byte[] ReadMedia(BlobPart blob, ImageRequestBudget budget, bool measureOnly = false);
    internal partial void ValidateImageBudget(Context context, IEnumerable<Part> additional);

    // Validate capability and placement without reading media or making requests.
    public partial void ValidateMedia(IEnumerable<Part> parts, Actor actor = Actor.Human);

    // Exact selected-model lookup. There is no default media row; a miss still
    // permits text. Vendor is part of the key, so names cannot cross dialects.
    public static partial bool LookupModel(Vendor vendor, string model, out ModelFeatures features);
    internal static partial ModelFeatures ConstrainEphemera(Vendor vendor, string name, ModelFeatures features);
}

public sealed partial class BlobRef
{
    // Explicit standalone resolution has ordinary host filesystem access.
    // Engine must instead use its Agent's Sandbox for path attachments.
    // History keeps this locator, not a second copy of its external bytes.
    // Chapter 11 also accepts inline base64 data URIs. Remote URI fetching and
    // job-handle resolution remain unsupported; this method does no network I/O.
    public partial byte[] Data();
}
