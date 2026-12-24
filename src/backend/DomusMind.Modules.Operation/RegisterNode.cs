using System.Text.RegularExpressions;
using DomusMind.Application.Abstractions.Messaging;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Builder;
using DomusMind.Application.Abstractions.Validation;
using DomusMind.Modules.Operation.Domain;
using DomusMind.Modules.Operation.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Operation;

/// <summary>Registers a machine by node name. The node is Configured: known, but never observed and not yet authorized.</summary>
internal static partial class RegisterNode
{
    public static void MapEndpoint(RouteGroupBuilder operatorGroup) =>
        operatorGroup.MapPost("/nodes", (RegisterRequest body, ICommandDispatcher dispatcher, CancellationToken cancellationToken) =>
            OperationHttp.Run(async () =>
            {
                var response = await dispatcher.Dispatch(new Command(body.Name), cancellationToken);
                return Results.Created($"/api/operation/nodes/{response.NodeId}", response);
            }));

    internal sealed record RegisterRequest(string Name);

    internal sealed record Command(string Name) : ICommand<Response>;

    internal sealed record Response(Guid NodeId);

    [GeneratedRegex("^[a-z0-9]([a-z0-9.-]{0,61}[a-z0-9])?$", RegexOptions.CultureInvariant)]
    private static partial Regex NamePattern();

    internal sealed class Validator : IValidator<Command>
    {
        public Task<ValidationResult> Validate(Command instance, CancellationToken cancellationToken) =>
            Task.FromResult(NamePattern().IsMatch(instance.Name ?? string.Empty)
                ? ValidationResult.Success()
                : ValidationResult.Failure("node_name_invalid"));
    }

    internal sealed class Handler(OperationDbContext db, TimeProvider time) : ICommandHandler<Command, Response>
    {
        public async Task<Response> Handle(Command command, CancellationToken cancellationToken)
        {
            if (await db.Nodes.AnyAsync(n => n.Name == command.Name, cancellationToken))
            {
                throw new OperationException(OperationCodes.NodeNameTaken);
            }

            var node = new OperationNode
            {
                Id = Guid.NewGuid(),
                Name = command.Name,
                State = NodeState.Configured,
                CreatedAt = time.GetUtcNow()
            };
            db.Nodes.Add(node);
            await db.SaveChangesAsync(cancellationToken);
            return new Response(node.Id);
        }
    }
}
