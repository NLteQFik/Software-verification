using System.Net;

namespace WEB_453502_ARESHCHANKA.Tests.TestInfrastructure;

public sealed class StubHttpMessageHandler : HttpMessageHandler
{
    private readonly Func<HttpRequestMessage, HttpResponseMessage> _responseFactory;

    public StubHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> responseFactory)
    {
        _responseFactory = responseFactory;
    }

    public StubHttpMessageHandler(HttpStatusCode statusCode, string content = "")
        : this(_ => new HttpResponseMessage(statusCode)
        {
            Content = new StringContent(content, System.Text.Encoding.UTF8, "application/json")
        })
    {
    }

    public List<HttpRequestMessage> Requests { get; } = new();

    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        Requests.Add(request);
        return Task.FromResult(_responseFactory(request));
    }

    public static HttpClient CreateClient(
        HttpStatusCode statusCode,
        string content,
        string baseAddress = "https://localhost:7002/api/books")
    {
        var handler = new StubHttpMessageHandler(statusCode, content);
        return new HttpClient(handler)
        {
            BaseAddress = new Uri(baseAddress)
        };
    }
}
