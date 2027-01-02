using Ensemble;
using System.Text.Json;

var app = new Ensemble.Ensemble(TextWriter.Null);
try
{
    var vendor = new ModelVendor(app, "openai", "OpenAI");
    var credentials = new CodexCredentials(app, Path.GetFullPath("unused-cp24.json"));
    var binding = new ModelAuthentication(app, "codex", credentials);
    var endpoint = new ModelEndpoint(vendor, "codex", CodexCredentials.ServiceBase, Surface.Responses, binding);
    var switching = new Agent(app, new Configuration(Vendor.OpenAI, "gpt-4o", "http://127.0.0.1", "fake",
        primaryInstructions: "Switch guidance"));
    foreach (var row in JsonSerializer.Deserialize<JsonElement[]>(Console.In.ReadToEnd())!)
    {
        string Get(string key) => row.GetProperty(key).GetString()!;
        if (row.TryGetProperty("selection", out var selection))
        {
            Engine.LookupModel(Vendor.OpenAI, Get("model"), out var features);
            if (row.TryGetProperty("flag", out var flag))
            {
                features = new ModelFeatures(Media.None, Stream: true, CodexDeveloperPrefix: flag.GetBoolean());
            }
            var offering = new Model(endpoint, selection.GetString()!, Get("model"), "Choice", features);
            await switching.SetModelAsync(offering);
            Console.WriteLine(switching.Engine().Render(new Context()).ToJsonString());
            continue;
        }
        var billing = Enum.Parse<BillingMode>(Get("billing"));
        var config = new Configuration(Vendor.OpenAI, Get("model"), CodexCredentials.ServiceBase,
            apiKey: Get("key"), primaryInstructions: Get("primary"), promptCacheKey: "synthetic-key",
            surface: Surface.Responses, billing: billing);
        var owner = new Agent(app, config);
        if (row.GetProperty("tool").GetBoolean())
        {
            _ = new Tool(owner, ToolKind.ReadFile);
        }
        var entries = new List<Entry>();
        if (Get("skill").Length > 0)
        {
            entries.Add(new Entry(1, Actor.Human, [new SkillPart("guide", Get("skill"), [], true)]));
        }
        entries.Add(new Entry(2, Actor.Human, [new TextPart(Get("user"))]));
        entries.Add(new Entry(3, Actor.Agent, [new TextPart("Prior answer")]));
        entries.Add(new Entry(4, Actor.Human, [new TextPart("Next turn")]));
        var context = new Context(entries);
        var engine = owner.Engine();
        Console.WriteLine(JsonSerializer.Serialize(new {
            first = engine.Render(context), second = engine.Render(context, Get("temporary")),
            replay = engine.Render(context), saved = engine.SavedConfiguration(context)
        }));
    }
}
finally
{
    app.Destroy();
}
