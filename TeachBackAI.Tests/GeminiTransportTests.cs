using System.Net;
using System.Text.Json;
using Google.GenAI;
using Google.GenAI.Types;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using TeachBackAI.Web.Services;

namespace TeachBackAI.Tests;

public class GeminiTransportTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task DiscoverModelAndHandleGenerationResponse(bool available)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.ConfigureKestrel(server => server.Listen(IPAddress.Loopback, 0));
        await using var app = builder.Build();
        app.MapGet("/{version}/models", () => Results.Json(new
        {
            models = new[] { new { name = "models/gemini-3.5-flash", supportedGenerationMethods = new[] { "generateContent" } } }
        }));
        string? posted = null;
        app.MapPost("/{version}/models/gemini-3.5-flash:generateContent", async (HttpRequest request) =>
        {
            posted = await new StreamReader(request.Body).ReadToEndAsync();
            return available ? Results.Json(new
            {
                candidates = new[]{new {
                content=new { role="model",parts=new[]{new { text="Can you give an example?" }} },finishReason="STOP"
            }}
            }) : Results.StatusCode(403);
        });
        await app.StartAsync();
        var client = new Client(apiKey: "test-fixture", httpOptions: new HttpOptions { BaseUrl = app.Urls.Single() });
        var service = new Gemini(client, new ConfigurationBuilder().Build(), NullLogger<Gemini>.Instance);
        var reply = await service.Generate("Ask one question.", "A learner explains routing.", false, default);
        Assert.NotNull(posted);
        using var body = JsonDocument.Parse(posted);
        Assert.Contains("A learner explains routing.", body.RootElement.GetProperty("contents").ToString());
        Assert.Equal(available ? "Can you give an example?" : null, reply);
    }
}
