using System.Net.Http.Json;
using System.Text.Json;

namespace TeachBackAI.Web.Services;

// An explicitly configured model can accept generateContent even when discovery
// is unavailable. Send the request directly to that model's official REST endpoint.
public sealed class ConfiguredGemini(HttpClient http, string model, string key, ILogger<ConfiguredGemini> log) : IGeneration, IDisposable
{
    public async Task<string?> Generate(string instruction, string transcript, bool json, CancellationToken cancellation)
    {
        var id = model.Trim();
        if (id.StartsWith("models/", StringComparison.Ordinal)) id = id[7..];
        using var request = new HttpRequestMessage(HttpMethod.Post, $"models/{Uri.EscapeDataString(id)}:generateContent");
        request.Headers.Add("x-goog-api-key", key);
        var body = new Dictionary<string,object> {
            ["systemInstruction"] = new {parts=new[]{new {text=instruction}}},
            ["contents"] = new[]{new {role="user",parts=new[]{new {text=transcript}}}}
        };
        if (json) body["generationConfig"] = new {responseMimeType="application/json"};
        request.Content = JsonContent.Create(body);
        try
        {
            using var response = await http.SendAsync(request, cancellation);
            if (!response.IsSuccessStatusCode)
            {
                log.LogWarning("Gemini generation for {Model} returned HTTP {Status}.", id, (int)response.StatusCode);
                return null;
            }
            using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellation));
            var candidate = document.RootElement.GetProperty("candidates").EnumerateArray().First();
            var reason = candidate.GetProperty("finishReason").GetString();
            if (reason != "STOP")
            {
                log.LogWarning("Gemini generation for {Model} ended with {Reason}.", id, reason);
                return null;
            }
            var parts = candidate.GetProperty("content").GetProperty("parts").EnumerateArray();
            return string.Concat(parts.Where(p => !(p.TryGetProperty("thought",out var thought) && thought.ValueKind == JsonValueKind.True))
                .Select(p => p.TryGetProperty("text",out var text) ? text.GetString() : "")).Trim();
        }
        catch (Exception ex) when (!cancellation.IsCancellationRequested && ex is HttpRequestException or OperationCanceledException or JsonException or InvalidOperationException or KeyNotFoundException)
        {
            log.LogWarning("Gemini generation for {Model} failed ({Type}).", id, ex.GetType().Name);
            return null;
        }
    }

    public void Dispose() => http.Dispose();
}
