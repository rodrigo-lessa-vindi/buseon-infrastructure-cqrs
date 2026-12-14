using Buseon.Infrastructure.Configurations;

namespace Buseon.Infrastructure.UnitTests;

public sealed class ApplicationIdProviderTests : IDisposable
{
    private const string VariableName = "APPLICATION_ID";
    private readonly string? _original = Environment.GetEnvironmentVariable(VariableName);

    [Fact]
    public void Get_ReturnsEnvironmentVariableWhenSet()
    {
        Environment.SetEnvironmentVariable(VariableName, "tests-service");

        Assert.Equal("tests-service", ApplicationIdProvider.Get());
    }

    [Fact]
    public void Get_FallsBackToAppDomainFriendlyNameWhenVariableIsNotSet()
    {
        Environment.SetEnvironmentVariable(VariableName, null);

        Assert.Equal(AppDomain.CurrentDomain.FriendlyName, ApplicationIdProvider.Get());
    }

    public void Dispose() => Environment.SetEnvironmentVariable(VariableName, _original);
}
