using System.Text.Json.Nodes;

namespace Ensemble;

public sealed partial class Engine
{
    public static partial bool LookupModel(Vendor vendor, string model, out ModelFeatures features)
    {
        foreach (var row in modelCatalog)
        {
            if (row.Vendor == vendor && row.Name == model)
            {
                features = ConstrainEphemera(vendor, model, row.Features);
                return true;
            }
        }
        features = ConstrainEphemera(vendor, model, new ModelFeatures(Media.None));
        return false;
    }

    public static partial System.Collections.Immutable.ImmutableArray<string> ModelChoices(Configuration configuration)
    {
        var choices = System.Collections.Immutable.ImmutableArray.CreateBuilder<string>();
        choices.Add(configuration.Model);
        foreach (var row in RecommendedModels)
        {
            if (row.Vendor != configuration.Vendor || row.Name == configuration.Model)
            {
                continue;
            }
            try
            {
                // Use the same validator as SetModelAsync. The candidate is a
                // disposable value; constructing it cannot change the Agent.
                _ = configuration.WithModel(row.Name);
                choices.Add(row.Name);
            }
            catch (ArgumentException)
            {
                // A known row can be incompatible with this fixed wire surface.
            }
        }
        return choices.ToImmutable();
    }

    // Explicit compatibility boundary, not version sorting. Unknown Claude IDs
    // fail closed, including provider-qualified wire IDs on compatible routes.
    internal static partial ModelFeatures ConstrainEphemera(Vendor vendor, string name, ModelFeatures features)
    {
        string wireName = name[(name.LastIndexOf('/') + 1)..];
        if (vendor != Vendor.Anthropic && !wireName.StartsWith("claude-", StringComparison.Ordinal))
            return features;
        bool legacy = wireName is
            "claude-opus-5" or "claude-sonnet-5" or
            "claude-opus-4-6" or "claude-sonnet-4-6" or "claude-haiku-4-5" or
            "claude-opus-4-5" or "claude-opus-4-5-20251101" or
            "claude-sonnet-4-5" or "claude-sonnet-4-5-20250929" or "claude-haiku-4-5-20251001" or
            "claude-opus-4-1" or "claude-opus-4-1-20250805" or
            "claude-opus-4-0" or "claude-opus-4-20250514" or
            "claude-sonnet-4-0" or "claude-sonnet-4-20250514" or
            "claude-3-7-sonnet-20250219" or "claude-3-7-sonnet-latest" or
            "claude-3-5-sonnet-20240620" or "claude-3-5-sonnet-20241022" or "claude-3-5-sonnet-latest" or
            "claude-3-5-haiku-20241022" or "claude-3-5-haiku-latest" or
            "claude-3-opus-20240229" or "claude-3-sonnet-20240229" or "claude-3-haiku-20240307";
        return features with { Ephemera = features.Ephemera && legacy };
    }

    public partial void ValidateMedia(IEnumerable<Part> parts, Actor actor)
    {
        CheckMedia(parts, Parent().Configuration(), actor: actor);
    }

    private static Media MediaKind(string mime)
    {
        if (mime.StartsWith("image/", StringComparison.Ordinal))
        {
            return Media.Image;
        }
        if (mime.StartsWith("audio/", StringComparison.Ordinal))
        {
            return Media.Audio;
        }
        if (mime.StartsWith("video/", StringComparison.Ordinal))
        {
            return Media.Video;
        }
        return mime == "application/pdf" ? Media.Document : Media.None;
    }

    // Walk nested tool results too. A supported model does not make an API
    // surface support every placement; refusing is safer than silently dropping.
    private static void CheckMedia(IEnumerable<Part> parts, Configuration config, bool inToolResult = false,
        Actor actor = Actor.Human)
    {
        foreach (var part in parts)
        {
            if (part is BlobPart blob)
            {
                Media kind = MediaKind(blob.Mime);
                // Responses accepts human images and typed image tool outputs,
                // not arbitrary modalities or assistant/system images.
                if (config.Surface == Surface.Responses
                    && (kind != Media.Image || (!inToolResult && actor != Actor.Human)))
                {
                    throw new NotSupportedException("Responses supports images in human entries and tool results only");
                }
                string category = kind == Media.None ? blob.Mime : kind.ToString().ToLowerInvariant();
                ModelFeatures features = config.Features;
                if (kind == Media.None || (features.Media & kind) == 0)
                {
                    throw new NotSupportedException($"Model '{config.Model}' does not support {category} media.");
                }
                bool inline = blob.Ref.Kind == RefKind.Uri
                    && blob.Ref.Locator.StartsWith($"data:{blob.Mime};base64,", StringComparison.Ordinal);
                if (blob.Ref.Kind != RefKind.Path && !inline)
                {
                    throw new NotSupportedException($"Model '{config.Model}' requires local paths or matching base64 data URIs for {category} media from {blob.Ref.Kind}.");
                }
                bool geminiImageResult = config.Vendor == Vendor.Gemini
                    && config.Surface == Surface.GenerateContent && kind == Media.Image
                    && features.FunctionResponseImages;
                if (inToolResult && config.Vendor != Vendor.Anthropic
                    && config.Surface != Surface.Responses && !geminiImageResult)
                {
                    throw new NotSupportedException($"Model '{config.Model}' cannot render {category} media inside this adapter's tool-result content.");
                }
            }
            else if (part is ToolResultPart result)
            {
                CheckMedia(result.Parts, config, inToolResult: true);
            }
        }
    }

