namespace PcAgent.Agent;

using PcAgent.Agent.Options;

public sealed class ChatClientFactoryTests
{
    [Theory]
    [InlineData(LlmProvider.Ollama)]
    [InlineData(LlmProvider.FoundryLocal)]
    public void LocalProviderDoesNotRequireApiKey(LlmProvider provider)
    {
        Assert.NotNull(ChatClientFactory.TryCreate(CreateOptions(provider)));
    }

    [Fact]
    public void FoundryRequiresApiKey()
    {
        // Arrange
        var options = CreateOptions(LlmProvider.Foundry);

        // Assert
        Assert.Null(ChatClientFactory.TryCreate(options));

        options.ApiKey = "sample";
        Assert.NotNull(ChatClientFactory.TryCreate(options));
    }

    [Theory]
    [InlineData("", "model")]
    [InlineData("http://localhost:11434/v1", "")]
    public void EndpointAndModelAreRequired(string endpoint, string model)
    {
        Assert.Null(ChatClientFactory.TryCreate(new LlmOptions { Provider = LlmProvider.Ollama, Endpoint = endpoint, Model = model }));
    }

    private static LlmOptions CreateOptions(LlmProvider provider) =>
        new() { Provider = provider, Endpoint = "http://localhost:11434/v1", Model = "model" };
}
