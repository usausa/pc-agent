namespace PcAgent.Agent;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using PcAgent.Agent.Options;
using PcAgent.Agent.Tools;

// エージェント機能の DI 登録拡張。
public static class AgentServiceCollectionExtensions
{
    // エージェントに関するオプションとサービスを登録する。
    public static IServiceCollection AddPcAgent(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<LlmOptions>()
            .Bind(configuration.GetSection(LlmOptions.SectionName))
            .Validate(static x => String.IsNullOrWhiteSpace(x.Endpoint) || IsHttpUri(x.Endpoint), "Llm:Endpoint must be an absolute http or https URI.")
            .ValidateOnStart();
        services.AddOptions<TelemetryOptions>()
            .Bind(configuration.GetSection(TelemetryOptions.SectionName))
            .Validate(static x => !x.Otlp.Enabled || IsHttpUri(x.Otlp.Endpoint), "Telemetry:Otlp:Endpoint must be an absolute http or https URI.")
            .ValidateOnStart();
        services.Configure<RagOptions>(configuration.GetSection(RagOptions.SectionName));
        services.Configure<CompactionOptions>(configuration.GetSection(CompactionOptions.SectionName));

        services.AddSingleton<PcInfoTools>();
        services.AddSingleton<ShellTools>();
        services.AddSingleton<AgentTelemetry>();
        services.AddSingleton<IAgentConversation, PcAgentConversation>();

        return services;
    }

    private static bool IsHttpUri(string value) =>
        Uri.TryCreate(value, UriKind.Absolute, out var uri) && ((uri.Scheme == Uri.UriSchemeHttp) || (uri.Scheme == Uri.UriSchemeHttps));
}