    private partial byte[] ReadMedia(BlobPart blob, ImageRequestBudget budget, bool measureOnly)
    {
        // Project refuses unsupported capabilities/references before any reads.
        // Non-image modalities retain their existing contract.
        var reference = blob.Ref;
        if (MediaKind(blob.Mime) != Media.Image)
        {
            return reference.Kind == RefKind.Path
                ? Parent().Sandbox().ReadFile(reference.Locator) : reference.Data();
        }
        byte[] bytes;
        if (reference.Kind == RefKind.Path)
        {
            using var input = Parent().Sandbox().OpenRegularRead(reference.Locator);
            long length = input.Length;
            if (length <= 0 || length > MaximumImageBytes)
            {
                throw new InvalidDataException("Image must contain 1 to 8388608 bytes.");
            }
            ReserveImage(budget, length);
            if (measureOnly) return [];
            bytes = new byte[(int)length];
            input.ReadExactly(bytes);
            // A growing file cannot bypass the allocation bound. A truncated
            // file fails ReadExactly; either failure disposes the owned stream.
            if (input.ReadByte() != -1)
            {
                throw new InvalidDataException("Image changed size while being read.");
            }
        }
        else
        {
            string prefix = $"data:{blob.Mime};base64,";
            if (reference.Kind != RefKind.Uri || !reference.Locator.StartsWith(prefix, StringComparison.Ordinal))
            {
                throw new NotSupportedException("Images require local paths or matching base64 data URIs.");
            }
            int encodedLength = reference.Locator.Length - prefix.Length;
            int maximumEncodedLength = ((MaximumImageBytes + 2) / 3) * 4;
            if (encodedLength <= 0 || encodedLength > maximumEncodedLength)
            {
                throw new InvalidDataException("Encoded image exceeds the image byte limit or is empty.");
            }
            int padding = reference.Locator.EndsWith("==", StringComparison.Ordinal) ? 2
                : reference.Locator.EndsWith('=') ? 1 : 0;
            int decodedCeiling = ((encodedLength + 3) / 4) * 3 - padding;
            if (decodedCeiling > MaximumImageBytes)
            {
                throw new InvalidDataException("Decoded image exceeds the image byte limit.");
            }
            ReserveImage(budget, decodedCeiling);
            if (measureOnly) return [];
            bytes = Convert.FromBase64String(reference.Locator[prefix.Length..]);
            if (bytes.Length == 0 || bytes.Length > MaximumImageBytes)
            {
                throw new InvalidDataException("Image must contain 1 to 8388608 bytes.");
            }
        }
        return bytes;
    }

    internal partial void ValidateImageBudget(Context context, IEnumerable<Part> additional)
    {
        var budget = new ImageRequestBudget();
        // Admission is serialized by the Agent. Reuse the actual request
        // projection and byte accounting, without allocating/decoding payloads.
        void Count(IEnumerable<Part> parts)
        {
            foreach (var part in parts)
            {
                if (part is BlobPart blob && MediaKind(blob.Mime) == Media.Image)
                    ReadMedia(blob, budget, measureOnly: true);
                else if (part is ToolResultPart result)
                    Count(result.Parts);
            }
        }
        var config = Parent().Configuration();
        CheckMedia(additional, config);
        foreach (var entry in Project(context, config, out _, out _))
            Count(entry.Parts);
        Count(additional);
    }

    private static void ReserveImage(ImageRequestBudget budget, long bytes)
    {
        // Count actual transmissions, including repeated images in retained
        // History. Refusal changes neither History nor another render's budget.
        if (budget.Images >= MaximumRequestImages || bytes > MaximumRequestImageBytes - budget.Bytes)
        {
            throw new ImageBudgetExceededException();
        }
        budget.Images++;
        budget.Bytes += bytes;
    }

    private JsonObject AnthropicBlob(BlobPart blob, ImageRequestBudget budget)
    {
        string encoded = Convert.ToBase64String(ReadMedia(blob, budget));
        return new JsonObject
        {
            ["type"] = "image",
            ["source"] = new JsonObject
            {
                ["type"] = "base64",
                ["media_type"] = blob.Mime,
                ["data"] = encoded
            }
        };
    }

    private JsonObject OpenAIBlob(BlobPart blob, ImageRequestBudget budget)
    {
        string encoded = Convert.ToBase64String(ReadMedia(blob, budget));
        string uri = "data:" + blob.Mime + ";base64," + encoded;
        return new JsonObject
        {
            ["type"] = "image_url",
            ["image_url"] = new JsonObject { ["url"] = uri }
        };
    }

    private JsonObject GeminiBlob(BlobPart blob, ImageRequestBudget budget)
    {
        string encoded = Convert.ToBase64String(ReadMedia(blob, budget));
        return new JsonObject
        {
            ["inlineData"] = new JsonObject
            {
                ["mimeType"] = blob.Mime,
                ["data"] = encoded
            }
        };
    }
}
