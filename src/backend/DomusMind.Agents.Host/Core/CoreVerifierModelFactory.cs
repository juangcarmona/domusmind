using System.ClientModel;
using System.ClientModel.Primitives;
using DomusMind.Agents.Contracts;
using DomusMind.Agents.Host.Running;
using DomusMind.Agents.Host.Skills;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Options;
using OpenAI;

namespace DomusMind.Agents.Host.Core;

/// <summary>Binds the local verifier to a skill-work lease. The model receives tool declarations only.</summary>
internal sealed class CoreVerifierModelFactory(
    CoreClient client, IHttpClientFactory factory, IOptions<CoreConnectionOptions> core, IOptions<AgentsHostOptions> host)
{
    public CoreVerifierModel? Create(ClaimWorkResponse claim)
    {
        if (string.IsNullOrWhiteSpace(host.Value.VerifierModel) || !SkillWorkKinds.Is(claim.Item.Kind) ||
            claim.EvaluationTools is not { } allowedTools) return null;

        var modelOptions = new OpenAIClientOptions
        {
            Endpoint = new Uri(new Uri(core.Value.BaseUrl.TrimEnd('/') + "/"), "v1/"),
            Transport = new HttpClientPipelineTransport(factory.CreateClient(CoreClient.HttpClientName)),
            RetryPolicy = new ClientRetryPolicy(maxRetries: 0),
        };
        var chat = new OpenAIClient(new ApiKeyCredential(claim.WorkToken), modelOptions)
            .GetChatClient(host.Value.VerifierModel).AsIChatClient();

        // Construct the same definitions used at runtime, then discard their callable bodies.
        using var lifetime = new CancellationTokenSource();
        var declarations = ToolSet.Build(claim with { WorkToken = string.Empty, AllowedTools = allowedTools },
            client, host.Value, new RunState(lifetime)).Select(tool => (AITool)tool.AsDeclarationOnly()).ToArray();
        return new CoreVerifierModel(chat, declarations);
    }
}

internal sealed class CoreVerifierModel(IChatClient chat, AITool[] tools) : IVerifierModel, IDisposable
{
    public async Task<VerifierReply> RunAsync(string instructions, string input, CancellationToken cancellationToken)
    {
        var answer = await chat.GetResponseAsync(
            [new ChatMessage(ChatRole.System, instructions), new ChatMessage(ChatRole.User, input)],
            new ChatOptions { Tools = tools, Temperature = 0, MaxOutputTokens = 900 },
            cancellationToken);

        var calls = answer.Messages.SelectMany(message => message.Contents).OfType<FunctionCallContent>()
            .Select(call => call.Name).ToArray();
        if (string.IsNullOrWhiteSpace(answer.Text) && calls.Length == 0)
            throw new InvalidOperationException("The verifier model returned an empty answer.");
        if (answer.FinishReason != ChatFinishReason.Stop && answer.FinishReason != ChatFinishReason.ToolCalls)
            throw new InvalidOperationException("The verifier model did not complete the case.");
        if (calls.Any(call => !tools.OfType<AIFunctionDeclaration>().Any(tool => tool.Name == call)))
            throw new InvalidOperationException("The verifier model requested an undeclared tool.");

        return new VerifierReply(answer.Text ?? string.Empty, calls);
    }

    public void Dispose() => chat.Dispose();
}
