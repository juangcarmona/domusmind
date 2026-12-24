using DomusMind.Application.Abstractions.Messaging;

namespace DomusMind.Application.Abstractions.Messaging
{
    public interface ICommand<TResponse> { }
    public interface ICommandHandler<TCommand, TResponse> where TCommand : ICommand<TResponse>
    {
        Task<TResponse> Handle(TCommand command, CancellationToken cancellationToken);
    }
}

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
}
