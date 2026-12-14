using System.Net;
using Buseon.Infrastructure.WebContext.RequestsContext;
using Microsoft.AspNetCore.Http;

namespace Buseon.Infrastructure.WebContext.UnitTests;

public sealed class MyRequestContextMiddlewareTests
{
    [Fact]
    public async Task InvokeAsync_PopulatesBundleFromHeadersAndCallsNext()
    {
        var context = CreateContext();
        context.Request.Headers["X-Client-Application"] = "web-client";
        context.Request.Headers["X-Idempotency-Key"] = "idem";
        context.Request.Headers["X-Correlation-Key"] = "corr";
        context.Request.Headers["X-Saga-Process-Key"] = "saga";
        context.Connection.RemoteIpAddress = IPAddress.Parse("192.0.2.10");
        var bundle = new MyRequestContextBundle();
        var nextCalled = false;
        var middleware = new MyRequestContextMiddleware(_ => { nextCalled = true; return Task.CompletedTask; });

        await middleware.InvokeAsync(context, bundle);

        Assert.True(nextCalled);
        Assert.Equal("web-client", bundle.ClientApplication);
        Assert.Equal("192.0.2.10", bundle.IpAddress);
        Assert.Equal("idem", bundle.IdempotencyKey);
        Assert.Equal("corr", bundle.CorrelationKey);
        Assert.Equal("saga", bundle.SagaProcessKey);
    }

    [Fact]
    public async Task InvokeAsync_LeavesOptionalKeysNullWhenHeadersAreAbsent()
    {
        var context = CreateContext();
        context.Request.Headers["X-Client-Application"] = "web-client";
        var bundle = new MyRequestContextBundle();
        var middleware = new MyRequestContextMiddleware(_ => Task.CompletedTask);

        await middleware.InvokeAsync(context, bundle);

        Assert.Null(bundle.IpAddress);
        Assert.Null(bundle.IdempotencyKey);
        Assert.Null(bundle.CorrelationKey);
        Assert.Null(bundle.SagaProcessKey);
    }

    [Theory]
    [InlineData("PostmanRuntime/7.36.0")]
    [InlineData("postman")]
    public async Task InvokeAsync_AcceptsPostmanUserAgentWithoutClientHeader(string userAgent)
    {
        var context = CreateContext();
        context.Request.Headers["User-Agent"] = userAgent;
        var bundle = new MyRequestContextBundle();
        var nextCalled = false;
        var middleware = new MyRequestContextMiddleware(_ => { nextCalled = true; return Task.CompletedTask; });

        await middleware.InvokeAsync(context, bundle);

        Assert.True(nextCalled);
        Assert.Equal("GuidedOperation", bundle.ClientApplication);
    }

    [Theory]
    [InlineData("Mozilla/5.0")]
    [InlineData(null)]
    public async Task InvokeAsync_RejectsRequestWithoutClientHeaderAndNonPostmanUserAgent(string? userAgent)
    {
        var context = CreateContext();
        if (userAgent is not null)
            context.Request.Headers["User-Agent"] = userAgent;
        var bundle = new MyRequestContextBundle();
        var nextCalled = false;
        var middleware = new MyRequestContextMiddleware(_ => { nextCalled = true; return Task.CompletedTask; });

        await middleware.InvokeAsync(context, bundle);

        Assert.False(nextCalled);
        Assert.Equal(StatusCodes.Status400BadRequest, context.Response.StatusCode);
        Assert.Equal("Missing X-Client-Application header", await ReadBodyAsync(context));
    }

    [Fact]
    public async Task InvokeAsync_TreatsEmptyClientHeaderAsMissing()
    {
        var context = CreateContext();
        context.Request.Headers["X-Client-Application"] = "";
        var middleware = new MyRequestContextMiddleware(_ => Task.CompletedTask);

        await middleware.InvokeAsync(context, new MyRequestContextBundle());

        Assert.Equal(StatusCodes.Status400BadRequest, context.Response.StatusCode);
    }

    private static DefaultHttpContext CreateContext()
    {
        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();
        return context;
    }

    private static async Task<string> ReadBodyAsync(HttpContext context)
    {
        context.Response.Body.Position = 0;
        return await new StreamReader(context.Response.Body).ReadToEndAsync();
    }
}
