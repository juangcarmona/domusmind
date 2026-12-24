using DomusMind.Domain.Abstractions;

namespace DomusMind.Modules.Broken.Contracts
{
    public sealed class Holder : Entity<int>
    {
        public Holder() : base(1) { }
    }

    // Expected: DMARCH004 on Holder, which exposes the domain type Entity through its base type.
    public sealed class BrokenResponse
    {
        public Holder? Owner { get; set; }
    }
}
