using System.ClientModel;
using System.ClientModel.Primitives;
using System.Text.Json;
using DomusMind.Agents.Contracts;
using DomusMind.Agents.Host.Core;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Options;
using OpenAI;

namespace DomusMind.Agents.Host.Running;

/// <summary>How one run ended. A completed run carries the answer text; it is sent to the core and kept nowhere else.</summary>
internal abstract record RunOutcome
{
    public sealed record Completed(string Answer, int PromptTokens, int CompletionTokens) : RunOutcome;

    public sealed record Failed(string Code, bool Retryable) : RunOutcome;

    /// <summary>The core refused the work token or the lease generation while the model call was running.</summary>
    public sealed record LeaseGone : RunOutcome;
}

/// <summary>
/// Runs one agent on one claimed item. The agent is a <see cref="ChatClientAgent"/> over an <see cref="IChatClient"/> whose
/// endpoint is the core's <c>/v1</c> and whose key is the work token (ADR-0022, ADR-0028): the host never holds a model key
/// and never reaches a model except through the core. This version has no tools.
/// </summary>
internal sealed class AgentRunner(IHttpClientFactory factory, IOptions<CoreConnectionOptions> core, IOptions<AgentsHostOptions> host, SkillFiles skills)
{
    public async Task<RunOutcome> RunAsync(ClaimWorkResponse claim, CancellationToken cancellationToken)
    {
        try
        {
            var text = JsonDocument.Parse(claim.Item.Input).RootElement.GetProperty("text").GetString() ?? string.Empty;
            var agent = Build(claim.WorkToken, claim.Item.Agent);
            var response = await agent.RunAsync(text, cancellationToken: cancellationToken);
            var answer = response.Text;
            if (string.IsNullOrWhiteSpace(answer)) return new RunOutcome.Failed(AgentOutcomeCodes.ModelUnavailable, Retryable: true);
            return new RunOutcome.Completed(
                Shorten(answer),
                (int)(response.Usage?.InputTokenCount ?? 0), (int)(response.Usage?.OutputTokenCount ?? 0));
        }
        catch (ClientResultException ex) when (ex.Status is 401 or 403 or 404 or 409)
        {
            return new RunOutcome.LeaseGone();
        }
        catch (ClientResultException ex) when (ex.Status == 503 && GatewayErrorCode(ex) == AgentOutcomeCodes.NoAllowedEndpoint)
        {
            return new RunOutcome.Failed(AgentOutcomeCodes.NoAllowedEndpoint, Retryable: false);
        }
        catch (Exception ex) when (ex is ClientResultException or HttpRequestException or TimeoutException or JsonException)
        {
            return new RunOutcome.Failed(AgentOutcomeCodes.ModelUnavailable, Retryable: true);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // A missing skill file, an invalid agent name, an input without text or any other framework failure ends the run with a code the member can read.
            return new RunOutcome.Failed(AgentOutcomeCodes.AgentsUnavailable, Retryable: false);
        }
    }

    private AIAgent Build(string workToken, string agentName)
    {
        var options = new OpenAIClientOptions
        {
            Endpoint = new Uri(new Uri(core.Value.BaseUrl.TrimEnd('/') + "/"), "v1/"),
            Transport = new HttpClientPipelineTransport(factory.CreateClient(CoreClient.HttpClientName)),
            RetryPolicy = new ClientRetryPolicy(maxRetries: 0),
        };
        var chat = new OpenAIClient(new ApiKeyCredential(workToken), options)
            .GetChatClient(host.Value.Model)
            .AsIChatClient()
            .AsBuilder()
            .UseOpenTelemetry(sourceName: AgentsHostApp.SourceName, configure: telemetry => telemetry.EnableSensitiveData = false)
            .Build();
        return new ChatClientAgent(chat, instructions: skills.Read(agentName), name: agentName);
    }

    /// <summary>The code in the gateway's JSON error body, or null when the body is missing or is not the gateway's (a proxy, an overloaded core).</summary>
    private static string? GatewayErrorCode(ClientResultException exception)
    {
        try
        {
            if (exception.GetRawResponse()?.Content is not { } content) return null;
            using var json = JsonDocument.Parse(content);
            return json.RootElement.GetProperty("error").GetProperty("code").GetString();
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException or ArgumentException)
        {
            return null;
        }
    }

    /// <summary>The core refuses an answer longer than its limit, which would end the request as a lease loss. A long answer is cut on purpose and marked.</summary>
    internal static string Shorten(string answer)
    {
        const string Mark = "...";
        return answer.Length <= AgentLimits.MaxAnswerLength ? answer : answer[..(AgentLimits.MaxAnswerLength - Mark.Length)] + Mark;
    }
}
