using System.Runtime.CompilerServices;

namespace TeachBackAI.Web.Services;

public static class GenerationProvider
{
    public static IGeneration Create(IServiceProvider services)
    {
        var config = services.GetRequiredService<IConfiguration>();
        if (config.GetValue<bool>("Gemini:Demo") || string.IsNullOrWhiteSpace(config["Gemini:ApiKey"]))
            return new LocalGeneration();

        try
        {
            return CreateLive(services, config);
        }
        catch (Exception ex) when (ex is FileLoadException or FileNotFoundException or BadImageFormatException or TypeLoadException)
        {
            services.GetRequiredService<ILoggerFactory>().CreateLogger(nameof(GenerationProvider))
                .LogWarning("The Gemini SDK could not load ({Error}). Using the local classroom.", ex.GetType().Name);
            return new LocalGeneration();
        }
    }

    // Keep SDK type resolution outside the demo path and inside the fallback boundary.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static IGeneration CreateLive(IServiceProvider services, IConfiguration config) =>
        Gemini.Create(config, services.GetRequiredService<ILogger<Gemini>>());
}

public sealed class LocalGeneration : IGeneration
{
    public Task<string?> Generate(string instruction, string transcript, bool json, CancellationToken cancellation) =>
        Task.FromResult<string?>(null);
}
