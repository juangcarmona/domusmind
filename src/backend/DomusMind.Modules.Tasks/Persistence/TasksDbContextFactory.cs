using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace DomusMind.Modules.Tasks.Persistence;

internal sealed class TasksDbContextFactory : IDesignTimeDbContextFactory<TasksDbContext>
{
    public TasksDbContext CreateDbContext(string[] args)
    {
        var connection = Environment.GetEnvironmentVariable("ConnectionStrings__domusmind")
            ?? throw new InvalidOperationException("ConnectionStrings__domusmind is required.");
        var builder = new DbContextOptionsBuilder<TasksDbContext>();
        TasksPersistence.Configure(builder, connection);
        return new TasksDbContext(builder.Options);
    }
}
