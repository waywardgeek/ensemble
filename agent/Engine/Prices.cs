namespace Ensemble;

public static partial class TokenPrices
{
    internal static partial UsageIdentity ForRequest(UsageIdentity identity, Usage counts)
    {
        long? threshold = (identity.Vendor, identity.Model) switch
        {
            (Vendor.OpenAI, "gpt-6.3-astra") => 272_000,
            (Vendor.Anthropic, "claude-haiku-5-5") => 100_000,
            _ => null
        };
        var band = threshold is null || counts.AllInput() is not long input
            ? PromptPriceBand.Unknown
            : input > threshold ? PromptPriceBand.Long : PromptPriceBand.Standard;
        return identity with { PromptBand = band };
    }

    public static partial decimal? EstimateUsd(UsageIdentity identity, Usage counts)
    {
        ArgumentNullException.ThrowIfNull(identity);
        ArgumentNullException.ThrowIfNull(counts);
        // Standard direct-API USD per million tokens. Sources and limits:
        // docs/model-pricing.md. Exact identities only, not name-prefix guesses.
        // Missing service_tier remains unknown; project routing is not proof of
        // standard billing. Subscription/partner/custom prices are not inferred.
        if (identity.Billing != BillingMode.ApiKey)
        {
            return null;
        }
        (decimal Input, decimal Read, decimal Output, decimal? ShortWrite, decimal? LongWrite)? rates =
            (identity.Vendor, identity.Model, identity.ServiceTier, identity.PromptBand) switch
        {
            (Vendor.OpenAI, "gpt-4o-mini" or "gpt-4o-mini-2024-07-18", "default", _) => (0.15m, 0.075m, 0.60m, null, null),
            (Vendor.OpenAI, "gpt-4o" or "gpt-4o-2024-08-06", "default", _) => (2.50m, 1.25m, 10m, null, null),
            (Vendor.OpenAI, "gpt-6.3-astra", "default", PromptPriceBand.Standard) => (8m, 0.40m, 40m, 10m, 20m),
            (Vendor.OpenAI, "gpt-6.3-astra", "default", PromptPriceBand.Long) => (16m, 0.80m, 60m, 20m, 40m),
            (Vendor.Anthropic, "claude-fable-5-2", "standard", _) => (8m, 0.20m, 40m, 10m, 16m),
            (Vendor.Anthropic, "claude-opus-5-5", "standard", _) => (4m, 0.20m, 20m, 5m, 8m),
            (Vendor.Anthropic, "claude-sonnet-5-5", "standard", _) => (2m, 0.10m, 10m, 2.5m, 4m),
            (Vendor.Anthropic, "claude-haiku-5-5", "standard", PromptPriceBand.Standard) => (0.10m, 0.01m, 0.50m, 0.125m, 0.20m),
            (Vendor.Anthropic, "claude-haiku-5-5", "standard", PromptPriceBand.Long) => (0.50m, 0.05m, 2.50m, 0.625m, 1m),
            (Vendor.Gemini, "gemini-4-carbon", "standard", _) => (4m, 0.20m, 20m, null, null),
            _ => null
        };
        if (rates is null)
        {
            return null;
        }
        if (counts.Input is not long input || counts.CacheRead is not long read || counts.Output is not long output
            || counts.CacheWrite is not long writes || counts.LongCacheWrite is not long extended)
        {
            return null;
        }
        var price = rates.Value;
        decimal cost = input * price.Input + read * price.Read + output * price.Output;
        if (writes > 0)
        {
            if (price.ShortWrite is not decimal shortRate || price.LongWrite is not decimal longRate) return null;
            cost += (writes - extended) * shortRate + extended * longRate;
        }
        return cost / 1_000_000m;
    }
}
