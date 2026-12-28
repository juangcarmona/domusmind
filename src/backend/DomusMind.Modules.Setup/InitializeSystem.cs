using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using DomusMind.Modules.Setup.Contracts;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Security;
using System.Security.Cryptography;
using System.Text;
namespace DomusMind.Modules.Setup;
internal static class InitializeSystemEndpoint
{
    public static void Map(IEndpointRouteBuilder routes) => routes.MapPost("/api/setup/initialize",
        async (InitializeSystemRequest request, HttpContext http, ICommandDispatcher dispatcher,
            IConfiguration configuration, CancellationToken cancellationToken) =>
        {
            if (configuration["Authentication:Mode"] == "oidc-bff")
            {
                var expected = configuration["Bff:SetupToken"];
                var supplied = http.Request.Headers["X-Setup-Token"].ToString();
                if (string.IsNullOrEmpty(expected) || expected.Length < 64 ||
                    !CryptographicOperations.FixedTimeEquals(
                        SHA256.HashData(Encoding.UTF8.GetBytes(expected)),
                        SHA256.HashData(Encoding.UTF8.GetBytes(supplied))))
                    return Results.StatusCode(403);
                try
                {
                    await http.RequestServices.GetRequiredService<IExternalIdentityAccess>()
                        .DesignateAdministratorAsync(request.Email, cancellationToken);
                    return Results.StatusCode(201);
                }
                catch (InvalidOperationException) { return Results.Conflict(); }
                catch (ArgumentException) { return Results.BadRequest(); }
            }
            try
            {
                var response = await dispatcher.Dispatch(
                    new InitializeSystemCommand(request.Email, request.Password ?? "", request.DisplayName), cancellationToken);
                return Results.Json(response, statusCode: 201);
            }
            catch (SetupException ex) when (ex.Code == SetupErrorCode.AlreadyInitialized)
            { return Results.Conflict(new { code = "setup.already_initialized", message = ex.Message }); }
            catch (SetupException ex) when (ex.Code == SetupErrorCode.WeakPassword)
            { return Results.BadRequest(new { code = "setup.weak_password", message = ex.Message }); }
            catch (SetupException ex) when (ex.Code == SetupErrorCode.EmailAlreadyTaken)
            { return Results.Conflict(new { code = "setup.email_already_taken", message = ex.Message }); }
        }).AllowAnonymous().WithTags("Setup").Produces<InitializeSystemResponse>(201)
          .Produces(409).Produces(400);
}





internal sealed record InitializeSystemCommand(
    string Email,
    string Password,
    string? DisplayName) : ICommand<InitializeSystemResponse>;






internal sealed class InitializeSystemCommandHandler
    : ICommandHandler<InitializeSystemCommand, InitializeSystemResponse>
{
    private readonly ISystemInitializationState _state;
    private readonly IAuthUserRepository _users;
    private readonly IPasswordHasher _hasher;

    public InitializeSystemCommandHandler(
        ISystemInitializationState state,
        IAuthUserRepository users,
        IPasswordHasher hasher)
    {
        _state = state;
        _users = users;
        _hasher = hasher;
    }

    public async Task<InitializeSystemResponse> Handle(
        InitializeSystemCommand command,
        CancellationToken cancellationToken)
    {
        if (await _state.IsInitializedAsync(cancellationToken))
            throw new SetupException(SetupErrorCode.AlreadyInitialized, "The system has already been initialized.");

        if (string.IsNullOrWhiteSpace(command.Password) || command.Password.Length < 8)
            throw new SetupException(SetupErrorCode.WeakPassword, "Password must be at least 8 characters.");

        var email = command.Email.Trim().ToLowerInvariant();

        var existing = await _users.FindByEmailAsync(email, cancellationToken);
        if (existing is not null)
            throw new SetupException(SetupErrorCode.EmailAlreadyTaken, "Email address is already registered.");

        var user = new AuthUserRecord(Guid.NewGuid(), email, _hasher.Hash(command.Password));

        await _users.AddAsync(user, cancellationToken);
        await _users.SaveChangesAsync(cancellationToken);
        await _state.MarkInitializedAsync(cancellationToken);

        return new InitializeSystemResponse(user.UserId, user.Email);
    }
}
