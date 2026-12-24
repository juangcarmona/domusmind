using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Domain.Abstractions;
using Microsoft.AspNetCore.Mvc;

namespace DomusMind.Modules.Broken
{
    // Expected: DMARCH001 (public command) and DMARCH001 (handler not internal sealed).
    public sealed record BrokenCommand : ICommand<int>;

    public class BrokenHandler : ICommandHandler<BrokenCommand, int>
    {
        public Task<int> Handle(BrokenCommand command, CancellationToken cancellationToken) => Task.FromResult(1);
    }

    // Expected: DMARCH006 (a second handler in the same file).
    public sealed record SecondCommand : ICommand<int>;

    public class SecondHandler : ICommandHandler<SecondCommand, int>
    {
        public Task<int> Handle(SecondCommand command, CancellationToken cancellationToken) => Task.FromResult(2);
    }

    // Expected: DMARCH001 for the nested public command (the one-file use-case layout).
    public static class NestedUseCase
    {
        public sealed record Command : ICommand<int>;
    }

    // Expected: DMARCH003 (public domain entity).
    public sealed class BrokenEntity : Entity<int>
    {
        public BrokenEntity() : base(1) { }
    }

    // Expected: DMARCH005 (controller inside a module assembly).
    public sealed class BrokenController : ControllerBase
    {
    }
}
