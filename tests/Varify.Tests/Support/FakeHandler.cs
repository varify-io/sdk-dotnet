using System.Net;
using System.Text;

namespace Varify.Tests.Support;

internal sealed class FakeHandler(Func<CancellationToken, Task<HttpResponseMessage>> respond) : HttpMessageHandler
{
    private int _requests;

    public int Requests => Volatile.Read(ref _requests);

    public static FakeHandler Responding(string body, HttpStatusCode status = HttpStatusCode.OK) =>
        new(_ => Task.FromResult(Response(body, status)));

    public static FakeHandler Failing() => new(_ => throw new HttpRequestException("connection refused"));

    public static FakeHandler Hanging() => new(async cancellationToken =>
    {
        await Task.Delay(Timeout.Infinite, cancellationToken);
        throw new InvalidOperationException("unreachable");
    });

    public static HttpResponseMessage Response(string body, HttpStatusCode status = HttpStatusCode.OK) =>
        new(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") };

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Interlocked.Increment(ref _requests);
        return respond(cancellationToken);
    }
}
