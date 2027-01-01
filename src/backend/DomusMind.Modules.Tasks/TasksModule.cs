using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Contracts.Tasks;
using DomusMind.Domain.Responsibilities.Events;
using DomusMind.Modules.Tasks.Contracts;
using DomusMind.Modules.Tasks.Persistence;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace DomusMind.Modules.Tasks;

public static class TasksModule
{
    public static IServiceCollection AddTasksModule(this IServiceCollection services)
    {
        services.AddScoped<ICommandHandler<CreateTask.CreateTaskCommand, CreateTaskResponse>, CreateTask.CreateTaskCommandHandler>();
        services.AddScoped<ICommandHandler<AssignTask.AssignTaskCommand, AssignTaskResponse>, AssignTask.AssignTaskCommandHandler>();
        services.AddScoped<ICommandHandler<CompleteTask.CompleteTaskCommand, CompleteTaskResponse>, CompleteTask.CompleteTaskCommandHandler>();
        services.AddScoped<ICommandHandler<CancelTask.CancelTaskCommand, CancelTaskResponse>, CancelTask.CancelTaskCommandHandler>();
        services.AddScoped<ICommandHandler<RescheduleTask.RescheduleTaskCommand, RescheduleTaskResponse>, RescheduleTask.RescheduleTaskCommandHandler>();
        services.AddScoped<ICommandHandler<ReassignTask.ReassignTaskCommand, ReassignTaskResponse>, ReassignTask.ReassignTaskCommandHandler>();
        services.AddScoped<ICommandHandler<UnassignTask.UnassignTaskCommand, UnassignTaskResponse>, UnassignTask.UnassignTaskCommandHandler>();
        services.AddScoped<ICommandHandler<CreateRoutine.CreateRoutineCommand, CreateRoutineResponse>, CreateRoutine.CreateRoutineCommandHandler>();
        services.AddScoped<ICommandHandler<UpdateRoutine.UpdateRoutineCommand, UpdateRoutineResponse>, UpdateRoutine.UpdateRoutineCommandHandler>();
        services.AddScoped<RoutineDayChanges>();
        services.AddScoped<ICommandHandler<SkipRoutineDay.Command, bool>, SkipRoutineDay.Handler>();
        services.AddScoped<ICommandHandler<MoveRoutineDay.Command, bool>, MoveRoutineDay.Handler>();
        services.AddScoped<ICommandHandler<PauseRoutine.PauseRoutineCommand, PauseRoutineResponse>, PauseRoutine.PauseRoutineCommandHandler>();
        services.AddScoped<ICommandHandler<ResumeRoutine.ResumeRoutineCommand, ResumeRoutineResponse>, ResumeRoutine.ResumeRoutineCommandHandler>();
        services.AddScoped<ICommandHandler<DeleteRoutine.DeleteRoutineCommand, DeleteRoutineResponse>, DeleteRoutine.DeleteRoutineCommandHandler>();
        services.AddScoped<IQueryHandler<GetRoutinesByFamily.GetRoutinesByFamilyQuery, RoutineListResponse>, GetRoutinesByFamily.GetRoutinesByFamilyQueryHandler>();
        services.AddScoped<IDomainEventHandler<ResponsibilityDomainArchived>, ClearArchivedAreaReferences>();
        services.AddScoped<IQueryHandler<GetRoutineReminderTime.Query, GetRoutineReminderTime.Preview>, GetRoutineReminderTime.Handler>();
        services.AddScoped<ITaskReader, TaskReader>();
        services.AddScoped<IRoutineReminderReader, TaskReader>();
        services.AddScoped<IRoutineQueries, RoutineQueries>();
        return services;
    }

    public static IServiceCollection AddTasksPersistence(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("domusmind");
        services.AddDbContext<TasksDbContext>(options => TasksPersistence.Configure(options, connectionString));
        services.AddScoped<IEventLogCommitParticipant, TasksEventCommitParticipant>();
        return services;
    }

    public static IEndpointRouteBuilder MapTasksEndpoints(this IEndpointRouteBuilder routes)
    {
        CreateTask.MapEndpoint(routes);
        AssignTask.MapEndpoint(routes);
        CompleteTask.MapEndpoint(routes);
        CancelTask.MapEndpoint(routes);
        RescheduleTask.MapEndpoint(routes);
        ReassignTask.MapEndpoint(routes);
        UnassignTask.MapEndpoint(routes);
        GetRoutinesByFamily.MapEndpoint(routes);
        GetRoutineReminderTime.MapEndpoint(routes);
        CreateRoutine.MapEndpoint(routes);
        UpdateRoutine.MapEndpoint(routes);
        SkipRoutineDay.MapEndpoint(routes);
        MoveRoutineDay.MapEndpoint(routes);
        PauseRoutine.MapEndpoint(routes);
        ResumeRoutine.MapEndpoint(routes);
        DeleteRoutine.MapEndpoint(routes);
        return routes;
    }

    public static async Task MigrateTasksAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TasksDbContext>();
        await db.Database.MigrateAsync(cancellationToken);
    }
}
