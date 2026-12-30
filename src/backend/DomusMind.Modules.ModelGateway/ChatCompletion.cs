using System.Security.Claims;
using System.Text.Json.Nodes;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Validation;
using DomusMind.Modules.Platform.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DomusMind.Modules.ModelGateway;

/// <summary>
/// The OpenAI-compatible chat completion the agents host calls (ADR-0028 decision 1). Only a work token reaches it. The core
/// chooses the endpoint, calls it within a bound and records which endpoint answered, never the content.
/// </summary>
internal static class ChatCompletion
{
    public const string Path = "/v1/chat/completions";

    public static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapPost(Path, async (
                JsonObject body, ClaimsPrincipal user, HttpContext http, ICommandDispatcher dispatcher, CancellationToken cancellationToken) =>
                (await dispatcher.Dispatch(new Command(AgentWorkAccess.SubjectOf(user), body), cancellationToken)).ToHttp(http.Response))
            .RequireAuthorization(AgentWorkAccess.Policy)
            .WithTags("Model gateway")
            .Produces(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status409Conflict)
            .Produces(StatusCodes.Status429TooManyRequests)
            .Produces(StatusCodes.Status502BadGateway)
            .Produces(StatusCodes.Status503ServiceUnavailable)
            .Produces(StatusCodes.Status504GatewayTimeout);

    internal sealed record Command(WorkTokenSubject? Subject, JsonObject Body) : ICommand<GatewayResult>;

    internal sealed class Validator : IValidator<Command>
    {
        public Task<ValidationResult> Validate(Command instance, CancellationToken cancellationToken)
        {
            var errors = ChatCompletionInput.Errors(instance.Body);
            return Task.FromResult(errors.Length == 0 ? ValidationResult.Success() : ValidationResult.Failure(errors));
        }
    }

    internal sealed class Handler(WorkChatCompletion completion) : ICommandHandler<Command, GatewayResult>
    {
        public Task<GatewayResult> Handle(Command command, CancellationToken cancellationToken) =>
            completion.CompleteAsync(command.Subject, command.Body, cancellationToken);
    }
}
