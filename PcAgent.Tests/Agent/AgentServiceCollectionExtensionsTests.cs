namespace PcAgent.Agent;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

public sealed class AgentServiceCollectionExtensionsTests
{
    [Theory]
    [InlineData("abc", "false", "http://localhost:4317")]
    [InlineData("localhost:11434", "false", "http://localhost:4317")]
    [InlineData("ftp://localhost/", "false", "http://localhost:4317")]
    [InlineData("", "true", "localhost:4317")]
    public async Task InvalidEndpointIsRejected(string llm, string otlpEnabled, string otlp)
    {
        // Arrange
        await using var provider = CreateProvider(llm, otlpEnabled, otlp);

        // Act
        var exception = await Record.ExceptionAsync(() => ValidateAsync(provider));

        // Assert
        Assert.IsType<OptionsValidationException>(exception);
    }

    [Theory]
    [InlineData("", "false", "http://localhost:4317")]
    [InlineData("https://localhost/", "true", "http://localhost:4317")]
    [InlineData("http://localhost:11434/v1", "false", "localhost:4317")]
    public async Task ValidEndpointIsAccepted(string llm, string otlpEnabled, string otlp)
    {
        // Arrange
        await using var provider = CreateProvider(llm, otlpEnabled, otlp);

        // Act
        var exception = await Record.ExceptionAsync(() => ValidateAsync(provider));

        // Assert
        Assert.Null(exception);
    }

    private static Task ValidateAsync(ServiceProvider provider) =>
        provider.GetRequiredService<IAsyncStartupValidator>().ValidateAsync(TestContext.Current.CancellationToken);

    private static ServiceProvider CreateProvider(string llm, string otlpEnabled, string otlp)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Llm:Endpoint"] = llm,
                ["Telemetry:Otlp:Enabled"] = otlpEnabled,
                ["Telemetry:Otlp:Endpoint"] = otlp
            })
            .Build();
        return new ServiceCollection().AddPcAgent(configuration).BuildServiceProvider();
    }
}
