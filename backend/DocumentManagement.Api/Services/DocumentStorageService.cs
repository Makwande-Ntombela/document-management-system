using System.Net.Http.Headers;

namespace DocumentManagement.Api.Services;

public class DocumentStorageService
{
    private readonly HttpClient _http;
    private readonly ILogger<DocumentStorageService> _logger;
    private readonly string _bucket;

    public DocumentStorageService(
        HttpClient http,
        IConfiguration configuration,
        ILogger<DocumentStorageService> logger)
    {
        var url = configuration["Supabase:Url"]
            ?? throw new InvalidOperationException("'Supabase:Url' is not configured.");
        var key = configuration["Supabase:SecretKey"]
            ?? throw new InvalidOperationException("'Supabase:SecretKey' is not configured.");

        _bucket = configuration["Supabase:Bucket"] ?? "documents";
        _logger = logger;
        _http = http;
        _http.BaseAddress = new Uri($"{url.TrimEnd('/')}/storage/v1/");
        _http.DefaultRequestHeaders.Add("apikey", key);
        _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", key);
    }

    public async Task UploadAsync(
        string storageKey, byte[] content, string contentType, CancellationToken cancellationToken)
    {
        using var body = new ByteArrayContent(content);
        body.Headers.ContentType = new MediaTypeHeaderValue(contentType);

        using var response = await _http.PostAsync(
            $"object/{_bucket}/{storageKey}", body, cancellationToken);

        await EnsureSuccess(response, cancellationToken);
    }

    public async Task<byte[]> DownloadAsync(string storageKey, CancellationToken cancellationToken)
    {
        using var response = await _http.GetAsync(
            $"object/{_bucket}/{storageKey}", cancellationToken);

        await EnsureSuccess(response, cancellationToken);

        return await response.Content.ReadAsByteArrayAsync(cancellationToken);
    }

    public async Task DeleteAsync(string storageKey)
    {
        using var response = await _http.DeleteAsync($"object/{_bucket}/{storageKey}");

        await EnsureSuccess(response, CancellationToken.None);
    }

    private async Task EnsureSuccess(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        if (response.IsSuccessStatusCode) return;

        var detail = await response.Content.ReadAsStringAsync(cancellationToken);
        _logger.LogError("Storage request failed: {Status} {Detail}", response.StatusCode, detail);

        throw new HttpRequestException("File storage request failed.");
    }
}
