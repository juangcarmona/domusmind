using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Contracts.Chats;
using DomusMind.Modules.Chats.Contracts;
using DomusMind.Modules.Chats.Persistence;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace DomusMind.Modules.Chats;

public static class ChatsModule
{
    public static IServiceCollection AddChatsHandlers(this IServiceCollection services)
    {
        services.AddScoped<ICommandHandler<CreateChatThread.Command, ChatThreadModel>, CreateChatThread.Handler>();
        services.AddScoped<IQueryHandler<GetChatThreads.Query, IReadOnlyList<ChatThreadModel>>, GetChatThreads.Handler>();
        services.AddScoped<IQueryHandler<GetChatMessages.Query, IReadOnlyList<ChatMessageModel>>, GetChatMessages.Handler>();
        services.AddScoped<ICommandHandler<PostChatMessage.Command, PostChatMessage.Result>, PostChatMessage.Handler>();
        services.AddScoped<ICommandHandler<AnswerAssistantQuestion.Command, ChatMessageModel>, AnswerAssistantQuestion.Handler>();
        services.AddScoped<IQueryHandler<GetAssistantProviderRoute.Query, AssistantProviderRouteResponse>, GetAssistantProviderRoute.Handler>();
        services.AddScoped<ICommandHandler<ReplaceAssistantProviderRoute.Command, AssistantProviderRouteResponse>, ReplaceAssistantProviderRoute.Handler>();
        services.AddHttpClient(nameof(OllamaChatAssistant)).RemoveAllLoggers().ConfigureHttpClient(client =>
            client.Timeout = TimeSpan.FromMinutes(2));
        services.AddHttpClient(nameof(OpenAiCompatibleChatAssistant)).RemoveAllLoggers().ConfigureHttpClient(client =>
            client.Timeout = TimeSpan.FromMinutes(2));
        services.AddScoped<IChatAssistant, AssistantProviderRouter>();
        services.AddScoped<IAssistantIntentClassifier, AssistantIntentClassifier>();
        services.AddScoped<IAssistantToolRouter, AssistantToolRouter>();
        services.AddScoped<IAssistantProviderRouteStore, AssistantProviderRouteStore>();
        services.AddScoped<IChatAssistantProvider, OllamaChatAssistant>();
        services.AddScoped<IChatAssistantProvider, OpenAiCompatibleChatAssistant>();
        services.AddScoped<IChatSourceReader, ChatSourceReader>();
        services.AddScoped<IChatPublications, ChatPublications>();
        services.AddScoped<IAssistantProviderRouteReader, AssistantProviderRouteReader>();
        return services;
    }

    public static IEndpointRouteBuilder MapChatsEndpoints(this IEndpointRouteBuilder routes)
    {
        GetAssistantProviderRoute.MapEndpoint(routes);
        ReplaceAssistantProviderRoute.MapEndpoint(routes);
        GetChatThreads.MapEndpoint(routes);
        CreateChatThread.MapEndpoint(routes);
        GetChatMessages.MapEndpoint(routes);
        PostChatMessage.MapEndpoint(routes);
        return routes;
    }

    public static IServiceCollection AddChatsPersistence(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("domusmind");
        services.AddDbContext<ChatsDbContext>(options => ChatsPersistence.Configure(options, connectionString));
        services.AddScoped<IEventLogCommitParticipant, ChatsEventCommitParticipant>();
        return services;
    }

    public static async Task MigrateChatsAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ChatsDbContext>();
        await db.Database.MigrateAsync(cancellationToken);
    }
}
