using System.Net;
using System.Text;
using E.ABP.Framework.BlobStoring.Qiniu.Options;
using E.ABP.Framework.BlobStoring.Qiniu.Providers;
using Microsoft.Extensions.Options;
using Shouldly;

namespace E.ABP.Framework.BlobStoring.Qiniu.Test.tests;

public class QiniuBlobProviderTests
{
    [Fact]
    public async Task SaveAsync_Should_Post_Multipart_Form_To_Upload_Endpoint()
    {
        var handler = new CapturingHttpMessageHandler(_ =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("{}", Encoding.UTF8, "application/json")
            }));

        var provider = CreateProvider(handler, new QiniuBlobOptions
        {
            AccessKey = "ak",
            SecretKey = "sk",
            Bucket = "bucket-a",
            UploadEndpoint = "https://upload.qiniu.test"
        });

        await provider.SaveAsync("demo/path.txt", new MemoryStream([1, 2, 3]), "text/plain");

        handler.Requests.Count.ShouldBe(1);
        var request = handler.Requests[0];
        request.Method.ShouldBe(HttpMethod.Post);
        request.Url.ShouldBe("https://upload.qiniu.test/");

        var body = request.Body;
        body.ShouldContain("name=token");
        body.ShouldContain("name=key");
        body.ShouldContain("demo/path.txt");
    }

    [Fact]
    public async Task GetAsync_Should_Return_Stream_When_Response_Is_Success()
    {
        var fileBytes = new byte[] { 8, 6, 7, 5 };
        var handler = new CapturingHttpMessageHandler(_ =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new ByteArrayContent(fileBytes)
            }));

        var provider = CreateProvider(handler, new QiniuBlobOptions
        {
            AccessKey = "ak",
            SecretKey = "sk",
            Bucket = "bucket-a",
            ResourceDomain = "https://cdn.example.com"
        });

        await using var stream = await provider.GetAsync("images/a.png");
        stream.ShouldNotBeNull();

        using var ms = new MemoryStream();
        await stream!.CopyToAsync(ms);
        ms.ToArray().ShouldBe(fileBytes);

        handler.Requests.Count.ShouldBe(1);
        handler.Requests[0].Method.ShouldBe(HttpMethod.Get);
        handler.Requests[0].Url.ShouldBe("https://cdn.example.com/images/a.png");
    }

    [Fact]
    public async Task DeleteAsync_Should_Ignore_NotFound_612()
    {
        var handler = new CapturingHttpMessageHandler(_ =>
            Task.FromResult(new HttpResponseMessage((HttpStatusCode)612)
            {
                Content = new StringContent("{\"error\":\"no such file\"}", Encoding.UTF8, "application/json")
            }));

        var provider = CreateProvider(handler, new QiniuBlobOptions
        {
            AccessKey = "ak",
            SecretKey = "sk",
            Bucket = "bucket-a",
            ManagementEndpoint = "https://rs.qiniu.test"
        });

        await provider.DeleteAsync("images/deleted.png");

        handler.Requests.Count.ShouldBe(1);
        var request = handler.Requests[0];
        request.Method.ShouldBe(HttpMethod.Post);
        request.Url.ShouldContain("https://rs.qiniu.test/delete/");
        request.Headers.TryGetValue("Authorization", out var authValues).ShouldBeTrue();
        authValues!.First().ShouldStartWith("QBox ");
    }

    private static QiniuBlobProvider CreateProvider(CapturingHttpMessageHandler handler, QiniuBlobOptions options)
    {
        var httpClient = new HttpClient(handler);
        var httpClientFactory = new FixedHttpClientFactory(httpClient);
        return new QiniuBlobProvider(httpClientFactory, Microsoft.Extensions.Options.Options.Create(options), TimeProvider.System);
    }

    private sealed class FixedHttpClientFactory : IHttpClientFactory
    {
        private readonly HttpClient _httpClient;

        public FixedHttpClientFactory(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public HttpClient CreateClient(string name)
        {
            return _httpClient;
        }
    }

    private sealed class CapturingHttpMessageHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, Task<HttpResponseMessage>> _responseFactory;

        public CapturingHttpMessageHandler(Func<HttpRequestMessage, Task<HttpResponseMessage>> responseFactory)
        {
            _responseFactory = responseFactory;
        }

        public List<CapturedRequest> Requests { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var body = request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken);
            var headers = request.Headers.ToDictionary(x => x.Key, x => x.Value);
            Requests.Add(new CapturedRequest(request.Method, request.RequestUri?.ToString() ?? string.Empty, headers, body));
            return await _responseFactory(request);
        }
    }

    private sealed record CapturedRequest(
        HttpMethod Method,
        string Url,
        IReadOnlyDictionary<string, IEnumerable<string>> Headers,
        string Body);
}
