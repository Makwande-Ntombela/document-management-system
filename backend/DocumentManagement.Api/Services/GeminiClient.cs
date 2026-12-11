using Google.GenAI;
using Genai = Google.GenAI.Types;

namespace DocumentManagement.Api.Services;

// All AI calls go through here, so the fallback works the same everywhere
public class GeminiClient(IConfiguration configuration, ILogger<GeminiClient> logger)
{
    private Client? _client;

    public string PrimaryModel => configuration["Gemini:Model"] ?? "gemini-3.5-flash-lite";

    private string FallbackModel => configuration["Gemini:FallbackModel"] ?? "gemini-3.1-flash-lite";

    // "read" turns the reply into a result and throws if the reply is unusable
    public async Task<(T Result, string Model)> GenerateAsync<T>(
        Genai.Content content,
        Genai.GenerateContentConfig? config,
        Func<Genai.GenerateContentResponse, T> read,
        CancellationToken cancellationToken)
    {
        var apiKey = configuration["Gemini:ApiKey"]
            ?? throw new InvalidOperationException("'Gemini:ApiKey' is not configured.");

        _client ??= new Client(
            apiKey: apiKey,
            httpOptions: new Genai.HttpOptions { ApiVersion = "v1beta" });

        async Task<(T, string)> Try(string model)
        {
            var response = await _client.Models
                .GenerateContentAsync(model: model, contents: content, config: config)
                .WaitAsync(TimeSpan.FromSeconds(45), cancellationToken);

            return (read(response), model);
        }

        try
        {
            return await Try(PrimaryModel);
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning(ex, "{Primary} failed, trying {Fallback}", PrimaryModel, FallbackModel);

            return await Try(FallbackModel);
        }
    }

    public static string TextOf(Genai.GenerateContentResponse response) =>
        string.Concat(
            response.Candidates?.FirstOrDefault()?.Content?.Parts?
                .Where(p => p.Thought != true)
                .Select(p => p.Text) ?? []).Trim();
}
