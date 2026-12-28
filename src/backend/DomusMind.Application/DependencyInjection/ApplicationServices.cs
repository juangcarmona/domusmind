using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Validation;
using DomusMind.Application.Features.Auth.ChangePassword;
using DomusMind.Application.Features.Auth.GetCurrentUser;
using DomusMind.Application.Features.Auth.Login;
using DomusMind.Application.Features.Auth.Logout;
using DomusMind.Application.Features.Auth.RefreshToken;
using DomusMind.Contracts.Auth;
using DomusMind.Contracts.Family;
using DomusMind.Contracts.Tasks;
using DomusMind.Modules.Lists.Contracts;
using DomusMind.Modules.MealPlanning.Contracts;
using DomusMind.Modules.Inbox.Contracts;
using DomusMind.Domain.MealPlanning.Events;
using Microsoft.Extensions.DependencyInjection;

namespace DomusMind.Application.DependencyInjection;

public static class ApplicationServices
{
    public static IServiceCollection AddApplication(
        this IServiceCollection services)
    {
        Features.Chats.Telegram.TelegramApplicationRegistration.AddTelegramApplication(services);
        services.AddScoped<Features.Chats.Telegram.SaveTelegramDocumentImport>();
        services.AddScoped<DomusMind.Modules.Documents.Contracts.IDocumentTelegramImportActivity,
            Features.Chats.Telegram.DocumentTelegramImportActivity>();
        // Auth slices
        services.AddScoped<ICommandHandler<LoginCommand, LoginResponse>, LoginCommandHandler>();
        services.AddScoped<ICommandHandler<RefreshTokenCommand, RefreshTokenResponse>, RefreshTokenCommandHandler>();
        services.AddScoped<ICommandHandler<ChangePasswordCommand, ChangePasswordResponse>, ChangePasswordCommandHandler>();
        services.AddScoped<ICommandHandler<LogoutCommand, LogoutResponse>, LogoutCommandHandler>();
        services.AddScoped<IQueryHandler<GetCurrentUserQuery, MeResponse>, GetCurrentUserQueryHandler>();






        // Chore coordination slices (Phase 6)




        // Setup slices


        // Household asset identity, organization and lifecycle.

        return services;
    }
}
