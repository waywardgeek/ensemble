using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using Ensemble;

internal static partial class ActorTests
{
    public static async Task ToolExplanationBatch()
    {
        foreach (string mode in new[] { "before", "missing", "after" })
        {
            using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(15));
            var listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            var app = new Ensemble.Ensemble(TextWriter.Null);
            int effects = 0;
            var server = Task.Run(async () =>
            {
                for (int round = 0; round < 3; round++)
                {
                    using var client = await listener.AcceptTcpClientAsync(deadline.Token);
                    using var stream = client.GetStream();
                    string request = await ReadRequest(stream, deadline.Token);
                    if (round == 1)
                    {
                        Check(request.Contains("first explain") == (mode != "before"), "batch refusal did not match explanation order");
                        if (mode == "before")
                            for (int n = 1; n <= 3; n++) Check(request.Contains("EFFECT-" + n), "explained batch lost a tool result");
                    }
                    if (round == 2) Check(request.Contains("first explain"), "previous explanation authorized a later unexplained response");
                    var content = new List<object>();
                    if (round == 0 && mode == "before") content.Add(new { type = "text", text = "I will run three independent checks to compare their results." });
                    if (round < 2)
                        for (int n = 1; n <= (round == 0 ? 3 : 1); n++)
                            content.Add(new { type = "tool_use", id = $"call-{round}-{n}", name = "effect", input = new { } });
                    if (round == 0 && mode == "after") content.Add(new { type = "text", text = "Explanation arrived after the calls." });
                    if (round == 2) content.Add(new { type = "text", text = "done" });
                    string body = JsonSerializer.Serialize(new { id = "response-" + round, type = "message", role = "assistant", content,
                        stop_reason = round < 2 ? "tool_use" : "end_turn", usage = new { input_tokens = 1, output_tokens = 1 } });
                    string wire = "HTTP/1.1 200 OK\r\nContent-Type: application/json\r\nContent-Length: "
                        + Encoding.UTF8.GetByteCount(body) + "\r\nConnection: close\r\n\r\n" + body;
                    await stream.WriteAsync(Encoding.UTF8.GetBytes(wire), deadline.Token);
                }
            });
            try
            {
                var agent = new Agent(app, new Configuration(Vendor.Anthropic, "offline",
                    "http://127.0.0.1:" + ((IPEndPoint)listener.LocalEndpoint).Port, requireToolExplanation: true));
                _ = new Tool(agent, "effect", "Count a test effect", JsonSerializer.SerializeToElement(new { type = "object" }),
                    (_, _, _) => Task.FromResult("EFFECT-" + Interlocked.Increment(ref effects)));
                await agent.SendAsync("Check the batch").WaitAsync(deadline.Token);
                await server;
                Check(effects == (mode == "before" ? 3 : 0), "one explanation must cover all three calls, but not later batches");
            }
            finally
            {
                deadline.Cancel();
                app.Destroy();
                listener.Stop();
                try { await server; } catch (OperationCanceledException) { }
            }
        }
    }
}
