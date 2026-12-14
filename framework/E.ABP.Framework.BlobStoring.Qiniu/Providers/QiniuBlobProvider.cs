using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using E.ABP.Framework.BlobStoring.Qiniu.Options;
using Microsoft.Extensions.Options;

namespace E.ABP.Framework.BlobStoring.Qiniu.Providers;

public class QiniuBlobProvider : IBlobProvider
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IOptions<QiniuBlobOptions> _options;
    private readonly TimeProvider _timeProvider;

    public QiniuBlobProvider(
        IHttpClientFactory httpClientFactory,
        IOptions<QiniuBlobOptions> options,
        TimeProvider? timeProvider = null)
    {
        _httpClientFactory = httpClientFactory;
        _options = options;
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    public string Name => _options.Value.ProviderName;

    public async Task SaveAsync(string blobName, Stream content, string contentType, CancellationToken cancellationToken = default)
    {
        var options = ValidateAndGetOptions();
        var normalizedBlobName = NormalizeBlobName(blobName);
        var uploadToken = BuildUploadToken(options, normalizedBlobName);

        if (content.CanSeek)
        {
            content.Seek(0, SeekOrigin.Begin);
        }

        using var form = new MultipartFormDataContent();
        form.Add(new StringContent(uploadToken), "token");
        form.Add(new StringContent(normalizedBlobName), "key");

        var streamContent = new StreamContent(content);
        streamContent.Headers.ContentType = string.IsNullOrWhiteSpace(contentType)
            ? MediaTypeHeaderValue.Parse("application/octet-stream")
            : MediaTypeHeaderValue.Parse(contentType);
        form.Add(streamContent, "file", Path.GetFileName(normalizedBlobName));

        using var request = new HttpRequestMessage(HttpMethod.Post, options.UploadEndpoint)
        {
            Content = form
        };

        var client = _httpClientFactory.CreateClient();
        using var response = await client.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);
            throw new UserFriendlyException($"Qiniu upload failed ({(int)response.StatusCode}): {responseBody}");
        }
    }

    public async Task<Stream?> GetAsync(string blobName, CancellationToken cancellationToken = default)
    {
        var options = ValidateAndGetOptions(requireResourceDomain: true);
        var downloadUrl = BuildDownloadUrl(options, NormalizeBlobName(blobName));

        var client = _httpClientFactory.CreateClient();
        using var response = await client.GetAsync(downloadUrl, cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        if (!response.IsSuccessStatusCode)
        {
            var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);
            throw new UserFriendlyException($"Qiniu download failed ({(int)response.StatusCode}): {responseBody}");
        }

        var bytes = await response.Content.ReadAsByteArrayAsync(cancellationToken);
        return new MemoryStream(bytes, writable: false);
    }

    public async Task DeleteAsync(string blobName, CancellationToken cancellationToken = default)
    {
        var options = ValidateAndGetOptions();
        var normalizedBlobName = NormalizeBlobName(blobName);
        var encodedEntry = UrlSafeBase64Encode($"{options.Bucket}:{normalizedBlobName}");
        var requestPath = $"/delete/{encodedEntry}";
        var requestUrl = CombineUrl(options.ManagementEndpoint, requestPath);

        using var request = new HttpRequestMessage(HttpMethod.Post, requestUrl);
        request.Headers.TryAddWithoutValidation("Authorization", $"QBox {BuildManagementAccessToken(options, requestPath)}");

        var client = _httpClientFactory.CreateClient();
        using var response = await client.SendAsync(request, cancellationToken);

        var statusCode = (int)response.StatusCode;
        if (statusCode == 612 || response.StatusCode == HttpStatusCode.NotFound)
        {
            return;
        }

        if (!response.IsSuccessStatusCode)
        {
            var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);
            throw new UserFriendlyException($"Qiniu delete failed ({statusCode}): {responseBody}");
        }
    }

    private QiniuBlobOptions ValidateAndGetOptions(bool requireResourceDomain = false)
    {
        var options = _options.Value;
        if (string.IsNullOrWhiteSpace(options.AccessKey))
        {
            throw new UserFriendlyException("QiniuBlobOptions.AccessKey is required.");
        }

        if (string.IsNullOrWhiteSpace(options.SecretKey))
        {
            throw new UserFriendlyException("QiniuBlobOptions.SecretKey is required.");
        }

        if (string.IsNullOrWhiteSpace(options.Bucket))
        {
            throw new UserFriendlyException("QiniuBlobOptions.Bucket is required.");
        }

        if (string.IsNullOrWhiteSpace(options.UploadEndpoint))
        {
            throw new UserFriendlyException("QiniuBlobOptions.UploadEndpoint is required.");
        }

        if (string.IsNullOrWhiteSpace(options.ManagementEndpoint))
        {
            throw new UserFriendlyException("QiniuBlobOptions.ManagementEndpoint is required.");
        }

        if (requireResourceDomain && string.IsNullOrWhiteSpace(options.ResourceDomain))
        {
            throw new UserFriendlyException("QiniuBlobOptions.ResourceDomain is required for download.");
        }

        if (options.TokenExpireSeconds <= 0)
        {
            options.TokenExpireSeconds = 3600;
        }

        return options;
    }

    private string BuildUploadToken(QiniuBlobOptions options, string blobName)
    {
        var deadline = GetUnixSecondsNow() + options.TokenExpireSeconds;
        var putPolicy = JsonSerializer.Serialize(new
        {
            scope = $"{options.Bucket}:{blobName}",
            deadline
        });

        var encodedPolicy = UrlSafeBase64Encode(putPolicy);
        var sign = UrlSafeHmacSha1(options.SecretKey, encodedPolicy);
        return $"{options.AccessKey}:{sign}:{encodedPolicy}";
    }

    private string BuildManagementAccessToken(QiniuBlobOptions options, string pathAndQuery)
    {
        var signingText = $"{pathAndQuery}\n";
        var sign = UrlSafeHmacSha1(options.SecretKey, signingText);
        return $"{options.AccessKey}:{sign}";
    }

    private string BuildDownloadUrl(QiniuBlobOptions options, string blobName)
    {
        var baseUrl = options.ResourceDomain.Trim();
        if (!baseUrl.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
            && !baseUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            baseUrl = $"https://{baseUrl}";
        }

        var encodedBlobName = string.Join('/', blobName.Split('/', StringSplitOptions.RemoveEmptyEntries)
            .Select(Uri.EscapeDataString));
        var resourceUrl = $"{baseUrl.TrimEnd('/')}/{encodedBlobName}";

        if (!options.PrivateBucket)
        {
            return resourceUrl;
        }

        var deadline = GetUnixSecondsNow() + options.TokenExpireSeconds;
        var withExpire = $"{resourceUrl}?e={deadline}";
        var token = UrlSafeHmacSha1(options.SecretKey, withExpire);
        return $"{withExpire}&token={options.AccessKey}:{token}";
    }

    private static string NormalizeBlobName(string blobName)
    {
        if (string.IsNullOrWhiteSpace(blobName))
        {
            throw new UserFriendlyException("blobName cannot be empty.");
        }

        return blobName.Trim().Replace('\\', '/');
    }

    private static string UrlSafeHmacSha1(string secret, string message)
    {
        using var hmac = new HMACSHA1(Encoding.UTF8.GetBytes(secret));
        var signBytes = hmac.ComputeHash(Encoding.UTF8.GetBytes(message));
        return UrlSafeBase64Encode(signBytes);
    }

    private static string UrlSafeBase64Encode(string raw)
    {
        return UrlSafeBase64Encode(Encoding.UTF8.GetBytes(raw));
    }

    private static string UrlSafeBase64Encode(byte[] raw)
    {
        return Convert.ToBase64String(raw)
            .Replace('+', '-')
            .Replace('/', '_')
            .TrimEnd('=');
    }

    private long GetUnixSecondsNow()
    {
        return _timeProvider.GetUtcNow().ToUnixTimeSeconds();
    }

    private static string CombineUrl(string baseUrl, string path)
    {
        return $"{baseUrl.TrimEnd('/')}{path}";
    }
}
