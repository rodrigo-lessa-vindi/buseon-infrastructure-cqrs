using Buseon.Infrastructure.Logging;

namespace Buseon.Infrastructure.Logging.UnitTests;

public sealed class MyLoggingBehaviorTests : IDisposable
{
    private readonly TextWriter _originalOut = Console.Out;
    private readonly StringWriter _output = new();

    public MyLoggingBehaviorTests() => Console.SetOut(_output);

    [Fact]
    public async Task HandleAsync_LogsBeforeAndAfterNextAndReturnsItsResponse()
    {
        var behavior = new MyLoggingBehavior<SampleRequest, string>();
        string? loggedWhileHandling = null;

        var result = await behavior.HandleAsync(new SampleRequest(), () =>
        {
            loggedWhileHandling = _output.ToString();
            return Task.FromResult("response");
        }, CancellationToken.None);

        Assert.Equal("response", result);
        Assert.Equal($"Handling SampleRequest{Environment.NewLine}", loggedWhileHandling);
        Assert.Equal(
            $"Handling SampleRequest{Environment.NewLine}Handled SampleRequest{Environment.NewLine}",
            _output.ToString());
    }

    [Fact]
    public async Task HandleAsync_DoesNotLogHandledWhenNextFails()
    {
        var behavior = new MyLoggingBehavior<SampleRequest, string>();

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => behavior.HandleAsync(
                new SampleRequest(),
                () => throw new InvalidOperationException("boom"),
                CancellationToken.None));

        Assert.Contains("Handling SampleRequest", _output.ToString());
        Assert.DoesNotContain("Handled SampleRequest", _output.ToString());
    }

    public void Dispose()
    {
        Console.SetOut(_originalOut);
        _output.Dispose();
    }

    private sealed class SampleRequest;
}
