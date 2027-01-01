namespace DomusMind.Node.Tests.Support;

// ADR-0019: the listener probe measures this process, so no other collection may
// open or close a socket while node-core tests are running.
[CollectionDefinition("node-core", DisableParallelization = true)]
public sealed class NodeCoreCollection;
