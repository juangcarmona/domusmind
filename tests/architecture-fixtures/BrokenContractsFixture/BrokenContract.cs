using DomusMind.Domain.Abstractions;

namespace DomusMind.Modules.Broken.Contracts
{
    public sealed class Holder : Entity<int>
    {
        public Holder() : base(1) { }
    }

    // Expected: DMARCH004 (a contract type exposes a domain type).
    public sealed class BrokenResponse
    {
        public Holder? Owner { get; set; }
    }
}
